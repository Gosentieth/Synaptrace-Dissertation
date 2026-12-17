using System.Collections.Generic;
using System.Linq;
using Synaptrace.Adaptation;
using Synaptrace.Combat;
using Synaptrace.Core;
using Synaptrace.Player;
using Synaptrace.Telemetry;
using UnityEngine;

namespace Synaptrace.World
{
    public sealed class OpenWorldProgression : MonoBehaviour
    {
        public static OpenWorldProgression Instance { get; private set; }
        public static bool HasSave => JourneySaveStore.HasSave;
        public PlayerController Player { get; private set; }
        public string CurrentRegionName { get; private set; } = "Ruined Transit Hub";
        public string CurrentRegionId { get; private set; } = "";
        public string CheckpointName { get; private set; } = "Transit arrival";
        public string StatusMessage { get; private set; } = "Restore the four relays. Follow the cyan signal.";
        public string Prompt { get; private set; } = "";
        public int RelayCount => relays.Count;
        public int FragmentCount => fragments.Count;
        public bool BossDefeated { get; private set; }
        public bool JourneyCompleted { get; private set; }
        public float PlaySeconds { get; private set; }
        public float Completion01 => (RelayCount + FragmentCount + (BossDefeated ? 1 : 0) + (JourneyCompleted ? 1 : 0)) / 11f;
        public IReadOnlyList<string> JournalEntries => journal;
        public string Objective => JourneyCompleted ? "The signal is free. The city remembers."
            : RelayCount < 4 ? "Restore the region relays  " + RelayCount + " / 4  ·  follow the lit edges"
            : !BossDefeated ? "Reach Signal Spire and defeat the Signal Warden."
            : "Transmit the restored signal at the Spire terminal.";

        private readonly HashSet<string> discovered = new HashSet<string>();
        private readonly HashSet<string> checkpoints = new HashSet<string>();
        private readonly HashSet<string> relays = new HashSet<string>();
        private readonly HashSet<string> fragments = new HashSet<string>();
        private readonly List<string> journal = new List<string>();
        private readonly List<WorldInteractable> markers = new List<WorldInteractable>();
        private string checkpointId;
        private SignalWarden warden;
        private float nextAutosave;
        private bool journeyStarted;

        private static readonly string[] Stories =
        {
            "01 / LAST DEPARTURE\nThe transit clocks stopped at 04:17. Every departure board still reads HOME. The city did not evacuate. It waited for a signal that never came.",
            "02 / THE SALVAGER\nSomeone kept the basin's turbines turning long after the last crew left. Their notebook contains no names: only repair dates, and the words ONE MORE DAWN.",
            "03 / BELOW THE WATERLINE\nThe district's residents copied their memories into the flood pumps. Each night the machines dream of rain. The water is gone. The dreams remain.",
            "04 / ADAPTATION\nThe neural facility was built to learn from us. It learned our fear first. The Warden calls its endless trials protection. The surviving engineers called it a cage.",
            "05 / A SIGNAL OF OUR OWN\nYou were made to trace a route somebody else chose. Four relays now speak with different voices. At the top of the Spire, you can let them all be heard."
        };

        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void Initialize(PlayerController player)
        {
            Player = player;
            for (int i = 0; i < OpenWorldBootstrapper.Regions.Length; i++)
            {
                var region = OpenWorldBootstrapper.Regions[i];
                AddMarker(region.Id, region.DisplayName, region.Spawn, WorldInteractionKind.Checkpoint, region.Accent);
                AddMarker(region.Id, "Return conduit", region.Shortcut, WorldInteractionKind.Conduit, region.Accent);
                AddMarker(region.Id, i < 4 ? "Restore " + region.DisplayName + " relay" : "Transmit the signal",
                    region.Relay, i < 4 ? WorldInteractionKind.Relay : WorldInteractionKind.Exit, region.Accent);
                AddMarker(region.Id, "Recover memory fragment", region.Sigil, WorldInteractionKind.Fragment, new Color(1f,.76f,.4f));
            }
            AddMarker("spire-arena", "Signal Warden approach", new Vector2(380, 8.75f), WorldInteractionKind.Checkpoint, Color.cyan);
            checkpointId = OpenWorldBootstrapper.Regions[0].Id;
            SetCheckpointPosition(checkpointId);
            RefreshJournal();
        }

        private void AddMarker(string id, string label, Vector2 position, WorldInteractionKind kind, Color accent)
        {
            GameObject marker = new GameObject(kind + " · " + label);
            marker.transform.SetParent(transform, false);
            marker.transform.position = position;
            var interaction = marker.AddComponent<WorldInteractable>();
            interaction.Configure(this, id, label, kind, accent);
            markers.Add(interaction);
        }

