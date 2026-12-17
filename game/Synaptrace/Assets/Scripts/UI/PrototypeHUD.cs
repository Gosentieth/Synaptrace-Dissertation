using Synaptrace.Adaptation;
using Synaptrace.Audio;
using Synaptrace.Combat;
using Synaptrace.Core;
using Synaptrace.Player;
using Synaptrace.Telemetry;
using Synaptrace.World;
using UnityEngine;

namespace Synaptrace.UI
{
    /// <summary>Resolution-independent expedition interface. Research instrumentation is opt-in with F3.</summary>
    public sealed partial class PrototypeHUD : MonoBehaviour
    {
        private enum Surface { None, Map, Journal, Settings, Controls, ConfirmNew, Classes, Developer }
        public static bool IsTitleOverlayOpen { get; private set; }
        [SerializeField] private bool showTelemetryPanel;
        private static readonly Color Ink = new Color(0.035f, 0.055f, 0.071f);
        private static readonly Color Paper = new Color(0.94f, 0.94f, 0.86f);
        private static readonly Color Muted = new Color(0.65f, 0.75f, 0.75f);
        private static readonly Color Cyan = new Color(0.38f, 0.91f, 0.87f);
        private static readonly Color Sand = new Color(0.96f, 0.69f, 0.39f);
        private GUIStyle hero, heading, subheading, body, small, micro, button, secondary, tagStyle, mapLabel, headline, centeredBody;
        private Texture2D white;
        private Surface surface;
        private PlayerController player;
        private PlayerWeaponController weapon;
        private DifficultyManager difficulty;
        private float refreshAt, noticeUntil, regionTitleUntil;
        private string notice = "", lastWorldStatus = "", lastRegion = "";
        private Vector2 journalScroll;
        private bool resetLearningArmed;
        private readonly System.Collections.Generic.List<Texture2D> textures = new System.Collections.Generic.List<Texture2D>();

        private void Awake()
        {
            showTelemetryPanel = false;
            SynaptraceAudio.EnsureExists();
            if (PlayerPrefs.HasKey("Synaptrace.Fullscreen")) Screen.fullScreen = PlayerPrefs.GetInt("Synaptrace.Fullscreen") == 1;
        }

        public void SetStatus(string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            notice = message;
            noticeUntil = Time.unscaledTime + 4.5f;
        }

        public void ShowMapForReview() { ShowSurface(Surface.Map, GameFlowController.EnsureExists()); }
        public void ShowJournalForReview() { ShowSurface(Surface.Journal, GameFlowController.EnsureExists()); }

        private void Update()
        {
            GameFlowController flow = GameFlowController.Instance;
            if (flow == null) return;
            if (Time.unscaledTime >= refreshAt)
            {
                refreshAt = Time.unscaledTime + 0.75f;
                if (player == null) player = FindFirstObjectByType<PlayerController>();
                if (weapon == null) weapon = FindFirstObjectByType<PlayerWeaponController>();
                if (difficulty == null) difficulty = FindFirstObjectByType<DifficultyManager>();
            }
            if (Input.GetKeyDown(KeyCode.F3) && DeveloperSession.Instance?.Overlay==true) showTelemetryPanel = !showTelemetryPanel;
            if (flow.IsGameplayActive && surface != Surface.None) { surface = Surface.None; resetLearningArmed = false; }
            if (flow.State == GameFlowController.FlowState.Playing || flow.State == GameFlowController.FlowState.Paused)
            {
                if (Input.GetKeyDown(KeyCode.M)) ToggleSurface(Surface.Map, flow);
                if (Input.GetKeyDown(KeyCode.J)) ToggleSurface(Surface.Journal, flow);
            }
            IsTitleOverlayOpen = flow.State == GameFlowController.FlowState.Title && surface != Surface.None;
            if (IsTitleOverlayOpen && Input.GetKeyDown(KeyCode.Escape)) { surface = Surface.None; resetLearningArmed = false; }
            OpenWorldProgression world = OpenWorldProgression.Instance;
            if (world == null || !flow.IsGameplayActive) return;
            if (lastRegion != world.CurrentRegionName)
            {
                lastRegion = world.CurrentRegionName;
                regionTitleUntil = Time.unscaledTime + 4.5f;
            }
            if (!string.IsNullOrEmpty(world.StatusMessage) && world.StatusMessage != lastWorldStatus)
            {
                lastWorldStatus = world.StatusMessage;
                SetStatus(world.StatusMessage);
            }
        }

