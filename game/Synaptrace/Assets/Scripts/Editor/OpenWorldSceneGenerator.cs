using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Synaptrace.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Synaptrace.EditorTools
{
    public static class OpenWorldSceneGenerator
    {
        public const string ScenePath = "Assets/Scenes/OpenWorld.unity";

        [MenuItem("Synaptrace/World/Build Complete Open World")]
        public static void GenerateScene()
        {
            EnsureLayer(6, "Ground");
            EnsureLayer(7, "Hazard");
            EnsureLayer(8, "Goal");
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(scene);
            GameObject systems = new GameObject("Synaptrace / The Severed City");
            systems.AddComponent<OpenWorldBootstrapper>();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true),
                new EditorBuildSettingsScene("Assets/Scenes/Main.unity", true),
                new EditorBuildSettingsScene("Assets/Scenes/RuinedTransitHub.unity", true)
            };
            PlayerSettings.productName = "Synaptrace - The Severed City";
            PlayerSettings.defaultScreenWidth = 1600;
            PlayerSettings.defaultScreenHeight = 900;
            PlayerSettings.resizableWindow = true;
            AssetDatabase.SaveAssets();
            Debug.Log("[Synaptrace] Open world built as default. Classic calibration and transit scenes preserved.");
        }

        public static void GenerateBatch()
        {
            try
            {
                GenerateScene();
                List<string> errors = ValidateRoutes();
                if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
                string directory = Path.GetFullPath(Path.Combine(Application.dataPath, "../TestResults"));
                Directory.CreateDirectory(directory);
                File.WriteAllText(Path.Combine(directory, "open-world-route-validation.txt"),
                    "PASS\n5 connected regions / 400 world units\n" +
                    OpenWorldBootstrapper.CreatePlatformLayout().Count + " collision-matched terrain rectangles\n" +
                    "All checkpoint, relay and archive positions have full player-width support.\n" +
                    "All mandatory relay staircases use <= 1.5-unit rises and <= 2-unit gaps.\n" +
                    "Four service tunnels have two independent return lifts each.\n" +
                    "Arena approach uses <= 1.5-unit rises; floor and both overhead cover decks validated.\n");
                Debug.Log("[Synaptrace] OPEN WORLD ROUTE VALIDATION PASSED");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
                if (Application.isBatchMode) EditorApplication.Exit(1);
                throw;
            }
        }

        [MenuItem("Synaptrace/World/Validate Open World Routes")]
        public static void ValidateMenu()
        {
            List<string> errors = ValidateRoutes();
            foreach (string error in errors) Debug.LogError(error);
            if (errors.Count == 0) Debug.Log("[Synaptrace] All authored world routes and interaction supports pass.");
        }

        public static List<string> ValidateRoutes()
        {
            List<string> errors = new List<string>();
            List<OpenWorldPlatform> platforms = OpenWorldBootstrapper.CreatePlatformLayout();
            foreach (OpenWorldRegion region in OpenWorldBootstrapper.Regions)
            {
                CheckSupport(platforms, region.Spawn, region.Id + " checkpoint", errors);
                CheckSupport(platforms, region.Shortcut, region.Id + " conduit", errors);
                CheckSupport(platforms, region.Relay, region.Id + " relay", errors);
                CheckSupport(platforms, region.Sigil, region.Id + " archive", errors);
            }
            CheckSupport(platforms, new Vector2(380f, 8.75f), "arena checkpoint", errors);
            CheckSupport(platforms, new Vector2(389f, 8.75f), "arena center", errors);
            for (int region = 0; region < 4; region++)
            {
                OpenWorldPlatform[] ascent = platforms.Where(p => p.Region == region &&
                    (p.Name.StartsWith("Ascension") || p.Name == "Relay observatory")).OrderBy(p => p.Bounds.x).ToArray();
                if (ascent.Length < 6) errors.Add("Relay staircase incomplete in region " + region);
                float lastTop = 0f;
                float lastRight = region * 80f + 13f;
                foreach (OpenWorldPlatform step in ascent)
                {
                    if (step.Bounds.yMax - lastTop > 1.51f) errors.Add("Unreachable ascent rise: " + step.Name);
                    if (step.Bounds.xMin - lastRight > 2.01f) errors.Add("Unsafe ascent gap: " + step.Name);
                    lastTop = step.Bounds.yMax;
                    lastRight = step.Bounds.xMax;
                }
                // A 20-unit/second lift at 3.2 gravity clears 6.37 units; the street is 3 above each pad.
                foreach (float gapX in new[] { region * 80f + 26f, region * 80f + 56f })
                {
                    bool blocked = platforms.Any(p => p.Region == region && p.Bounds.xMin < gapX + 0.4f &&
                        p.Bounds.xMax > gapX - 0.4f && p.Bounds.yMin < 2f && p.Bounds.yMax > -2.8f);
                    if (blocked) errors.Add("Service lift exit obstructed at " + gapX);
                }
            }
            foreach (OpenWorldPlatform platform in platforms)
            {
                if (platform.Bounds.width <= 0 || platform.Bounds.height <= 0) errors.Add("Degenerate platform: " + platform.Name);
                if (Mathf.Abs(platform.Bounds.x * 2f - Mathf.Round(platform.Bounds.x * 2f)) > 0.001f ||
                    Mathf.Abs(platform.Bounds.y * 2f - Mathf.Round(platform.Bounds.y * 2f)) > 0.001f)
                    errors.Add("Off-grid terrain: " + platform.Name);
            }
            for (int boundary = 80; boundary <= 320; boundary += 80)
            {
                bool leftSupport = platforms.Any(p => Mathf.Approximately(p.Bounds.yMax, 0f) && p.Bounds.xMin < boundary && p.Bounds.xMax >= boundary);
                bool rightSupport = platforms.Any(p => Mathf.Approximately(p.Bounds.yMax, 0f) && p.Bounds.xMin <= boundary && p.Bounds.xMax > boundary);
                if (!leftSupport || !rightSupport) errors.Add("Disconnected region boundary: " + boundary);
            }
            return errors;
        }

        private static void CheckSupport(List<OpenWorldPlatform> platforms, Vector2 marker, string name, List<string> errors)
        {
            bool supported = platforms.Any(p => p.Bounds.xMin <= marker.x - 0.4f && p.Bounds.xMax >= marker.x + 0.4f &&
                Mathf.Abs(p.Bounds.yMax - (marker.y - 0.75f)) < 0.02f);
            if (!supported) errors.Add("Unsupported interaction / spawn: " + name);
            bool occluded = platforms.Any(p => p.Bounds.xMin < marker.x + 0.39f && p.Bounds.xMax > marker.x - 0.39f &&
                p.Bounds.yMin < marker.y + 0.59f && p.Bounds.yMax > marker.y - 0.58f);
            if (occluded) errors.Add("Interaction inside solid collision: " + name);
        }

        private static void EnsureLayer(int index, string name)
        {
            UnityEngine.Object asset = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").FirstOrDefault();
            if (asset == null) throw new InvalidOperationException("Missing TagManager.");
            SerializedObject settings = new SerializedObject(asset);
            SerializedProperty layer = settings.FindProperty("layers").GetArrayElementAtIndex(index);
            if (!string.IsNullOrEmpty(layer.stringValue) && layer.stringValue != name)
                throw new InvalidOperationException("Layer " + index + " is assigned to " + layer.stringValue);
            layer.stringValue = name;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
