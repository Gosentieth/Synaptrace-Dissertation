using Synaptrace.Combat;
using Synaptrace.Core;
using Synaptrace.Telemetry;
using UnityEngine;

namespace Synaptrace.UI
{
    public sealed class PrototypeHUD : MonoBehaviour
    {
        [SerializeField] private bool showTelemetryPanel = true;

        private const float Margin = 16f;
        private GUIStyle panelStyle;
        private GUIStyle overlayStyle;
        private GUIStyle titleStyle;
        private GUIStyle heroStyle;
        private GUIStyle eyebrowStyle;
        private GUIStyle labelStyle;
        private GUIStyle smallLabelStyle;
        private GUIStyle centeredLabelStyle;
        private GUIStyle successStyle;
        private GUIStyle dangerStyle;
        private GUIStyle buttonStyle;
        private GUIStyle secondaryButtonStyle;
        private Texture2D panelTexture;
        private Texture2D overlayTexture;
        private Texture2D buttonTexture;
        private Texture2D secondaryButtonTexture;
        private string statusMessage = "Reach the finish zone.";

        public void SetStatus(string message)
        {
            statusMessage = message;
        }

        private void OnGUI()
        {
            EnsureStyles();

            GameFlowController flow = GameFlowController.EnsureExists();

            if (flow.State != GameFlowController.FlowState.Title
                && flow.State != GameFlowController.FlowState.CampaignComplete)
            {
                DrawLiveHud(flow);
            }

            switch (flow.State)
            {
                case GameFlowController.FlowState.Title:
                    DrawTitleScreen(flow);
                    break;
                case GameFlowController.FlowState.Paused:
                    DrawPauseScreen(flow);
                    break;
                case GameFlowController.FlowState.PlayerDown:
                    DrawPlayerDownScreen(flow);
                    break;
                case GameFlowController.FlowState.LevelComplete:
                    DrawLevelCompleteScreen(flow);
                    break;
                case GameFlowController.FlowState.CampaignComplete:
                    DrawCampaignCompleteScreen(flow);
                    break;
            }
        }

        private void DrawLiveHud(GameFlowController flow)
        {
            LevelTelemetrySnapshot snapshot = GameManager.Instance != null
                ? GameManager.Instance.GetTelemetrySnapshot()
                : new LevelTelemetrySnapshot();

            float panelWidth = Mathf.Min(470f, Screen.width - Margin * 2f);
            GUILayout.BeginArea(new Rect(Margin, Margin, panelWidth, showTelemetryPanel ? 148f : 92f), panelStyle);
            GUILayout.Label("SYNAPTRACE  //  LIVE SIGNAL", eyebrowStyle);
            GUILayout.Label("LEVEL " + flow.CurrentLevelNumber + " / " + flow.TotalLevelCount + "   " + flow.CurrentLevelName, titleStyle);
            GUILayout.Label(flow.CurrentObjective, labelStyle);

            if (showTelemetryPanel)
            {
                GUILayout.Space(4f);
                GUILayout.Label(
                    "TIME " + FormatTime(snapshot.elapsedTime)
                    + "    DEATHS " + snapshot.deathCount
                    + "    RETRIES " + snapshot.retryCount
                    + "    DODGES " + snapshot.dodgeCount,
                    smallLabelStyle);
                GUILayout.Label(statusMessage, smallLabelStyle);
            }

            GUILayout.EndArea();

            DrawWeaponHud();

            if (flow.State == GameFlowController.FlowState.Playing)
            {
                float pauseWidth = 112f;

                if (GUI.Button(
                    new Rect(Screen.width - pauseWidth - Margin, Margin, pauseWidth, 38f),
                    "PAUSE  [ESC]",
                    secondaryButtonStyle))
                {
                    flow.PauseGame();
                }
            }

            GUI.Label(
                new Rect(Margin, Screen.height - 34f, Screen.width - Margin * 2f, 22f),
                "MOVE  A/D    JUMP  SPACE    PHASE  SHIFT    TAP LMB  SCATTER    HOLD LMB  CHARGED BOLT    RELOAD  R    RESTART  F5",
                smallLabelStyle);
        }

