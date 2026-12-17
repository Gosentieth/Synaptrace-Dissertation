using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Synaptrace.Telemetry
{
    [Serializable]
    public sealed class LevelTelemetrySnapshot
    {
        public string levelId;
        public int deathCount;
        public int retryCount;
        public int jumpCount;
        public int dodgeCount;
        public int hazardHitCount;
        public int enemyDefeatCount;
        public int damageTakenCount;
        public int shotCount;
        public int hitCount;
        public int successfulShotCount, reloadCount, abilityCount;
        public float damageTaken, damageDealt;
        public float completionTime;
        public float elapsedTime;
        public bool completed;
        public string lastEvent;
    }

    [Serializable]
    public sealed class EncounterAttemptSnapshot
    {
        public string regionId;
        public string zoneId;
        public string encounterId;
        public string difficultyCondition;
        public int attemptNumber;
        public float elapsedTime;
        public int deaths;
        public int retries;
        public int jumps;
        public int dodges;
        public int hazardHits;
        public bool completed;
        public bool abandoned;
    }

    [Serializable]
    public sealed class ExperimentTelemetrySnapshot
    {
        public string sessionId;
        public string exportedUtc;
        public string gameVersion;
        public LevelTelemetrySnapshot level;
        public List<EncounterAttemptSnapshot> encounters;
        public List<TelemetryEvent> events;
        public string operatorClass;
        public bool developerModified;
        public string journeyStart, initialMode, initialClass, modelId;
        public int initialOnlineUpdates;
        public bool onlineLearning, settingsChanged, automated;
        public int relayCount;
        public bool bossDefeated;
    }

    [Serializable] public sealed class TelemetryEvent { public float time; public string utc,kind,detail; }

    public sealed class TelemetryTracker : MonoBehaviour
    {
        private string currentLevelId = "Prototype-01";
        private float completionTime;
        private int deathCount;
        private int retryCount;
        private int jumpCount;
        private int dodgeCount;
        private int hazardHitCount;
        private int enemyDefeatCount;
        private int damageTakenCount;
        private int shotCount;
        private int hitCount;
        private int successfulShotCount,reloadCount,abilityCount;
        private float damageTaken,damageDealt,activeSeconds;
        private bool shotHasHit;
        private readonly List<TelemetryEvent> events=new List<TelemetryEvent>();
        public IReadOnlyList<TelemetryEvent> Events=>events;
        public string SessionId=>sessionId;
        private string sessionId;
        private float nextExport;
        private string journeyStart, initialMode, initialClass, modelId;
        private bool settingsChanged, developerModified, onlineLearning, bossDefeated;
        private int initialOnlineUpdates, relayCount;

        public void BeginJourney(bool resumed, int restoredRelays, bool restoredBoss,
            Synaptrace.Adaptation.DifficultyManager difficulty, string operatorName)
        {
            journeyStart = resumed ? "continued" : "new";
            initialMode = difficulty.ModeLabel;
            initialClass = operatorName;
            modelId = difficulty.ModelId;
            initialOnlineUpdates = difficulty.OnlineUpdateCount;
            onlineLearning = difficulty.CurrentMode == Synaptrace.Adaptation.AdaptationMode.ReinforcementLearning
                && difficulty.OnlineLearningEnabled;
            relayCount = restoredRelays;
            bossDefeated = restoredBoss;
            RecordEvent("journey", journeyStart);
        }

        public void RecordSettingChange(string detail)
        {
            if (journeyStart == null || !running) return;
            settingsChanged = true;
            RecordEvent("settings", detail);
        }

        public void RecordRelay(string id) { relayCount++; RecordEvent("relay", id); }
        public void RecordWardenDefeat() { bossDefeated = true; RecordEvent("boss", "signal-warden"); }
        public string LastExportPath { get; private set; } = "";
        private bool running;
        private bool completed;
        private string lastEvent = "Waiting to start";
        private readonly List<EncounterAttemptSnapshot> encounterAttempts = new List<EncounterAttemptSnapshot>();
        private EncounterAttemptSnapshot activeEncounter;
        private float encounterStartTime;

        public IReadOnlyList<EncounterAttemptSnapshot> EncounterAttempts => encounterAttempts;

        public void BeginLevel(string levelId)
        {
            if (!string.IsNullOrEmpty(sessionId)) ExportSession();
            sessionId = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss") + "-" + Guid.NewGuid().ToString("N").Substring(0,8);
            journeyStart = initialMode = initialClass = modelId = null;
            settingsChanged = developerModified = onlineLearning = bossDefeated = false;
            initialOnlineUpdates = relayCount = 0;
            currentLevelId = string.IsNullOrWhiteSpace(levelId) ? "UnnamedLevel" : levelId;
            completionTime = 0f;
            deathCount = 0;
            retryCount = 0;
            jumpCount = 0;
            dodgeCount = 0;
            hazardHitCount = 0;
            enemyDefeatCount = 0;
            damageTakenCount = 0;
            shotCount = 0;
            hitCount = 0;
            successfulShotCount=reloadCount=abilityCount=0;damageTaken=damageDealt=activeSeconds=0;shotHasHit=false;events.Clear();
            nextExport = Time.unscaledTime + 30f;
            running = true;
            completed = false;
            lastEvent = "Level started";
            encounterAttempts.Clear();
            activeEncounter = null;
            RecordEvent("session", "Level started: " + currentLevelId);
        }

        public void RecordJump()
        {
            if (!running || completed)
            {
                return;
            }

            jumpCount++;
            if (activeEncounter != null) activeEncounter.jumps++;
            RecordEvent("jump", "Jump");
        }

        public void RecordHazardHit(string sourceName)
        {
            if (!running || completed)
            {
                return;
            }

            hazardHitCount++;
            if (activeEncounter != null) activeEncounter.hazardHits++;
            lastEvent = "Hazard hit: " + sourceName;
        }

        public void RecordDodge()
        {
            if (!running || completed)
            {
                return;
            }

            dodgeCount++;
            if (activeEncounter != null) activeEncounter.dodges++;
            RecordEvent("phase", "Phase dodge");
        }

        public void RecordDeath(string sourceName)
        {
            if (!running || completed)
            {
                return;
            }

            deathCount++;
            if (activeEncounter != null) activeEncounter.deaths++;
            lastEvent = "Death: " + sourceName;
            RecordEvent("death",sourceName);
        }

        public void RecordRetry(string reason)
        {
            if (!running || completed)
            {
                return;
            }

            retryCount++;
            if (activeEncounter != null)
            {
                activeEncounter.retries++;
                AbandonActiveEncounter();
            }
            RecordEvent("retry", reason);
        }

        public void RecordCompletion()
        {
            if (!running || completed)
            {
                return;
            }

            completionTime = activeSeconds;
            if (activeEncounter != null) CompleteEncounter(activeEncounter.encounterId);
            completed = true;
            running = false;
            RecordEvent("completion", "Level completed");
            ExportSession();
        }

        public void RecordEnemyDefeat() { if (running && !completed) { enemyDefeatCount++;RecordEvent("defeat", "Enemy defeated"); } }
        public void RecordShot() { if (running && !completed) { shotCount++; shotHasHit=false; } }
        public void RecordHit() { if (running && !completed) { hitCount++; if(!shotHasHit) { successfulShotCount++;shotHasHit=true; } } }
        public void RecordDamageDealt(float value) { if(running && !completed) damageDealt+=Mathf.Max(0,value); }
        public void RecordDamage(float value,string source,bool hazard)
        { if(!running || completed) return; damageTakenCount++;damageTaken+=value;if(hazard) RecordHazardHit(source);RecordEvent("damage",source+" / "+value.ToString("F1")); }
        public void RecordReload() { if(running && !completed) { reloadCount++;RecordEvent("reload","Weapon reload"); } }
        public void RecordAbility(string name) { if(running && !completed) { abilityCount++;RecordEvent("ability",name); } }
        public void RecordEvent(string kind,string detail)
        {
            // Persist the flag even after the developer object is destroyed or the event buffer wraps.
            if (kind == "developer") developerModified = true;
            if(events.Count>=2000) events.RemoveAt(0);
            events.Add(new TelemetryEvent { time=activeSeconds,utc=DateTime.UtcNow.ToString("O"),kind=kind,detail=detail });
            lastEvent=kind+": "+detail;
        }

        public LevelTelemetrySnapshot CreateSnapshot()
        {
            LevelTelemetrySnapshot snapshot = new LevelTelemetrySnapshot
            {
                levelId = currentLevelId,
                deathCount = deathCount,
                retryCount = retryCount,
                jumpCount = jumpCount,
                dodgeCount = dodgeCount,
                hazardHitCount = hazardHitCount,
                enemyDefeatCount = enemyDefeatCount,
                damageTakenCount = damageTakenCount,
                shotCount = shotCount,
                hitCount = hitCount,
                successfulShotCount=successfulShotCount,reloadCount=reloadCount,abilityCount=abilityCount,damageTaken=damageTaken,damageDealt=damageDealt,
                completionTime = completionTime,
                elapsedTime = GetElapsedTime(),
                completed = completed,
                lastEvent = lastEvent
            };

            return snapshot;
        }

        public string ToJson()
        {
            return JsonUtility.ToJson(CreateSnapshot(), true);
        }

        public string ToExperimentJson()
        {
            return JsonUtility.ToJson(new ExperimentTelemetrySnapshot
            {
                sessionId = sessionId,
                exportedUtc = DateTime.UtcNow.ToString("O"),
                gameVersion = Application.version,
                level = CreateSnapshot(),
                encounters = new List<EncounterAttemptSnapshot>(encounterAttempts),
                events=new List<TelemetryEvent>(events),operatorClass=FindFirstObjectByType<Synaptrace.Player.OperatorLoadout>()?.Spec.Name,
                developerModified = developerModified || Synaptrace.Core.DeveloperSession.Instance?.Modified == true,
                journeyStart = journeyStart, initialMode = initialMode, initialClass = initialClass,
                initialOnlineUpdates = initialOnlineUpdates, modelId = modelId, onlineLearning = onlineLearning,
                settingsChanged = settingsChanged, relayCount = relayCount, bossDefeated = bossDefeated,
                automated = Array.Exists(Environment.GetCommandLineArgs(), a => a == "-synaptrace-review" || a == "-runTests")
            }, true);
        }

        public void BeginEncounter(string regionId, string zoneId, string encounterId, string difficultyCondition)
        {
            if (!running || completed || string.IsNullOrWhiteSpace(encounterId)) return;
            if (activeEncounter != null && activeEncounter.encounterId == encounterId) return;
            AbandonActiveEncounter();

            int attempt = encounterAttempts.FindAll(item => item.encounterId == encounterId).Count + 1;
            activeEncounter = new EncounterAttemptSnapshot
            {
                regionId = regionId,
                zoneId = zoneId,
                encounterId = encounterId,
                difficultyCondition = string.IsNullOrWhiteSpace(difficultyCondition) ? "static" : difficultyCondition,
                attemptNumber = attempt
            };
            encounterStartTime = activeSeconds;
            encounterAttempts.Add(activeEncounter);
            RecordEvent("encounter", "Started: " + encounterId);
        }

        public void CompleteEncounter(string encounterId)
        {
            if (activeEncounter == null || activeEncounter.encounterId != encounterId) return;
            activeEncounter.elapsedTime = activeSeconds - encounterStartTime;
            activeEncounter.completed = true;
            activeEncounter = null;
            RecordEvent("encounter", "Completed: " + encounterId);
        }

        private void AbandonActiveEncounter()
        {
            if (activeEncounter == null) return;
            activeEncounter.elapsedTime = activeSeconds - encounterStartTime;
            activeEncounter.abandoned = true;
            RecordEvent("encounter", "Abandoned: " + activeEncounter.encounterId);
            activeEncounter = null;
        }

        private float GetElapsedTime()
        {
            if (completed)
            {
                return completionTime;
            }

            if (!running)
            {
                return 0f;
            }

            return activeSeconds;
        }

        public string ExportSession()
        {
            if (string.IsNullOrEmpty(sessionId)) return LastExportPath;
            try
            {
                string directory = Path.Combine(Synaptrace.Core.GameDataPath.Root,"telemetry");
                Directory.CreateDirectory(directory);
                LastExportPath = Path.Combine(directory, sessionId + ".json");
                File.WriteAllText(LastExportPath, ToExperimentJson());
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            { Debug.LogWarning("[Synaptrace] Telemetry export failed: " + e.Message); }
            return LastExportPath;
        }

        private void Update()
        {
            if(running && !completed && Synaptrace.Core.GameFlowController.Instance?.IsGameplayActive==true) activeSeconds+=Time.deltaTime;
            if (activeEncounter != null) activeEncounter.elapsedTime = activeSeconds - encounterStartTime;
            if (running && Time.unscaledTime >= nextExport) { ExportSession(); nextExport = Time.unscaledTime + 30f; }
        }
        private void OnApplicationQuit() { AbandonActiveEncounter(); ExportSession(); }
        private void OnDestroy() { AbandonActiveEncounter(); ExportSession(); }
    }
}