        private void Update()
        {
            if (Player == null || !journeyStarted || GameFlowController.Instance == null || !GameFlowController.Instance.IsGameplayActive)
            { Prompt = ""; return; }
            PlaySeconds += Time.deltaTime;
            var region = OpenWorldBootstrapper.Regions.FirstOrDefault(r => Player.transform.position.x >= r.Bounds.xMin && Player.transform.position.x <= r.Bounds.xMax);
            if (region != null && CurrentRegionId != region.Id)
            {
                var telemetry = GetComponent<TelemetryTracker>();
                if (!string.IsNullOrEmpty(CurrentRegionId)) telemetry?.CompleteEncounter("journey-" + CurrentRegionId);
                CurrentRegionId = region.Id;
                CurrentRegionName = region.DisplayName;
                if (discovered.Add(region.Id)) Notify("DISCOVERED / " + region.DisplayName);
                var difficulty = GetComponent<DifficultyManager>();
                telemetry?.BeginEncounter(region.Id, region.Id, "journey-" + region.Id, difficulty != null ? difficulty.ModeLabel : "Static");
            }
            WorldInteractable nearest = null;
            float nearestDistance = 2.0f;
            foreach (var marker in markers)
            {
                float distance = Vector2.Distance(Player.transform.position, marker.transform.position);
                if (distance < 1.35f && marker.Kind == WorldInteractionKind.Checkpoint && checkpointId != marker.RegionId)
                    ActivateCheckpoint(marker.RegionId);
                if (marker.Kind != WorldInteractionKind.Checkpoint && distance < nearestDistance)
                { nearestDistance = distance; nearest = marker; }
            }
            Prompt = nearest != null ? nearest.InteractionPrompt : "";
            if (nearest != null && Input.GetKeyDown(KeyCode.E)) Interact(nearest.Kind, nearest.RegionId);
            if (Player.transform.position.y < -14f) LevelManager.Instance?.RegisterPlayerDeath("the signal void", false);
            if (Time.unscaledTime >= nextAutosave) { SaveGame(); nextAutosave = Time.unscaledTime + 30f; }
            if (RelayCount == 4 && !BossDefeated && warden == null)
                warden = SignalWarden.Create(this, new Vector2(389, 9.65f));
        }

        public bool IsRegionDiscovered(string id) => discovered.Contains(id);
        public bool IsCheckpointUnlocked(string id) => checkpoints.Contains(id);
        public bool IsRelayActive(string id) => relays.Contains(id);
        public bool IsFragmentCollected(string id) => fragments.Contains(id);

        private void StartTracking(bool resumed)
        {
            GetComponent<TelemetryTracker>().BeginJourney(resumed, RelayCount, BossDefeated,
                GetComponent<DifficultyManager>(), Player.GetComponent<OperatorLoadout>().Spec.Name);
        }

        public void NewJourney()
        {
            discovered.Clear(); checkpoints.Clear(); relays.Clear(); fragments.Clear();
            BossDefeated = false; JourneyCompleted = false; PlaySeconds = 0f;
            journeyStarted = true;
            CurrentRegionId = "";
            string first = OpenWorldBootstrapper.Regions[0].Id;
            discovered.Add(first);
            StartTracking(false);
            ActivateCheckpoint(first);
            Player.RespawnAt(OpenWorldBootstrapper.Regions[0].Spawn);
            RefillCore();
            RefreshJournal();
            Notify("TRACE ONLINE / Climb the lit platforms to restore the first relay. E interacts. M opens your map.");
            SaveGame();
        }

        public void ContinueJourney()
        {
            if (!JourneySaveStore.TryRead(JourneySaveStore.SavePath, out JourneySave save)) { NewJourney(); return; }
            discovered.Clear(); checkpoints.Clear(); relays.Clear(); fragments.Clear();
            var validIds = new HashSet<string>(OpenWorldBootstrapper.Regions.Select(r => r.Id));
            foreach (string id in save.discovered) if (validIds.Contains(id)) discovered.Add(id);
            foreach (string id in save.checkpoints) if (validIds.Contains(id) || id == "spire-arena") checkpoints.Add(id);
            foreach (string id in save.relays) if (OpenWorldBootstrapper.Regions.Take(4).Any(r => r.Id == id)) relays.Add(id);
            foreach (string id in save.fragments) if (validIds.Contains(id)) fragments.Add(id);
            BossDefeated = save.bossDefeated && RelayCount == 4;
            JourneyCompleted = save.completed && BossDefeated;
            PlaySeconds = Mathf.Max(0f, save.playSeconds);
            checkpointId = checkpoints.Contains(save.checkpointId) ? save.checkpointId : OpenWorldBootstrapper.Regions[0].Id;
            checkpoints.Add(checkpointId);
            journeyStarted = true;
            CurrentRegionId = "";
            StartTracking(true);
            SetCheckpointPosition(checkpointId);
            Player.RespawnAt(FindFirstObjectByType<PlayerSpawnPoint>().transform.position);
            RefillCore();
            RefreshJournal();
            Notify("TRACE RESTORED / " + CheckpointName);
        }