        private void DrawWeaponHud()
        {
            PlayerWeaponController weapons = FindFirstObjectByType<PlayerWeaponController>();

            if (weapons == null)
            {
                return;
            }

            const float width = 286f;
            const float height = 116f;
            Rect area = new Rect(Screen.width - width - Margin, Screen.height - height - 46f, width, height);
            GUILayout.BeginArea(area, panelStyle);
            GUILayout.Label("CORE WEAPON  //  DUAL DISCHARGE", eyebrowStyle);

            if (!weapons.IsArmed)
            {
                GUILayout.Label("UNARMED", titleStyle);
                GUILayout.Label("LOCATE THE CORE WEAPON PICKUP", smallLabelStyle);
            }
            else
            {
                GUILayout.Label(
                    weapons.ActiveWeaponName + "    " + weapons.MagazineAmmo.ToString("00") + " / " + weapons.ReserveAmmo.ToString("000"),
                    titleStyle);

                if (weapons.IsCharging)
                {
                    int filled = Mathf.RoundToInt(weapons.Charge01 * 10f);
                    string bar = new string('=', filled) + new string('-', 10 - filled);
                    GUILayout.Label("BOLT CHARGE  [" + bar + "]  " + Mathf.RoundToInt(weapons.Charge01 * 100f) + "%", smallLabelStyle);
                }
                else
                {
                    string state = weapons.IsReloading ? "RELOADING CORE" : "TAP: SCATTER  //  HOLD: BOLT";
                    GUILayout.Label(state, smallLabelStyle);
                }
            }

            GUILayout.EndArea();
        }

        private void DrawTitleScreen(GameFlowController flow)
        {
            Rect rect = CenteredRect(620f, 430f);
            GUILayout.BeginArea(rect, overlayStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label("NEURAL PLATFORMING PROTOCOL", eyebrowStyle);
            GUILayout.Label("SYNAPTRACE", heroStyle);
            GUILayout.Label("Trace the signal through two unstable regions.", centeredLabelStyle);
            GUILayout.Space(18f);
            GUILayout.Label("01  SIMULATION APPROACH", labelStyle);
            GUILayout.Label("02  RUINED TRANSIT HUB / WRECKAGE BASIN", labelStyle);
            GUILayout.Space(22f);

            if (GUILayout.Button("BEGIN TRACE   [ENTER]", buttonStyle, GUILayout.Height(48f)))
            {
                flow.StartCampaign();
            }

            GUILayout.Space(8f);

            if (GUILayout.Button("QUIT", secondaryButtonStyle, GUILayout.Height(38f)))
            {
                flow.QuitGame();
            }

            GUILayout.Space(16f);
            GUILayout.Label("A/D MOVE   SPACE JUMP   SHIFT PHASE   TAP LMB SCATTER   HOLD LMB BOLT   R RELOAD", smallLabelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
        }

        private void DrawPauseScreen(GameFlowController flow)
        {
            Rect rect = CenteredRect(470f, 360f);
            GUILayout.BeginArea(rect, overlayStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label("SIGNAL HELD", eyebrowStyle);
            GUILayout.Label("PAUSED", heroStyle);
            GUILayout.Label(flow.CurrentLevelName, centeredLabelStyle);
            GUILayout.Space(18f);

            if (GUILayout.Button("RESUME", buttonStyle, GUILayout.Height(44f)))
            {
                flow.ResumeGame();
            }

            GUILayout.Space(8f);

            if (GUILayout.Button("RESTART LEVEL", secondaryButtonStyle, GUILayout.Height(38f)))
            {
                flow.RestartCurrentLevel();
            }

            GUILayout.Space(8f);

            if (GUILayout.Button("RETURN TO TITLE", secondaryButtonStyle, GUILayout.Height(38f)))
            {
                flow.ReturnToTitle();
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
        }

        private void DrawPlayerDownScreen(GameFlowController flow)
        {
            Rect rect = CenteredRect(500f, 190f);
            GUILayout.BeginArea(rect, overlayStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label("SIGNAL INTERRUPTED", dangerStyle);
            GUILayout.Label(flow.FailureSource.ToUpperInvariant(), centeredLabelStyle);
            GUILayout.Space(10f);
            GUILayout.Label("Reconstructing from the last stable trace...", smallLabelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
        }

        private void DrawLevelCompleteScreen(GameFlowController flow)
        {
            Rect rect = CenteredRect(520f, 230f);
            GUILayout.BeginArea(rect, overlayStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label("REGION STABILIZED", successStyle);
            GUILayout.Label("LEVEL " + flow.CurrentLevelNumber + " COMPLETE", heroStyle);
            GUILayout.Label("Trace time  " + FormatTime(flow.LastLevelCompletionTime), centeredLabelStyle);
            GUILayout.Space(12f);
            GUILayout.Label("Routing signal to the Ruined Transit Hub...", smallLabelStyle);
            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
        }

        private void DrawCampaignCompleteScreen(GameFlowController flow)
        {
            Rect rect = CenteredRect(600f, 430f);
            GUILayout.BeginArea(rect, overlayStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label("ALL REGIONS STABLE", successStyle);
            GUILayout.Label("TRACE COMPLETE", heroStyle);
            GUILayout.Label("Both playable regions completed in one continuous run.", centeredLabelStyle);
            GUILayout.Space(18f);
            GUILayout.Label("REGIONS CLEARED   " + flow.CompletedLevelCount + " / " + flow.TotalLevelCount, labelStyle);
            GUILayout.Label("CAMPAIGN TIME     " + FormatTime(flow.CampaignElapsedTime), labelStyle);
            GUILayout.Label("FINAL LEVEL       " + FormatTime(flow.LastLevelCompletionTime), labelStyle);
            GUILayout.Space(24f);

            if (GUILayout.Button("RUN TRACE AGAIN", buttonStyle, GUILayout.Height(48f)))
            {
                flow.StartCampaign();
            }

            GUILayout.Space(8f);

            if (GUILayout.Button("RETURN TO TITLE", secondaryButtonStyle, GUILayout.Height(38f)))
            {
                flow.ReturnToTitle();
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (titleStyle != null)
            {
                return;
            }

            panelTexture = CreateTexture(new Color(0.012f, 0.024f, 0.04f, 0.9f));
            overlayTexture = CreateTexture(new Color(0.008f, 0.016f, 0.03f, 0.96f));
            buttonTexture = CreateTexture(new Color(0.04f, 0.55f, 0.62f, 0.98f));
            secondaryButtonTexture = CreateTexture(new Color(0.07f, 0.12f, 0.18f, 0.98f));

            panelStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(16, 16, 13, 13),
                normal = { background = panelTexture }
            };

            overlayStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(34, 34, 26, 26),
                normal = { background = overlayTexture }
            };

            eyebrowStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.25f, 0.95f, 0.92f, 1f) }
            };

            titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                normal = { textColor = new Color(0.78f, 1f, 0.98f, 1f) }
            };

            heroStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 34,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = Color.white }
            };

            labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.9f, 0.97f, 1f, 1f) }
            };

            smallLabelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                alignment = TextAnchor.MiddleCenter,
                normal = { textColor = new Color(0.62f, 0.75f, 0.84f, 1f) }
            };

            centeredLabelStyle = new GUIStyle(labelStyle)
            {
                wordWrap = true
            };

            successStyle = new GUIStyle(eyebrowStyle)
            {
                fontSize = 13,
                normal = { textColor = new Color(0.38f, 1f, 0.7f, 1f) }
            };

            dangerStyle = new GUIStyle(eyebrowStyle)
            {
                fontSize = 16,
                normal = { textColor = new Color(1f, 0.28f, 0.38f, 1f) }
            };

            buttonStyle = new GUIStyle(GUI.skin.button)
            {
                fontSize = 13,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                normal = { background = buttonTexture, textColor = Color.white },
                hover = { background = buttonTexture, textColor = new Color(0.85f, 1f, 0.98f, 1f) },
                active = { background = buttonTexture, textColor = new Color(1f, 0.93f, 0.48f, 1f) }
            };

            secondaryButtonStyle = new GUIStyle(buttonStyle)
            {
                normal = { background = secondaryButtonTexture, textColor = new Color(0.82f, 0.91f, 0.96f, 1f) },
                hover = { background = secondaryButtonTexture, textColor = Color.white },
                active = { background = secondaryButtonTexture, textColor = new Color(0.35f, 1f, 0.92f, 1f) }
            };
        }

        private static Rect CenteredRect(float preferredWidth, float preferredHeight)
        {
            float width = Mathf.Min(preferredWidth, Screen.width - Margin * 2f);
            float height = Mathf.Min(preferredHeight, Screen.height - Margin * 2f);
            return new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        }

        private static string FormatTime(float seconds)
        {
            int wholeSeconds = Mathf.Max(0, Mathf.FloorToInt(seconds));
            int minutes = wholeSeconds / 60;
            int remainder = wholeSeconds % 60;
            return minutes.ToString("00") + ":" + remainder.ToString("00");
        }

        private static Texture2D CreateTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false)
            {
                hideFlags = HideFlags.HideAndDontSave
            };

            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }
    }
}
