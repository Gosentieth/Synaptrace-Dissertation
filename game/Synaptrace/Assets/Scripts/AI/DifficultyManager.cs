using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Synaptrace.Combat;
using Synaptrace.Core;
using Synaptrace.Enemies;
using Synaptrace.Player;
using Synaptrace.Telemetry;
using Synaptrace.World;
using UnityEngine;

namespace Synaptrace.Adaptation
{
    public enum AdaptationMode
    {
        Static = 0,
        RuleBased = 1,
        ReinforcementLearning = 2,
        // Preserve serialized values and source compatibility with the prototype.
        RuleBasedPlaceholder = RuleBased,
        ReinforcementLearningPlaceholder = ReinforcementLearning
    }

    public interface IDifficultyAdapter
    {
        string AdapterName { get; }
        void ConfigureLevel(LevelManager levelManager, TelemetryTracker telemetryTracker);
    }

    [DisallowMultipleComponent]
    public sealed class DifficultyManager : MonoBehaviour
    {
        public const string ModePreferenceKey = "Synaptrace.Adaptation.Mode";
        private const string ResourcePath = "Synaptrace/ML/difficulty-policy";
        private static readonly float[] MovementMultipliers = { 0.75f, 0.88f, 1f, 1.08f, 1.15f };
        private static readonly float[] TimingMultipliers = { 1.45f, 1.22f, 1f, 0.94f, 0.88f };
        private static readonly string[] TierNames = { "Assisted", "Relaxed", "Balanced", "Focused", "Intense" };

        [SerializeField] private AdaptationMode currentMode = AdaptationMode.ReinforcementLearning;
        [SerializeField] private DifficultyProfile staticProfile;
        [SerializeField, Range(10f, 60f)] private float observationWindowSeconds = 20f;
        [SerializeField] private bool onlineLearningEnabled = true;
        [SerializeField] private bool automaticallyExportSession = true;

        private TabularDifficultyPolicy policy;
        private TelemetryTracker telemetry;
        private PlayerController player;
        private RushEnemyController[] enemies = Array.Empty<RushEnemyController>();
        private readonly HashSet<Vector2Int> visitedCells = new HashSet<Vector2Int>();
        private readonly List<string> decisions = new List<string>();
        private LevelTelemetrySnapshot baseline;
        private int baselineEncounters;
        private int baselineCells;
        private int previousState = -1;
        private int previousAction = TabularDifficultyPolicy.Hold;
        private float windowTime;
        private float combatTime;
        private float refreshTimer;
        private bool configured;
        private bool dirty;
        private bool needsTierApply;
        private string modelSource = "Loading policy";
        private string sessionId;
        private string lastTelemetryJson;

        public AdaptationMode CurrentMode => currentMode;
        public string ModeLabel => currentMode == AdaptationMode.Static ? "Static" : currentMode == AdaptationMode.RuleBased ? "Rule based" : "Q-learning";
        public int CurrentTier { get; private set; } = 2;
        public string TierLabel => TierNames[CurrentTier];
        public int DecisionCount { get; private set; }
        public int OnlineUpdateCount => policy != null ? policy.Model.onlineUpdates : 0;
        public float LastReward { get; private set; }
        public string LastObservationSummary { get; private set; } = "Waiting for an active encounter";
        public string LastActionLabel { get; private set; } = "Hold";
        public string ModelSource => modelSource;
        public string ModelId => policy != null ? policy.Model.modelId : "none";
        public string CurrentPolicySummary => ModeLabel + " / " + TierLabel + " / " + LastActionLabel;
        public float ObservationSecondsRemaining => Mathf.Max(0f, observationWindowSeconds - windowTime);
        public string SessionLogPath => Path.Combine(DataDirectory, "sessions", sessionId + ".jsonl");
        public bool OnlineLearningEnabled => onlineLearningEnabled;
        public bool TestingSuspended { get; private set; }
        public int VisitedCellCount=>visitedCells.Count;
        public void SetOnlineLearning(bool enabled)
        {
            if (enabled != onlineLearningEnabled) telemetry?.RecordSettingChange("learning=" + enabled);
            previousState=-1;onlineLearningEnabled=enabled;ResetWindow();
            AddLog("learning-toggle",null,CurrentTier,TabularDifficultyPolicy.Hold,-1);
        }
        public void NotifyClassChanged()
        { previousState=-1;ResetWindow();AddLog("class-change",null,CurrentTier,TabularDifficultyPolicy.Hold,-1); }
        public void SuspendForTesting()
        {
            if(TestingSuspended) return;
            previousState=-1;TestingSuspended=true;ResetWindow();
            AddLog("developer-override",null,CurrentTier,TabularDifficultyPolicy.Hold,-1);
        }
        private string DataDirectory => Path.Combine(GameDataPath.Root, "Synaptrace", "ML");
        private string ModelPath => Path.Combine(DataDirectory, "learned-policy-v1.json");