        private void OnGUI()
        {
            EnsureStyles();
            Matrix4x4 original = GUI.matrix;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 1280f * scale) * 0.5f, (Screen.height - 720f * scale) * 0.5f, 0f), Quaternion.identity, new Vector3(scale, scale, 1f));
            GameFlowController flow = GameFlowController.EnsureExists();
            OpenWorldProgression world = OpenWorldProgression.Instance;
            if (flow.State != GameFlowController.FlowState.Title && flow.State != GameFlowController.FlowState.CampaignComplete) DrawLiveHud(flow, world);
            switch (flow.State)
            {
                case GameFlowController.FlowState.Title: DrawTitle(flow); break;
                case GameFlowController.FlowState.Paused: DrawPaused(flow, world); break;
                case GameFlowController.FlowState.PlayerDown: DrawPlayerDown(world); break;
                case GameFlowController.FlowState.LevelComplete:
                    Scrim(); Label(new Rect(300, 294, 680, 40), "REGION STABILIZED", tagStyle, Cyan);
                    Label(new Rect(300, 344, 680, 59), "Following the signal...", mapLabel, Paper); break;
                case GameFlowController.FlowState.CampaignComplete: DrawComplete(flow, world); break;
            }
            if (showTelemetryPanel && (flow.IsGameplayActive || (flow.State == GameFlowController.FlowState.Paused && surface == Surface.None))) DrawResearch();
            GUI.matrix = original;
        }

        private void DrawLiveHud(GameFlowController flow, OpenWorldProgression world)
        {
            Panel(new Rect(28, 25, 348, 113), 0.91f);
            Fill(new Rect(28, 25, 3, 113), Cyan);
            Label(new Rect(47, 38, 310, 18), "SYNAPTRACE    /    FIELD LINK", micro, Cyan);
            Label(new Rect(46, 60, 310, 28), world != null ? world.CurrentRegionName : flow.CurrentLevelName, heading, Paper);
            Label(new Rect(47, 94, 310, 35), world != null ? world.Objective : flow.CurrentObjective, small, Muted);
            DrawMiniMap(world);
            if (world != null)
            {
                for (int i = 0; i < 4; i++) Diamond(new Vector2(47 + i * 25, 159), 4, i < world.RelayCount ? Cyan : new Color(0.23f, 0.3f, 0.31f));
                Label(new Rect(141, 149, 218, 23), world.RelayCount + " / 4 RELAYS RESTORED", micro, Paper);
            }
            DrawWeaponHud();
            DrawVitality();
            SignalWarden boss = SignalWarden.Instance;
            if (boss != null && boss.IsEngaged && boss.Health01 > 0f)
            {
                Panel(new Rect(430, 29, 420, 55), 0.92f);
                Label(new Rect(450, 36, 380, 24), "SIGNAL WARDEN    /    " + boss.PhaseName, tagStyle, Sand);
                ProgressBar(new Rect(450, 70, 380, 3), boss.Health01, Sand);
            }
            if (flow.IsGameplayActive)
            {
                if (world != null && !string.IsNullOrEmpty(world.Prompt))
                {
                    Panel(new Rect(374, 572, 532, 55), 0.95f);
                    Label(new Rect(393, 579, 494, 39), world.Prompt, subheading, Paper);
                }
                else if (Time.unscaledTime < noticeUntil && !string.IsNullOrEmpty(notice))
                {
                    Panel(new Rect(378, 577, 524, 50), 0.91f);
                    Label(new Rect(394, 583, 492, 37), notice, small, Cyan);
                }
                if (Time.unscaledTime < regionTitleUntil && (boss == null || !boss.IsEngaged))
                {
                    float a = Mathf.Clamp01((regionTitleUntil - Time.unscaledTime) * 0.8f);
                    Label(new Rect(390, 78, 500, 22), "ENTERING THE NETWORK", tagStyle, new Color(Sand.r, Sand.g, Sand.b, a));
                    Label(new Rect(390, 104, 500, 37), lastRegion, mapLabel, new Color(Paper.r, Paper.g, Paper.b, a));
                }
            }
            Panel(new Rect(28, 656, 1224, 36), 0.78f);
            Label(new Rect(44, 662, 945, 23), "A / D  MOVE    SPACE  JUMP    SHIFT  PHASE    LMB  FIRE    RMB  CHARGE    Q  ABILITY    R  RELOAD    E  USE", micro, Muted);
            if (Click(new Rect(987, 660, 92, 26), "M  MAP", false, flow.IsGameplayActive)) ToggleSurface(Surface.Map, flow);
            if (Click(new Rect(1088, 660, 148, 26), "ESC  PAUSE", false, flow.IsGameplayActive)) flow.PauseGame();
        }

        private void DrawWeaponHud()
        {
            if (weapon == null) return;
            Panel(new Rect(28, 558, 294, 81), 0.91f);
            Label(new Rect(45, 567, 256, 16), weapon.IsArmed ? weapon.ActiveWeaponName : "EQUIPMENT", micro, Muted);
            if (!weapon.IsArmed) Label(new Rect(45, 589, 256, 25), "Find a weapon core", subheading, Sand);
            else
            {
                Label(new Rect(45, 585, 80, 32), weapon.MagazineAmmo.ToString("00"), heading, weapon.MagazineAmmo == 0 ? Sand : Paper);
                Label(new Rect(90, 591, 105, 22), "/ " + weapon.ReserveAmmo.ToString("000"), small, Muted);
                Label(new Rect(164, 588, 140, 24), weapon.IsReloading ? "RELOADING" : weapon.IsCharging ? "CHARGING" : "PRIMARY / BOLT", micro, weapon.IsCharging ? Cyan : Muted);
                if (weapon.IsCharging) ProgressBar(new Rect(45, 618, 259, 3), weapon.Charge01, Cyan);
                if (weapon.IsReloading) ProgressBar(new Rect(45, 614, 259, 3), weapon.Reload01, Sand);
            }
            if (player != null)
            {
                Label(new Rect(45, 620, 138, 15), player.IsPhasing ? "PHASING" : "PHASE DRIVE", micro, Muted);
                ProgressBar(new Rect(174, 626, 130, 3), player.PhaseReady01, Cyan);
            }
        }

        private void DrawMiniMap(OpenWorldProgression world)
        {
            Panel(new Rect(978, 25, 274, 119), 0.91f);
            Label(new Rect(994, 35, 238, 18), "REGIONAL LINK    /    M TO EXPAND", micro, Muted);
            OpenWorldRegion[] regions = OpenWorldBootstrapper.Regions;
            if (regions == null || regions.Length == 0) return;
            float width = 236f / regions.Length;
            for (int i = 0; i < regions.Length; i++)
            {
                bool known = world != null && world.IsRegionDiscovered(regions[i].Id);
                Fill(new Rect(996 + i * width, 71, width - 3, 12), known ? regions[i].Accent : new Color(0.18f, 0.23f, 0.25f));
                if (i < 4) Diamond(new Vector2(996 + i * width + width * 0.55f, 61), 3,
                    world != null && world.IsRelayActive(regions[i].Id) ? Cyan : Muted);
            }
            if (player != null)
            {
                float x = Mathf.InverseLerp(regions[0].Bounds.xMin, regions[regions.Length - 1].Bounds.xMax, player.transform.position.x);
                Diamond(new Vector2(996 + x * 232, 91), 4, Paper);
            }
            Label(new Rect(994, 106, 230, 22), world == null ? "NETWORK OFFLINE" : world.FragmentCount + " / 5 MEMORIES RECOVERED", micro, Muted);
        }

        private void DrawTitle(GameFlowController flow)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = surface == Surface.None;
            Scrim(0.96f);
            DrawOperatorPortrait(new Rect(621,268,165,295),OperatorCatalog.Get(OperatorCatalog.Selected));
            Label(new Rect(617,586,180,30),OperatorCatalog.Get(OperatorCatalog.Selected).Name,tagStyle,OperatorCatalog.Get(OperatorCatalog.Selected).Color);
            float districtDividerX = 808f;
            Line(new Vector2(districtDividerX, 98), new Vector2(1162, 98), new Color(0.4f, 0.54f, 0.51f, 0.3f));
            Line(new Vector2(districtDividerX, 98), new Vector2(districtDividerX, 598), new Color(0.4f, 0.54f, 0.51f, 0.3f));
            Label(new Rect(80, 107, 600, 25), "A JOURNEY THROUGH A SLEEPING NETWORK", micro, Sand);
            Label(new Rect(76, 143, 682, 88), "SYNAPTRACE", hero, Paper);
            Label(new Rect(82, 247, 546, 83), "The city went silent.\nYour signal can wake it.", headline, Paper);
            Label(new Rect(83, 347, 491, 63), "Explore five connected districts. Restore the relays, recover the lost memories, and reach the Signal Spire.", body, Muted);
            bool hasSave = OpenWorldProgression.HasSave;
            if (Click(new Rect(83, 440, 314, 49), hasSave ? "CONTINUE JOURNEY   [ ENTER ]" : "BEGIN JOURNEY   [ ENTER ]", true))
            {
                surface = Surface.None;
                if (hasSave) flow.ContinueCampaign(); else flow.StartCampaign();
            }
            if (hasSave && Click(new Rect(413, 440, 199, 49), "NEW JOURNEY")) surface = Surface.ConfirmNew;
            if (Click(new Rect(83, 505, 145, 39), "SETTINGS")) surface = Surface.Settings;
            if (Click(new Rect(241, 505, 185, 39), "HOW TO PLAY")) surface = Surface.Controls;
            if (Click(new Rect(439, 505, 173, 39), "QUIT")) flow.QuitGame();
            if (Click(new Rect(83,562,529,39),"CHOOSE CLASS   /   "+OperatorCatalog.Get(OperatorCatalog.Selected).Name)) surface=Surface.Classes;
            Label(new Rect(81, 638, 670, 30), "EXPLORE FREELY     /     ADAPTIVE ENCOUNTERS     /     EVERY TRACE MATTERS", micro, Muted);
            Label(new Rect(810, 112, 390, 24), "THE FIVE DISTRICTS", micro, Sand);
            OpenWorldRegion[] regions = OpenWorldBootstrapper.Regions;
            string[] details = { "The first signal", "Beneath the rust and sand", "Memories below the surface", "Where the network learns", "The heart of the silence" };
            for (int i = 0; regions != null && i < regions.Length; i++)
            {
                float y = 171 + i * 77;
                Diamond(new Vector2(821, y + 10), 5, regions[i].Accent);
                if (i < regions.Length - 1) Line(new Vector2(821, y + 26), new Vector2(821, y + 63), new Color(0.3f, 0.39f, 0.4f, 0.7f));
                Label(new Rect(848, y - 4, 333, 31), regions[i].DisplayName, subheading, Paper);
                Label(new Rect(848, y + 25, 333, 24), details[Mathf.Min(i, 4)], small, Muted);
            }
            GUI.enabled = wasEnabled;
            if (surface == Surface.Settings) { Scrim(); DrawSettings(flow); }
            if (surface == Surface.Classes) { Scrim(); DrawClasses(flow); }
            if (surface == Surface.Developer) { Scrim(); DrawDeveloper(flow); }
            if (surface == Surface.Controls) { Scrim(); DrawControls(flow); }
            if (surface == Surface.ConfirmNew) DrawNewJourneyConfirmation(flow);
            IsTitleOverlayOpen = surface != Surface.None;
        }

        private void DrawPaused(GameFlowController flow, OpenWorldProgression world)
        {
            Scrim();
            switch (surface)
            {
                case Surface.Map: DrawWorldMap(flow, world); return;
                case Surface.Journal: DrawJournal(flow, world); return;
                case Surface.Settings: DrawSettings(flow); return;
                case Surface.Classes: DrawClasses(flow); return;
                case Surface.Developer: DrawDeveloper(flow); return;
                case Surface.Controls: DrawControls(flow); return;
            }
            Panel(new Rect(389, 89, 502, 542), 0.99f);
            Label(new Rect(424, 116, 430, 24), "SIGNAL HELD", micro, Sand);
            Label(new Rect(422, 150, 430, 49), "Take a breath.", headline, Paper);
            Label(new Rect(424, 216, 430, 26), world != null ? world.CurrentRegionName : flow.CurrentLevelName, body, Muted);
            if (Click(new Rect(424, 263, 432, 45), "RESUME JOURNEY   [ ESC ]", true)) flow.ResumeGame();
            if (Click(new Rect(424, 321, 207, 39), "WORLD MAP   [ M ]")) surface = Surface.Map;
            if (Click(new Rect(649, 321, 207, 39), "JOURNAL   [ J ]")) surface = Surface.Journal;
            if (Click(new Rect(424, 373, 207, 39), "SETTINGS")) surface = Surface.Settings;
            if (Click(new Rect(649, 373, 207, 39), "CONTROLS")) surface = Surface.Controls;
            if (Click(new Rect(424, 425, 432, 39), "RETURN TO CHECKPOINT"))
            {
                surface = Surface.None;
                if (LevelManager.Instance != null) LevelManager.Instance.RestartLevelFromInput();
                flow.ResumeGame();
            }
            if (Click(new Rect(424, 477, 432, 39), "SAVE & RETURN TO TITLE"))
            {
                if (world != null) world.SaveGame();
                surface = Surface.None;
                flow.ReturnToTitle();
            }
            Label(new Rect(424, 540, 432, 59), "Last stable trace: " + (world != null ? world.CheckpointName : "region entrance") + "\nProgress saves at checkpoints and restored relays.", small, Muted);
        }

        private void DrawWorldMap(GameFlowController flow, OpenWorldProgression world)
        {
            WindowHeader("WORLD MAP", "One city. Five districts. Follow your own trace.", flow, "M  CLOSE");
            Rect chart = new Rect(99, 215, 1082, 225);
            OpenWorldRegion[] regions = OpenWorldBootstrapper.Regions;
            if (regions == null || regions.Length == 0) return;
            float minX = regions[0].Bounds.xMin, maxX = regions[regions.Length - 1].Bounds.xMax;
            for (int i = 0; i < regions.Length; i++)
            {
                OpenWorldRegion region = regions[i];
                bool discovered = world != null && world.IsRegionDiscovered(region.Id);
                bool travelUnlocked = world != null && world.IsCheckpointUnlocked(region.Id);
                float left = chart.x + Mathf.InverseLerp(minX, maxX, region.Bounds.xMin) * chart.width;
                float right = chart.x + Mathf.InverseLerp(minX, maxX, region.Bounds.xMax) * chart.width;
                Color tint = discovered ? region.Accent : Muted;
                Fill(new Rect(left, chart.y, right - left - 7, chart.height), new Color(tint.r, tint.g, tint.b, discovered ? 0.09f : 0.035f));
                Fill(new Rect(left, chart.y, right - left - 7, 2), new Color(tint.r, tint.g, tint.b, 0.8f));
                Label(new Rect(left + 10, chart.y + 15, right - left - 24, 24), "0" + (i + 1) + "  /  " + (discovered ? "DISCOVERED" : "UNCHARTED"), micro, tint);
                Label(new Rect(left + 10, chart.y + 45, right - left - 24, 53), region.DisplayName, subheading, discovered ? Paper : Muted);
                Vector2 checkpoint = MapPoint(region.Spawn, chart, minX, maxX);
                Vector2 relay = MapPoint(region.Relay, chart, minX, maxX);
                Vector2 memory = MapPoint(region.Sigil, chart, minX, maxX);
                if (discovered)
                {
                    Line(checkpoint, new Vector2(relay.x, checkpoint.y), new Color(tint.r, tint.g, tint.b, 0.5f), 2);
                    Line(new Vector2(relay.x, checkpoint.y), relay, new Color(tint.r, tint.g, tint.b, 0.5f), 2);
                    Line(new Vector2(memory.x, checkpoint.y), memory, new Color(tint.r, tint.g, tint.b, 0.3f));
                    Diamond(checkpoint, 5, Sand);
                    Diamond(relay, 6, i == regions.Length - 1 ? (world.BossDefeated ? Cyan : Sand) : world.IsRelayActive(region.Id) ? Cyan : Muted);
                    Fill(new Rect(memory.x - 3, memory.y - 3, 6, 6), world.IsFragmentCollected(region.Id) ? Cyan : Muted);
                }
                if (Click(new Rect(left, 471, right - left - 9, 43), travelUnlocked ? "TRAVEL TO DISTRICT" : "FIND CHECKPOINT", false, travelUnlocked))
                {
                    if (world.TravelToRegion(region.Id)) { surface = Surface.None; flow.ResumeGame(); }
                    else SetStatus("Discover this district's checkpoint to unlock travel.");
                }
            }
            if (player != null)
            {
                Vector2 p = MapPoint(player.transform.position, chart, minX, maxX);
                Diamond(p, 8, Paper); Diamond(p, 3, Ink);
            }
            Diamond(new Vector2(107, 555), 5, Paper);
            Label(new Rect(122, 543, 140, 28), "YOUR TRACE", micro, Muted);
            Diamond(new Vector2(290, 555), 5, Sand);
            Label(new Rect(305, 543, 155, 28), "CHECKPOINT", micro, Muted);
            Diamond(new Vector2(478, 555), 5, Cyan);
            Label(new Rect(493, 543, 155, 28), "ACTIVE RELAY", micro, Muted);
            Fill(new Rect(660, 552, 6, 6), Muted);
            Label(new Rect(676, 543, 200, 28), "MEMORY FRAGMENT", micro, Muted);
            Label(new Rect(101, 592, 1060, 37), "Regional overview. Activated checkpoints allow free travel; upper and underground routes reward exploration.", small, Muted);
        }

        private void DrawJournal(GameFlowController flow, OpenWorldProgression world)
        {
            WindowHeader("FIELD JOURNAL", "Fragments of a city that has not quite forgotten.", flow, "J  CLOSE");
            Label(new Rect(100, 202, 327, 23), "YOUR OBJECTIVE", micro, Sand);
            Label(new Rect(100, 240, 310, 112), world != null ? world.Objective : "Restore the sleeping network.", subheading, Paper);
            Label(new Rect(100, 377, 318, 53), world != null ? world.RelayCount + " / 4 relays restored\n" + world.FragmentCount + " / 5 memories recovered" : "No trace recorded.", body, Muted);
            Label(new Rect(100, 463, 318, 115), "Relays reconnect the city. Memory fragments tell its story. Search the lower passages in each district to recover every fragment.", body, Muted);
            Line(new Vector2(452, 203), new Vector2(452, 614), new Color(0.23f, 0.31f, 0.32f));
            int count = world != null && world.JournalEntries != null ? world.JournalEntries.Count : 0;
            float height = 0;
            for (int i = 0; i < count; i++) height += Mathf.Max(124, body.CalcHeight(new GUIContent(world.JournalEntries[i]), 636) + 63);
            journalScroll = GUI.BeginScrollView(new Rect(490, 203, 682, 413), journalScroll, new Rect(0, 0, 658, Mathf.Max(412, height)), false, false);
            if (count == 0)
            {
                Label(new Rect(0, 4, 600, 25), "THE FIRST BLANK PAGE", micro, Sand);
                Label(new Rect(0, 49, 623, 96), "There are traces of life beneath the city. Find a memory fragment to uncover the people who once kept this network alive.", body, Muted);
            }
            float y = 0;
            for (int i = 0; i < count; i++)
            {
                string entry = world.JournalEntries[i];
                float entryHeight = Mathf.Max(61, body.CalcHeight(new GUIContent(entry), 636));
                bool recovered = i < OpenWorldBootstrapper.Regions.Length && world.IsFragmentCollected(OpenWorldBootstrapper.Regions[i].Id);
                Label(new Rect(0, y, 630, 25), (recovered ? "RECOVERED MEMORY" : "MISSING MEMORY") + "   /   " + (i + 1).ToString("00"), micro, recovered ? Sand : Muted);
                Label(new Rect(0, y + 36, 636, entryHeight), entry, body, Paper);
                y += entryHeight + 63;
            }
            GUI.EndScrollView();
        }

        private void DrawSettings(GameFlowController flow)
        {
            WindowHeader("SETTINGS", "Make the journey your own.", flow, "BACK", false);
            Label(new Rect(100, 201, 500, 27), "SOUND & DISPLAY", micro, Sand);
            float master = VolumeSlider(248, "Master volume", SynaptraceAudio.MasterVolume);
            float music = VolumeSlider(304, "Music", SynaptraceAudio.MusicVolume);
            float effects = VolumeSlider(360, "Sound effects", SynaptraceAudio.EffectsVolume);
            if (Mathf.Abs(master - SynaptraceAudio.MasterVolume) > 0.001f || Mathf.Abs(music - SynaptraceAudio.MusicVolume) > 0.001f || Mathf.Abs(effects - SynaptraceAudio.EffectsVolume) > 0.001f)
                SynaptraceAudio.SetVolumes(master, music, effects);
            if (Click(new Rect(100, 438, 448, 42), "FULLSCREEN   " + (Screen.fullScreen ? "ON" : "OFF")))
            {
                bool fullscreen = !Screen.fullScreen;
                Screen.fullScreen = fullscreen;
                PlayerPrefs.SetInt("Synaptrace.Fullscreen", fullscreen ? 1 : 0);
                PlayerPrefs.Save();
            }
            if(Click(new Rect(100,506,448,42),"OPERATOR CLASSES")) surface=Surface.Classes;
            if(Click(new Rect(100,565,448,42),"DEVELOPER TOOLS")) surface=Surface.Developer;
            Line(new Vector2(606, 204), new Vector2(606, 614), new Color(0.23f, 0.31f, 0.32f));
            Label(new Rect(655, 201, 500, 27), "ENCOUNTER ADAPTATION", micro, Sand);
            string[] names = { "STATIC", "RULE BASED", "Q-LEARNING" };
            int selected = difficulty != null ? (int)difficulty.CurrentMode : 2;
            for (int i = 0; i < names.Length; i++)
            {
                if (Click(new Rect(655 + i * 170, 246, 158, 42), names[i], selected == i))
                {
                    if (difficulty == null) difficulty = FindFirstObjectByType<DifficultyManager>();
                    if (difficulty != null) difficulty.SetMode((AdaptationMode)i);
                }
            }
            string explanation = selected == 0 ? "A consistent challenge. Encounter settings stay fixed throughout your journey."
                : selected == 1 ? "Clear rules adjust the challenge using recent performance. No learning model is used."
                : "A simulation-pretrained Q-learning policy observes your play and adjusts encounter difficulty. It continues learning locally as you explore.";
            Label(new Rect(655, 315, 495, 95), explanation, body, Paper);
            Label(new Rect(655, 428, 495, 57), difficulty != null ? difficulty.CurrentPolicySummary : "Adaptive encounters begin when your journey starts.", small, Muted);
            if (Click(new Rect(655, 504, 495, 39), "LIVE TELEMETRY & TEST CONTROLS")) surface=Surface.Developer;
            if (Click(new Rect(655, 555, 495, 37), resetLearningArmed ? "CONFIRM: RESET LOCAL LEARNING" : "RESET LEARNED POLICY"))
            {
                if (resetLearningArmed && difficulty != null) { difficulty.ResetLearning(); resetLearningArmed = false; SetStatus("Local policy restored to the simulation-trained baseline."); }
                else resetLearningArmed = true;
            }
        }

        private void DrawControls(GameFlowController flow)
        {
            WindowHeader("HOW TO PLAY", "Learn the movement. Read the city. Keep the signal alive.", flow, "BACK", false);
            string[] keys = { "A / D  or  LEFT / RIGHT", "SPACE / W / UP", "SHIFT", "LEFT MOUSE / RIGHT MOUSE", "Q", "R", "E", "M / J", "ESC / F3 / F5" };
            string[] descriptions = { "Move through the city", "Jump. Press against walls to slide, then jump away.", "Phase dodge through danger", "Hold left to fire. Hold/release right for charged fire.", "Use your class ability: shield, overdrive or repair", "Reload your weapon", "Use relays, checkpoints, memories and the exit", "Open the world map / field journal", "Pause / enabled dev overlay / return to checkpoint" };
            for (int i = 0; i < keys.Length; i++)
            {
                float y = 208 + i * 40;
                Label(new Rect(101, y, 318, 30), keys[i], micro, i < 3 ? Cyan : Sand);
                Label(new Rect(441, y - 2, 720, 32), descriptions[i], body, Paper);
                Line(new Vector2(100, y + 31), new Vector2(1167, y + 31), new Color(0.16f, 0.22f, 0.23f));
            }
            Label(new Rect(100, 595, 1070, 37), "Checkpoints preserve your journey. Phase through attacks, explore below the streets, and restore all four relays to open the Spire.", small, Muted);
        }

        private void DrawNewJourneyConfirmation(GameFlowController flow)
        {
            Scrim(); Panel(new Rect(367, 225, 546, 270), 1);
            Label(new Rect(402, 253, 476, 39), "Begin a new journey?", heading, Paper);
            Label(new Rect(402, 307, 476, 70), "This replaces your saved world progress. Your settings and learned policy are kept.", body, Muted);
            if (Click(new Rect(402, 403, 232, 45), "START NEW JOURNEY", true)) { surface = Surface.None; flow.StartCampaign(); }
            if (Click(new Rect(650, 403, 228, 45), "KEEP MY SAVE")) surface = Surface.None;
        }

        private void DrawPlayerDown(OpenWorldProgression world)
        {
            Scrim(0.35f); Panel(new Rect(362, 248, 556, 203), 0.97f);
            Label(new Rect(397, 273, 486, 25), "SIGNAL INTERRUPTED", tagStyle, Sand);
            Label(new Rect(397, 311, 486, 43), "Your trace remains.", mapLabel, Paper);
            Label(new Rect(397, 376, 486, 47), "Reconstructing at " + (world != null ? world.CheckpointName : "the last checkpoint") + "...", centeredBody, Muted);
        }

        private void DrawComplete(GameFlowController flow, OpenWorldProgression world)
        {
            Scrim(0.9f);
            Label(new Rect(230, 95, 820, 28), "THE NETWORK IS AWAKE", tagStyle, Sand);
            Label(new Rect(200, 163, 880, 65), "A CITY REMEMBERS", mapLabel, Paper);
            Label(new Rect(326, 255, 628, 80), "One small signal was enough to break the silence.\nThe relays are restored. Your trace belongs to the city now.", centeredBody, Muted);
            Line(new Vector2(346, 371), new Vector2(934, 371), new Color(0.25f, 0.36f, 0.35f));
            Label(new Rect(350, 393, 290, 25), "JOURNEY TIME", tagStyle, Muted);
            Label(new Rect(647, 393, 286, 25), "RECOVERED MEMORIES", tagStyle, Muted);
            Label(new Rect(350, 429, 290, 47), FormatTime(flow.CampaignElapsedTime), mapLabel, Paper);
            Label(new Rect(647, 429, 286, 47), (world != null ? world.FragmentCount : 0) + " / 5", mapLabel, Cyan);
            if (Click(new Rect(347, 524, 587, 47), "RETURN TO TITLE", true)) { surface = Surface.None; flow.ReturnToTitle(); }
            Label(new Rect(310, 613, 660, 31), "SYNAPTRACE    /    THANK YOU FOR FOLLOWING THE SIGNAL", tagStyle, Muted);
        }

        private void DrawResearch()
        {
            Panel(new Rect(902, 245, 350, 302), 0.97f);
            Label(new Rect(920, 258, 313, 22), "LIVE DIAGNOSTICS    [ F3 ]", micro, Sand);
            LevelTelemetrySnapshot snapshot = GameManager.Instance != null ? GameManager.Instance.GetTelemetrySnapshot() : new LevelTelemetrySnapshot();
            var dev=DeveloperSession.Instance;
            Label(new Rect(920, 290, 313, 53), "FPS  "+(dev?.Fps??0).ToString("0")+"    P95  "+(dev?.P95Ms??0).ToString("0.0")+" ms\nTIME  " + FormatTime(snapshot.elapsedTime) + "    DEATHS  " + snapshot.deathCount, small, Paper);
            if (difficulty == null) return;
            Label(new Rect(920, 349, 313, 27), difficulty.ModeLabel + "  /  " + difficulty.TierLabel, subheading, Cyan);
            Label(new Rect(920, 388, 313, 89), "Decisions " + difficulty.DecisionCount + "    Updates " + difficulty.OnlineUpdateCount
                + "\nReward " + difficulty.LastReward.ToString("+0.000;-0.000;0.000") + "    " + difficulty.LastActionLabel
                + "\nDamage dealt / taken  "+snapshot.damageDealt.ToString("0")+" / "+snapshot.damageTaken.ToString("0")
                + "\n" + (dev?.Modified==true ? "TEST SESSION / LEARNING SUSPENDED" : "Unmodified gameplay session"), small, Muted);
            if (Click(new Rect(920, 498, 312, 31), "OPEN DEVELOPER TOOLS"))
            {
                ShowSurface(Surface.Developer,GameFlowController.EnsureExists());
            }
        }

        private float VolumeSlider(float y, string text, float value)
        {
            Label(new Rect(100, y, 225, 27), text, body, Paper);
            Label(new Rect(498, y, 54, 27), Mathf.RoundToInt(value * 100) + "%", small, Muted);
            return GUI.HorizontalSlider(new Rect(323, y + 9, 156, 20), value, 0, 1);
        }

        private void WindowHeader(string title, string subtitle, GameFlowController flow, string closeLabel, bool resume = true)
        {
            Panel(new Rect(62, 66, 1156, 588), 0.995f);
            Label(new Rect(99, 94, 886, 36), title, heading, Paper);
            Label(new Rect(100, 141, 946, 31), subtitle, body, Muted);
            if (Click(new Rect(1054, 99, 125, 37), closeLabel))
            {
                surface = Surface.None;
                resetLearningArmed = false;
                if (resume && flow.State == GameFlowController.FlowState.Paused) flow.ResumeGame();
            }
            Line(new Vector2(100, 184), new Vector2(1178, 184), new Color(0.25f, 0.33f, 0.34f));
        }

        private void ToggleSurface(Surface next, GameFlowController flow)
        {
            if (flow.State != GameFlowController.FlowState.Playing && flow.State != GameFlowController.FlowState.Paused) return;
            if (surface == next) { surface = Surface.None; flow.ResumeGame(); }
            else ShowSurface(next, flow);
            SynaptraceAudio.PlayUi();
        }

        private void ShowSurface(Surface next, GameFlowController flow)
        {
            if (flow.State != GameFlowController.FlowState.Playing && flow.State != GameFlowController.FlowState.Paused) return;
            surface = next;
            resetLearningArmed = false;
            if (flow.IsGameplayActive) flow.PauseGame();
        }

        private bool Click(Rect rect, string text, bool primary = false, bool enabled = true)
        {
            bool before = GUI.enabled;
            GUI.enabled = enabled && before;
            bool clicked = GUI.Button(rect, text, primary ? button : secondary);
            GUI.enabled = before;
            if (clicked) SynaptraceAudio.PlayUi();
            return clicked;
        }

        private void Panel(Rect rect, float alpha)
        {
            Fill(rect, new Color(Ink.r, Ink.g, Ink.b, alpha));
            Fill(new Rect(rect.x, rect.y, rect.width, 1), new Color(0.3f, 0.43f, 0.43f, 0.34f));
        }

        private void Scrim(float opacity = 0.72f) { Fill(new Rect(0, 0, 1280, 720), new Color(0.015f, 0.024f, 0.03f, opacity)); }
        private void Fill(Rect rect, Color color)
        {
            Color before = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, white);
            GUI.color = before;
        }

        private void Label(Rect rect, string text, GUIStyle style, Color color)
        {
            Color before = GUI.contentColor;
            GUI.contentColor = color;
            GUI.Label(rect, text ?? string.Empty, style);
            GUI.contentColor = before;
        }

        private void Diamond(Vector2 center, float radius, Color color)
        {
            Matrix4x4 matrix = GUI.matrix;
            // Post-multiply a local transform so the 1280x720 canvas scale applies once.
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(center.x, center.y, 0), Quaternion.Euler(0, 0, 45), Vector3.one);
            Fill(new Rect(-radius, -radius, radius * 2, radius * 2), color);
            GUI.matrix = matrix;
        }

        private void Line(Vector2 start, Vector2 end, Color color, float thickness = 1)
        {
            Matrix4x4 matrix = GUI.matrix;
            float angle = Mathf.Atan2(end.y - start.y, end.x - start.x) * Mathf.Rad2Deg;
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(start.x, start.y, 0), Quaternion.Euler(0, 0, angle), Vector3.one);
            Fill(new Rect(0, -thickness * 0.5f, Vector2.Distance(start, end), thickness), color);
            GUI.matrix = matrix;
        }

        private void ProgressBar(Rect rect, float progress, Color color)
        {
            Fill(rect, new Color(0.22f, 0.29f, 0.29f));
            Fill(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(progress), rect.height), color);
        }

        private static Vector2 MapPoint(Vector2 position, Rect chart, float minX, float maxX)
        {
            return new Vector2(chart.x + Mathf.InverseLerp(minX, maxX, position.x) * chart.width,
                chart.y + 106 + (1 - Mathf.InverseLerp(-8, 15, position.y)) * (chart.height - 116));
        }

        private static string FormatTime(float seconds)
        {
            int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }

        private void EnsureStyles()
        {
            if (hero != null) return;
            white = Solid(Color.white);
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            body = new GUIStyle(GUI.skin.label) { font = font, fontSize = 16, wordWrap = true, richText = false, alignment = TextAnchor.UpperLeft, normal = { textColor = Color.white }, padding = new RectOffset(0, 0, 0, 0) };
            hero = new GUIStyle(body) { fontSize = 77, fontStyle = FontStyle.Bold, wordWrap = false };
            heading = new GUIStyle(body) { fontSize = 23, fontStyle = FontStyle.Bold, wordWrap = false };
            headline = new GUIStyle(heading) { fontSize = 26, wordWrap = true };
            subheading = new GUIStyle(body) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
            small = new GUIStyle(body) { fontSize = 12, alignment = TextAnchor.MiddleLeft };
            micro = new GUIStyle(body) { fontSize = 10, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft, wordWrap = false };
            tagStyle = new GUIStyle(micro) { alignment = TextAnchor.MiddleCenter, fontSize = 12 };
            mapLabel = new GUIStyle(heading) { alignment = TextAnchor.MiddleCenter, fontSize = 29 };
            centeredBody = new GUIStyle(body) { alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle(GUI.skin.button)
            {
                font = font, fontSize = 12, fontStyle = FontStyle.Bold, border = new RectOffset(0, 0, 0, 0),
                normal = { background = Solid(Cyan), textColor = Ink },
                hover = { background = Solid(new Color(0.61f, 1, 0.94f)), textColor = Ink },
                active = { background = Solid(Sand), textColor = Ink },
                focused = { background = Solid(Cyan), textColor = Ink }
            };
            secondary = new GUIStyle(button)
            {
                normal = { background = Solid(new Color(0.09f, 0.14f, 0.16f)), textColor = Paper },
                hover = { background = Solid(new Color(0.15f, 0.24f, 0.25f)), textColor = Color.white },
                active = { background = Solid(new Color(0.21f, 0.35f, 0.34f)), textColor = Cyan },
                focused = { background = Solid(new Color(0.09f, 0.14f, 0.16f)), textColor = Paper }
            };
        }

        private Texture2D Solid(Color color)
        {
            Texture2D texture = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave };
            texture.SetPixel(0, 0, color);
            texture.Apply();
            textures.Add(texture);
            return texture;
        }

        private void OnDestroy()
        {
            IsTitleOverlayOpen = false;
            foreach (Texture2D texture in textures) if (texture != null) Destroy(texture);
        }
    }
}
