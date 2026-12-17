#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using Synaptrace.World;
using Synaptrace.Player;
using Synaptrace.Combat;
using UnityEngine;

namespace Synaptrace.Core
{
    /// <summary>Explicit command-line review only; ordinary launches never create this component.</summary>
    public sealed class RuntimeReviewCapture : MonoBehaviour
    {
        private string output;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Initialize()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args,"-synaptrace-review");
            if (at < 0 || at + 1 >= args.Length || FindFirstObjectByType<RuntimeReviewCapture>() != null) return;
            var go = new GameObject("Explicit review capture");
            DontDestroyOnLoad(go);
            go.AddComponent<RuntimeReviewCapture>().output = Path.GetFullPath(args[at + 1]);
        }

        private IEnumerator Start()
        {
            Directory.CreateDirectory(output);
            yield return new WaitForSecondsRealtime(3);
            if (!Application.isBatchMode) yield return Capture("01-title.png");
            GameFlowController.Instance.StartCampaign();
            yield return new WaitForSecondsRealtime(3);
            yield return Capture("02-transit-arrival.png");
            foreach (var activation in FindObjectsByType<OpenWorldEncounterActivator>(FindObjectsSortMode.None)) activation.enabled = false;
            foreach (var guard in FindObjectsByType<Synaptrace.Enemies.RushEnemyController>(FindObjectsSortMode.None))
            {
                guard.enabled = false;
                var body = guard.GetComponent<Rigidbody2D>();
                if (body != null) body.simulated = false;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-synaptrace-upgrade-review") >= 0 || Array.IndexOf(Environment.GetCommandLineArgs(), "-synaptrace-character-review") >= 0)
            {
                yield return CaptureUpgrade();
                File.WriteAllText(Path.Combine(output,"capture-complete.txt"),"Rendered three operators, continuous stride frames, firing/reload, class selection and all four Settings developer tabs from the Windows review player. Automated sandbox session, isolated from real gameplay data.");
                Application.Quit(0);
                yield break;
            }
            foreach (var region in OpenWorldBootstrapper.Regions)
            {
                var world = OpenWorldProgression.Instance;
                world.ActivateCheckpoint(region.Id);
                world.Player.RespawnAt(region.Relay - new Vector2(2f,.14f));
                world.Player.SetControlsEnabled(false);
                world.Player.GetComponent<Rigidbody2D>().simulated = false;
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Capture("region-" + region.Id + ".png");
            }
            yield return CaptureLandmark("landmark-transit-train.png",new Vector2(38,.75f));
            yield return CaptureLandmark("landmark-sunken-archive.png",new Vector2(204,-5.25f));
            yield return CaptureLandmark("landmark-neural-servers.png",new Vector2(284,.75f));
            var progression = OpenWorldProgression.Instance;
            for (int i = 0; i < 4; i++) progression.Interact(WorldInteractionKind.Relay, OpenWorldBootstrapper.Regions[i].Id);
            progression.Player.RespawnAt(new Vector2(380,8.75f));
            progression.Player.SetControlsEnabled(false);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capture("08-warden.png");
            if (Application.isBatchMode)
            {
                File.WriteAllText(Path.Combine(output, "capture-complete.txt"), "Captured the world camera without screen-space menus or HUD.");
                Application.Quit(0);
                yield break;
            }
            FindFirstObjectByType<Synaptrace.UI.PrototypeHUD>().ShowMapForReview();
            yield return Capture("09-world-map.png");
            FindFirstObjectByType<Synaptrace.UI.PrototypeHUD>().ShowJournalForReview();
            yield return Capture("10-journal.png");
            File.WriteAllText(Path.Combine(output,"capture-complete.txt"),"Rendered title, arrival, five regions, and unlocked Warden encounter from the Windows player.");
            Application.Quit(0);
        }

        private IEnumerator CaptureUpgrade()
        {
            var player=OpenWorldProgression.Instance.Player;
            var body=player.GetComponent<Rigidbody2D>();
            var weapon=player.GetComponent<PlayerWeaponController>();
            var role=player.GetComponent<OperatorLoadout>();
            var dev=player.GetComponent<DeveloperSession>();
            var hud=FindFirstObjectByType<Synaptrace.UI.PrototypeHUD>();
            dev.SetOverride("enemies",true);
            player.SetControlsEnabled(false);player.enabled=false;body.simulated=false;
            player.FaceAimDirection(1);
            typeof(PlayerWeaponController).GetField("lastAimDirection",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(weapon,Vector2.right);
            var ground=typeof(PlayerController).GetProperty("IsGrounded");
            Camera.main.orthographicSize=3.5f;
            var cameraFollow=Camera.main.GetComponent<Synaptrace.Systems.CameraFollow2D>();
            if(cameraFollow!=null) cameraFollow.enabled=false;
            Camera.main.transform.position=player.transform.position+new Vector3(1,1,-10);
            foreach(OperatorRole id in Enum.GetValues(typeof(OperatorRole)))
            {
                role.Apply(id);weapon.RefillAtCheckpoint();body.linearVelocity=Vector2.zero;
                ground?.SetValue(player,true);
                yield return new WaitForSeconds(.4f);
                yield return Capture("operator-"+id+"-idle.png");
                body.linearVelocity=Vector2.right*role.Spec.Speed;
                yield return new WaitForSeconds(.25f);
                yield return Capture("operator-"+id+"-stride-a.png");
                yield return new WaitForSeconds(.10f);
                yield return Capture("operator-"+id+"-stride-b.png");
                body.linearVelocity=Vector2.zero;
                weapon.TryFire(Vector2.right);
                yield return Capture("operator-"+id+"-fire.png");
                weapon.BeginReload();
                yield return new WaitForSeconds(.45f);
                yield return Capture("operator-"+id+"-reload.png");
                weapon.CompleteReloadImmediatelyForTests();
            }
            player.GetComponent<PlayerVitality>().TakeDamage(40,"review test");role.UseAbility();
            hud.ShowClassesForReview();yield return Capture("03-classes.png");
            for(int tab=0;tab<4;tab++) {hud.ShowDeveloperForReview(tab);yield return Capture("developer-"+tab+".png");}
            dev.TestLabel="automated-upgrade-review";dev.Export();
        }

        private IEnumerator CaptureLandmark(string filename, Vector2 position)
        {
            var player = OpenWorldProgression.Instance.Player;
            player.RespawnAt(position);
            player.SetControlsEnabled(false);
            yield return new WaitForSecondsRealtime(1.2f);
            yield return Capture(filename);
        }

        private IEnumerator Capture(string filename)
        {
            yield return new WaitForEndOfFrame();
            // A hidden Windows player can have an empty back buffer even when the scene is live.
            var texture = Application.isBatchMode ? CaptureWorld() : ScreenCapture.CaptureScreenshotAsTexture();
            if (texture == null)
            {
                Debug.LogError("Could not capture " + filename);
                Application.Quit(1);
                yield break;
            }
            try
            {
                var pixels = texture.GetPixels32();
                if (Array.TrueForAll(pixels, p => p.Equals(pixels[0])))
                {
                    Debug.LogError("Blank review frame: " + filename);
                    Application.Quit(1);
                    yield break;
                }
                File.WriteAllBytes(Path.Combine(output,filename),texture.EncodeToPNG());
            }
            finally { Destroy(texture); }
        }

        private static Texture2D CaptureWorld()
        {
            Camera camera = Camera.main;
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            var target = RenderTexture.GetTemporary(Screen.width, Screen.height, 24);
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                image.Apply();
                return image;
            }
            finally
            {
                camera.targetTexture = previous;
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(target);
            }
        }
    }
}
#endif