        private void Awake()
        {
            currentMode = (AdaptationMode)Mathf.Clamp(PlayerPrefs.GetInt(ModePreferenceKey, (int)currentMode), 0, 2);
            sessionId = DateTime.UtcNow.ToString("yyyyMMddTHHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0, 8);
            LoadPolicy(true);
        }

        public void ConfigureLevel(LevelManager levelManager, TelemetryTracker telemetryTracker)
        {
            if (levelManager == null) return;
            telemetry = telemetryTracker;
            player = FindFirstObjectByType<PlayerController>();
            levelManager.ApplyDifficultyProfile(staticProfile);
            CurrentTier = 2;
            DecisionCount = 0;
            previousState = -1;
            previousAction = TabularDifficultyPolicy.Hold;
            visitedCells.Clear();
            MarkPlayerCell();
            ResetWindow();
            configured = true;
            TestingSuspended=DeveloperSession.Instance?.Modified==true;
            needsTierApply = true;
            AddLog("level-start", null, 2, TabularDifficultyPolicy.Hold, -1);
        }

        private void Update()
        {
            // Title, pause, death, and completion screens cannot accrue exposure or train.
            if (TestingSuspended || !configured || telemetry == null || GameFlowController.Instance == null || !GameFlowController.Instance.IsGameplayActive) return;
            if (player == null) player = FindFirstObjectByType<PlayerController>();
            refreshTimer -= Time.deltaTime;
            if (needsTierApply || refreshTimer <= 0f)
            {
                enemies = FindObjectsByType<RushEnemyController>(FindObjectsSortMode.None);
                ApplyTier();
                refreshTimer = 2f;
            }
            MarkPlayerCell();
            windowTime += Time.deltaTime;
            if (HasNearbyThreat()) combatTime += Time.deltaTime;
            if (windowTime >= observationWindowSeconds) ObserveWindow(false);
        }

        public void SetMode(AdaptationMode mode)
        {
            mode = (AdaptationMode)Mathf.Clamp((int)mode, 0, 2);
            if (mode == currentMode) return;
            SaveLearning();
            currentMode = mode;
            telemetry?.RecordSettingChange("mode=" + ModeLabel);
            PlayerPrefs.SetInt(ModePreferenceKey, (int)mode);
            PlayerPrefs.Save();
            // Discard the preceding mode's transition so baselines cannot train the Q table.
            previousState = -1;
            CurrentTier = 2;
            previousAction = TabularDifficultyPolicy.Hold;
            LastActionLabel = "Hold";
            LastReward = 0f;
            LastObservationSummary = "New mode; observation window restarted";
            ResetWindow();
            needsTierApply = true;
            AddLog("mode-change", null, 2, TabularDifficultyPolicy.Hold, -1);
        }

        public void CycleMode() => SetMode((AdaptationMode)(((int)currentMode + 1) % 3));

        /// <summary>Call before completion changes flow state to retain the final outcome.</summary>
        public void CompleteEpisode()
        {
            if(TestingSuspended) { ExportSession();return; }
            if (!configured || telemetry == null || GameFlowController.Instance == null || !GameFlowController.Instance.IsGameplayActive) return;
            if (windowTime > 0f) ObserveWindow(true);
            previousState = -1;
            SaveLearning();
            if (automaticallyExportSession) StartCoroutine(ExportCompletedSession());
        }

        /// <summary>A teleport is not evidence of successful exploration.</summary>
        public void NotifyRelocation()
        {
            int countBeforeRelocation = visitedCells.Count;
            MarkPlayerCell();
            baselineCells += visitedCells.Count - countBeforeRelocation;
        }

        private IEnumerator ExportCompletedSession()
        {
            // GameManager records completion after this component closes its final RL transition.
            yield return null;
            ExportSession();
        }

        public bool SaveLearning()
        {
            if (!dirty || policy == null) return true;
            try
            {
                Directory.CreateDirectory(DataDirectory);
                string temporary = ModelPath + ".tmp";
                File.WriteAllText(temporary, JsonUtility.ToJson(policy.Model, true));
                File.Copy(temporary, ModelPath, true);
                File.Delete(temporary);
                dirty = false;
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[Synaptrace] Could not save learned difficulty: " + error.Message);
                return false;
            }
        }

        public void ResetLearning()
        {
            telemetry?.RecordSettingChange("reset-learning");
            try { if (File.Exists(ModelPath)) File.Delete(ModelPath); }
            catch (Exception error) { Debug.LogWarning("[Synaptrace] Could not remove saved policy: " + error.Message); }
            LoadPolicy(false);
            dirty = true;
            SaveLearning();
            previousState = -1;
            CurrentTier = 2;
            previousAction = TabularDifficultyPolicy.Hold;
            ResetWindow();
            needsTierApply = true;
            LastActionLabel = "Reset to pretrained policy";
            AddLog("reset-learning", null, 2, TabularDifficultyPolicy.Hold, -1);
        }

        public string ExportSession()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SessionLogPath));
                File.WriteAllLines(SessionLogPath, decisions);
                if (telemetry != null) lastTelemetryJson = telemetry.ToExperimentJson();
                if (!string.IsNullOrEmpty(lastTelemetryJson)) File.WriteAllText(Path.ChangeExtension(SessionLogPath, ".telemetry.json"), lastTelemetryJson);
                SaveLearning();
                return SessionLogPath;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[Synaptrace] Could not export session: " + error.Message);
                return string.Empty;
            }
        }

        private void ObserveWindow(bool terminal)
        {
            LevelTelemetrySnapshot snapshot = telemetry.CreateSnapshot();
            if (baseline == null || snapshot.deathCount < baseline.deathCount || snapshot.elapsedTime < baseline.elapsedTime)
            {
                previousState = -1;
                ResetWindow();
                return;
            }
            DifficultyObservation observation = new DifficultyObservation
            {
                deaths = Mathf.Max(0, snapshot.deathCount - baseline.deathCount),
                hazardHits = Mathf.Max(0, snapshot.hazardHitCount - baseline.hazardHitCount),
                progressCells = Mathf.Max(0, visitedCells.Count - baselineCells),
                encountersCompleted = Mathf.Max(0, CountCompletedEncounters() - baselineEncounters),
                enemiesDefeated = Mathf.Max(0, snapshot.enemyDefeatCount - baseline.enemyDefeatCount),
                successfulHits = Mathf.Max(0, snapshot.hitCount - baseline.hitCount),
                activeCombatSeconds = combatTime,
                windowSeconds = windowTime
            };
            LastObservationSummary = observation.deaths + " deaths / " + observation.enemiesDefeated + " defeated / " + observation.successfulHits + " hits / " + observation.progressCells + " new cells";
            if (!observation.IsEngaged)
            {
                previousState = -1;
                previousAction = TabularDifficultyPolicy.Hold;
                LastActionLabel = "Exploring; hold";
                LastReward = 0f;
                AddLog("idle-window", observation, CurrentTier, TabularDifficultyPolicy.Hold, -1);
                ResetWindow();
                return;
            }
            int tierBefore = CurrentTier;
            int state = TabularDifficultyPolicy.Encode(observation, CurrentTier);
            LastReward = TabularDifficultyPolicy.Reward(observation, CurrentTier, previousAction);
            if (currentMode == AdaptationMode.ReinforcementLearning && onlineLearningEnabled && previousState >= 0)
            {
                policy.Learn(previousState, previousAction, LastReward, state, terminal);
                dirty = true;
            }
            int action = TabularDifficultyPolicy.Hold;
            if (!terminal)
            {
                if (currentMode == AdaptationMode.RuleBased) action = TabularDifficultyPolicy.RuleBasedAction(observation, CurrentTier);
                // Runtime is greedy: stochastic exploration happens only in the offline simulator.
                else if (currentMode == AdaptationMode.ReinforcementLearning) action = policy.SelectAction(state, 0d, null);
            }
            CurrentTier = currentMode == AdaptationMode.Static ? 2 : TabularDifficultyPolicy.ApplyAction(CurrentTier, action);
            LastActionLabel = terminal ? "Episode complete" : action == 0 ? "Ease pressure" : action == 2 ? "Raise challenge" : "Hold";
            DecisionCount++;
            previousState = currentMode == AdaptationMode.ReinforcementLearning && !terminal ? state : -1;
            previousAction = action;
            AddLog(terminal ? "episode-complete" : "decision", observation, tierBefore, action, state);
            needsTierApply = true;
            ResetWindow();
            if (DecisionCount % 3 == 0)
            {
                SaveLearning();
                if (automaticallyExportSession) ExportSession();
            }
        }

        private void ResetWindow()
        {
            baseline = telemetry != null ? telemetry.CreateSnapshot() : null;
            if (telemetry != null) lastTelemetryJson = telemetry.ToExperimentJson();
            baselineEncounters = CountCompletedEncounters();
            baselineCells = visitedCells.Count;
            windowTime = 0f;
            combatTime = 0f;
        }

        private int CountCompletedEncounters()
        {
            if (telemetry == null) return 0;
            int completed = 0;
            foreach (EncounterAttemptSnapshot attempt in telemetry.EncounterAttempts) if (attempt.completed) completed++;
            return completed;
        }

        private void MarkPlayerCell()
        {
            if (player != null) visitedCells.Add(new Vector2Int(Mathf.FloorToInt(player.transform.position.x / 8f), Mathf.FloorToInt(player.transform.position.y / 8f)));
        }

        private bool HasNearbyThreat()
        {
            if (player == null || !player.ControlsEnabled) return false;
            if (SignalWarden.Instance != null && SignalWarden.Instance.IsEngaged) return true;
            foreach (RushEnemyController enemy in enemies)
            {
                if (enemy == null || !enemy.isActiveAndEnabled) continue;
                EnemyHealth health = enemy.GetComponent<EnemyHealth>();
                if (health != null && health.IsDead) continue;
                Vector2 difference = enemy.transform.position - player.transform.position;
                if (Mathf.Abs(difference.x) < 7f && Mathf.Abs(difference.y) < 3f) return true;
            }
            return false;
        }

        private void ApplyTier()
        {
            foreach (RushEnemyController enemy in enemies)
                if (enemy != null) enemy.SetAdaptiveDifficulty(MovementMultipliers[CurrentTier], TimingMultipliers[CurrentTier]);
            needsTierApply = false;
        }

        private void LoadPolicy(bool allowSaved)
        {
            DifficultyModel model = null;
            if (allowSaved)
            {
                try
                {
                    if (File.Exists(ModelPath)) model = JsonUtility.FromJson<DifficultyModel>(File.ReadAllText(ModelPath));
                    if (TabularDifficultyPolicy.IsValid(model)) modelSource = "Saved Q-table / " + model.modelId;
                    else model = null;
                }
                catch (Exception error) { Debug.LogWarning("[Synaptrace] Saved policy ignored: " + error.Message); model = null; }
            }
            if (model == null)
            {
                TextAsset asset = Resources.Load<TextAsset>(ResourcePath);
                try { if (asset != null) model = JsonUtility.FromJson<DifficultyModel>(asset.text); }
                catch (Exception error) { Debug.LogWarning("[Synaptrace] Bundled policy ignored: " + error.Message); }
                if (TabularDifficultyPolicy.IsValid(model)) modelSource = "Simulation pretrained / " + model.modelId;
                else
                {
                    model = new DifficultyModel();
                    modelSource = "Neutral fallback / no valid trained model";
                    Debug.LogWarning("[Synaptrace] No valid difficulty model; using neutral Q-values with optional online learning.");
                }
            }
            policy = new TabularDifficultyPolicy(model);
            dirty = false;
        }

        private void AddLog(string operation, DifficultyObservation observation, int tierBefore, int action, int state)
        {
            if (decisions.Count >= 10000) decisions.RemoveAt(0);
            decisions.Add(JsonUtility.ToJson(new DecisionRecord
            {
                operation = operation, sessionId = sessionId, telemetrySessionId = telemetry?.SessionId, utc = DateTime.UtcNow.ToString("O"),
                mode = ModeLabel, modelId = policy != null ? policy.Model.modelId : "none",
                decision = DecisionCount, state = state, tierBefore = tierBefore, tierAfter = CurrentTier,
                action = action, reward = LastReward, onlineUpdates = OnlineUpdateCount, observation = observation,
                operatorClass=player!=null ? player.GetComponent<OperatorLoadout>()?.Spec.Name : "Legacy", developerModified=TestingSuspended
            }));
        }

        private void OnApplicationPause(bool paused) { if (paused) SaveLearning(); }
        private void OnApplicationQuit() { SaveLearning(); if (automaticallyExportSession) ExportSession(); }
        private void OnDestroy() { SaveLearning(); if (automaticallyExportSession && configured) ExportSession(); }

#if UNITY_EDITOR
        public void ConfigureForEditor(DifficultyProfile editorProfile, AdaptationMode editorMode)
        {
            staticProfile = editorProfile;
            currentMode = editorMode;
        }
#endif

        [Serializable]
        private sealed class DecisionRecord
        {
            public string operation;
            public string sessionId;
            public string telemetrySessionId;
            public string utc;
            public string mode;
            public string modelId;
            public int decision;
            public int state;
            public int tierBefore;
            public int tierAfter;
            public int action;
            public float reward;
            public int onlineUpdates;
            public DifficultyObservation observation;
            public string operatorClass;
            public bool developerModified;
        }
    }
}