        public void ActivateCheckpoint(string id)
        {
            if (!SetCheckpointPosition(id)) return;
            checkpointId = id;
            checkpoints.Add(id);
            GetComponent<TelemetryTracker>()?.RecordEvent("camp", id);
            RefillCore();
            Notify("CAMP / " + CheckpointName + " · Core replenished");
            Synaptrace.Audio.SynaptraceAudio.PlayCheckpoint();
            SaveGame();
        }

        private bool SetCheckpointPosition(string id)
        {
            var region = OpenWorldBootstrapper.Regions.FirstOrDefault(r => r.Id == id);
            if (region == null && id != "spire-arena") return false;
            Vector2 location = region != null ? region.Spawn : new Vector2(380, 8.75f);
            CheckpointName = region != null ? region.DisplayName : "Signal Warden approach";
            var spawn = FindFirstObjectByType<PlayerSpawnPoint>();
            if (spawn != null) spawn.transform.position = location;
            return true;
        }

        public bool TravelToRegion(string id)
        {
            if (!checkpoints.Contains(id) || !journeyStarted) { Notify("Discover that checkpoint before travelling."); return false; }
            ActivateCheckpoint(id);
            Player.RespawnAt(FindFirstObjectByType<PlayerSpawnPoint>().transform.position);
            GetComponent<DifficultyManager>()?.NotifyRelocation();
            GameFlowController.Instance?.ApplyControlsToCurrentPlayer();
            Notify("CONDUIT LINK / " + CheckpointName);
            return true;
        }

        public bool Interact(WorldInteractionKind kind, string id)
        {
            int index = System.Array.FindIndex(OpenWorldBootstrapper.Regions, r => r.Id == id);
            if (!journeyStarted || index < 0) return false;
            switch (kind)
            {
                case WorldInteractionKind.Relay:
                    if (index >= 4 || !relays.Add(id)) return false;
                    GetComponent<TelemetryTracker>()?.RecordRelay(id);
                    Notify("RELAY RESTORED / " + RelayCount + " of 4 · " + (RelayCount == 4 ? "The Signal Warden is awake." : "A new voice joins the network."));
                    RefillCore(); break;
                case WorldInteractionKind.Fragment:
                    if (!fragments.Add(id)) return false;
                    RefreshJournal(); Notify("MEMORY RECOVERED / " + FragmentCount + " of 5 · Press J to read."); break;
                case WorldInteractionKind.Conduit:
                    return TravelToRegion(OpenWorldBootstrapper.Regions[0].Id);
                case WorldInteractionKind.Exit:
                    if (RelayCount < 4) { Notify("TRANSMISSION SEALED / Restore all four region relays."); return false; }
                    if (!BossDefeated) { Notify("WARDEN LOCK / Defeat the Signal Warden to free the transmission."); return false; }
                    JourneyCompleted = true; SaveGame(); LevelManager.Instance?.CompleteLevel(); return true;
                default: return false;
            }
            SaveGame();
            if (kind == WorldInteractionKind.Relay) Synaptrace.Audio.SynaptraceAudio.PlayRelay();
            else if (kind == WorldInteractionKind.Fragment) Synaptrace.Audio.SynaptraceAudio.PlayPickup();
            return true;
        }

        public void NotifyBossDefeated()
        { BossDefeated = true; GetComponent<TelemetryTracker>()?.RecordWardenDefeat(); Notify("WARDEN SILENCED / The terminal at the eastern edge is ready. Press E to transmit."); SaveGame(); }

        public void OnPlayerRespawn()
        { CurrentRegionId = ""; RefillCore(); warden?.ResetEncounter(); }

        private void RefillCore() { Player?.GetComponent<PlayerWeaponController>()?.RefillAtCheckpoint(); Player?.GetComponent<PlayerVitality>()?.Restore(); }
        public void Notify(string message) { StatusMessage = message; FindFirstObjectByType<Synaptrace.UI.PrototypeHUD>()?.SetStatus(message); }

        private void RefreshJournal()
        {
            journal.Clear();
            for (int i = 0; i < OpenWorldBootstrapper.Regions.Length; i++)
                journal.Add(fragments.Contains(OpenWorldBootstrapper.Regions[i].Id) ? Stories[i] : "0" + (i + 1) + " / UNRECOVERED\nExplore " + OpenWorldBootstrapper.Regions[i].DisplayName + " to recover this memory.");
        }

        public void SaveGame()
        {
            if (!journeyStarted) return;
            if (!JourneySaveStore.Write(JourneySaveStore.SavePath, new JourneySave
            {
                checkpointId = checkpointId, discovered = discovered.OrderBy(x => x).ToArray(), checkpoints = checkpoints.OrderBy(x => x).ToArray(),
                relays = relays.OrderBy(x => x).ToArray(), fragments = fragments.OrderBy(x => x).ToArray(),
                bossDefeated = BossDefeated, completed = JourneyCompleted, playSeconds = PlaySeconds
            })) StatusMessage = "SAVE UNAVAILABLE / Check the game data folder permissions.";
        }
        private void OnApplicationPause(bool paused) { if (paused) SaveGame(); }
        private void OnApplicationQuit() { SaveGame(); }
    }
}
