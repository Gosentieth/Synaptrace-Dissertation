using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Synaptrace.EditorTools.Tests
{
    public sealed class RuinedTransitHubValidationTests
    {
        [Test]
        public void GeneratedHubPassesValidation()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildSceneContents();

            object report = ValidateOpenScene();

            IList errors = GetErrors(report);
            Assert.That(errors, Is.Empty, string.Join("\n", errors.Cast<object>()));
        }

        [Test]
        public void MandatoryJumpUsesExactGapAndRise()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildSceneContents();

            BoxCollider2D takeoff = GameObject.Find("THub_Geo_SmallJumpTakeoff").GetComponent<BoxCollider2D>();
            BoxCollider2D landing = GameObject.Find("THub_Geo_SmallJumpLanding").GetComponent<BoxCollider2D>();

            float gap = landing.bounds.min.x - takeoff.bounds.max.x;
            float rise = landing.bounds.max.y - takeoff.bounds.max.y;

            Assert.That(gap, Is.EqualTo(1.2f).Within(0.01f));
            Assert.That(rise, Is.EqualTo(0.325f).Within(0.01f));
        }

        [Test]
        public void GeneratedWorldSliceOpensIntoMeasuredWreckageBasinEncounter()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildSceneContents();

            BoxCollider2D entry = GameObject.Find("WBasin_Geo_EntryDeck").GetComponent<BoxCollider2D>();
            BoxCollider2D landing = GameObject.Find("WBasin_Geo_RaisedLanding").GetComponent<BoxCollider2D>();
            BoxCollider2D encounter = GameObject.Find("WBasin_Geo_EncounterDeck").GetComponent<BoxCollider2D>();
            BoxCollider2D recovery = GameObject.Find("WBasin_Geo_RecoveryDeck").GetComponent<BoxCollider2D>();

            Assert.That(entry.bounds.min.x, Is.EqualTo(28f).Within(0.01f));
            Assert.That(landing.bounds.min.x - entry.bounds.max.x, Is.EqualTo(1.6f).Within(0.01f));
            Assert.That(recovery.bounds.min.x - encounter.bounds.max.x, Is.EqualTo(2f).Within(0.01f));
            Assert.That(GameObject.Find("WBasin_Enemy_CorruptedSentinel_01"), Is.Not.Null);
            GameObject goal = GameObject.Find("WBasin_Goal_ExitGate");
            Type goalType = GetLoadedType("Synaptrace.Systems.GoalZone");
            Assert.That(goal, Is.Not.Null);
            Assert.That(goalType, Is.Not.Null);
            Assert.That(goal.GetComponent(goalType), Is.Not.Null);

            Type encounterType = GetLoadedType("Synaptrace.World.WorldEncounterZone");
            Assert.That(encounterType, Is.Not.Null);
            Assert.That(UnityEngine.Object.FindObjectsByType(encounterType, FindObjectsSortMode.None), Has.Length.EqualTo(2));
        }

        [Test]
        public void DoorwayValidationFailsWhenSolidBlockerIsInserted()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildSceneContents();

            GameObject blocker = new GameObject("THub_Geo_TemporaryDoorwayBlocker");
            blocker.layer = LayerMask.NameToLayer("Ground");
            blocker.transform.position = new Vector3(8.5f, 0.7f, 0f);
            BoxCollider2D collider = blocker.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.3f, 1.2f);

            object report = ValidateOpenScene();
            IList errors = GetErrors(report);

            Assert.That(errors.Cast<object>().Select(error => error.ToString()), Has.Some.Contains("Main doorway"));
        }

        [Test]
        public void GeneratedHubUsesReadableCameraAndPixelCombatPresentation()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildSceneContents();

            Camera camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
            GameObject visualRoot = GameObject.Find("Visual Root - Protagonist");
            GameObject spriteObject = GameObject.Find("Protagonist Sprite");
            GameObject weaponMount = GameObject.Find("Weapon Grip Mount");

            Assert.That(camera, Is.Not.Null);
            Assert.That(camera.orthographicSize, Is.EqualTo(3f).Within(0.01f));
            Assert.That(visualRoot, Is.Not.Null);
            Assert.That(spriteObject, Is.Not.Null);
            Assert.That(weaponMount, Is.Not.Null);
            Assert.That(GameObject.Find("Visual Root - Tech Knight"), Is.Null);
            Assert.That(GameObject.Find("Knight Armour Body"), Is.Null);

            SpriteRenderer renderer = spriteObject.GetComponent<SpriteRenderer>();
            Assert.That(renderer, Is.Not.Null);
            Assert.That(renderer.sprite, Is.Not.Null);
            Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(400f).Within(0.01f));
            Assert.That(renderer.sprite.rect.size, Is.EqualTo(new Vector2(384f, 512f)));
            Assert.That(renderer.sharedMaterial.shader.name, Is.EqualTo("Sprites/Default"));
            Assert.That(visualRoot.transform.lossyScale.x, Is.GreaterThan(0f));
            Animator animator = visualRoot.GetComponent<Animator>();
            Assert.That(animator, Is.Null, "Pixel frames are selected directly by PlayerVisualAnimator.");
            Assert.That(visualRoot.transform.localPosition, Is.EqualTo(Vector3.zero));
            Assert.That(spriteObject.transform.localPosition, Is.EqualTo(new Vector3(0f, -0.095f, 0f)));
            Component visualAnimator = visualRoot.GetComponent(GetLoadedType("Synaptrace.Player.PlayerVisualAnimator"));
            Assert.That(visualAnimator, Is.Not.Null);
            Assert.That(visualAnimator.GetType().GetProperty("PixelRunFrameCount").GetValue(visualAnimator), Is.EqualTo(8));
            Assert.That(visualAnimator.GetType().GetProperty("PixelActionFrameCount").GetValue(visualAnimator), Is.EqualTo(8));
            Assert.That(UnityEngine.Object.FindObjectsByType(GetLoadedType("Synaptrace.Presentation.PlayerPhaseTrailFx"), FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType(GetLoadedType("Synaptrace.Combat.WeaponPickup"), FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType(GetLoadedType("Synaptrace.Combat.PlayerWeaponController"), FindObjectsSortMode.None), Has.Length.EqualTo(1));
            Assert.That(UnityEngine.Object.FindObjectsByType(GetLoadedType("Synaptrace.Combat.EnemyHealth"), FindObjectsSortMode.None), Has.Length.EqualTo(3));
            Assert.That(UnityEngine.Object.FindObjectsByType(GetLoadedType("Synaptrace.Combat.EnemyHealthBar"), FindObjectsSortMode.None), Has.Length.EqualTo(3));

            UnityEngine.Object[] enemyControllers = UnityEngine.Object.FindObjectsByType(
                GetLoadedType("Synaptrace.Enemies.RushEnemyController"),
                FindObjectsSortMode.None);

            foreach (Component enemyController in enemyControllers.Cast<Component>())
            {
                string archetype = enemyController.GetType().GetProperty("Archetype").GetValue(enemyController).ToString();
                Transform enemyVisual = enemyController.transform.Cast<Transform>()
                    .First(child => child.name.EndsWith("Animated Pixel Visual", StringComparison.Ordinal));
                SpriteRenderer enemyRenderer = enemyVisual.GetComponent<SpriteRenderer>();
                BoxCollider2D enemyCollider = enemyController.GetComponent<BoxCollider2D>();

                Assert.That(enemyRenderer.sprite, Is.Not.Null, archetype);
                Assert.That(enemyRenderer.sprite.rect.size, Is.EqualTo(new Vector2(384f, 512f)), archetype);
                Assert.That(enemyRenderer.sprite.pixelsPerUnit, Is.EqualTo(400f).Within(0.01f), archetype);
                Assert.That(enemyRenderer.sprite.pivot.y, Is.LessThan(180f), archetype + " must use a foot-aligned pivot.");
                Assert.That(enemyVisual.localPosition.y, Is.EqualTo(-enemyCollider.size.y * 0.5f - 0.08f).Within(0.01f), archetype);
            }

            GameObject brute = GameObject.Find("WBasin_Enemy_WreckageBrute_01");
            Assert.That(brute.GetComponent<BoxCollider2D>().size, Is.EqualTo(new Vector2(1.5f, 1.7f)));
            Assert.That(brute.transform.Find("Brute Animated Pixel Visual").localScale.x, Is.EqualTo(1.58f).Within(0.01f));

            GameObject tilemapRoot = GameObject.Find("Synaptrace World Tilemaps");
            Assert.That(tilemapRoot, Is.Not.Null);
            Assert.That(tilemapRoot.GetComponent<Grid>(), Is.Not.Null);
            Assert.That(tilemapRoot.GetComponent<Grid>().cellSize, Is.EqualTo(new Vector3(0.5f, 0.5f, 1f)));

            Tilemap[] worldTilemaps = tilemapRoot.GetComponentsInChildren<Tilemap>();
            Assert.That(worldTilemaps, Has.Length.EqualTo(4));
            Assert.That(worldTilemaps.Single(tilemap => tilemap.name == "01 Background Architecture Tilemap").GetUsedTilesCount(), Is.GreaterThan(0));
            Assert.That(worldTilemaps.Single(tilemap => tilemap.name == "02 Structural Surface Tilemap").GetUsedTilesCount(), Is.GreaterThan(0));
            Assert.That(worldTilemaps.Single(tilemap => tilemap.name == "03 Functional Signal Tilemap").GetUsedTilesCount(), Is.GreaterThan(0));
            Assert.That(worldTilemaps.Single(tilemap => tilemap.name == "04 Foreground Distortion Tilemap").GetUsedTilesCount(), Is.GreaterThan(0));

            foreach (BoxCollider2D collider in UnityEngine.Object.FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None)
                         .Where(candidate => candidate.name.StartsWith("THub_Geo_", StringComparison.Ordinal)))
            {
                SpriteRenderer fill = collider.transform.Find("Greybox Fill").GetComponent<SpriteRenderer>();
                Assert.That(fill.bounds.size.x, Is.EqualTo(collider.bounds.size.x).Within(0.01f), collider.name);
                Assert.That(fill.bounds.size.y, Is.EqualTo(collider.bounds.size.y).Within(0.01f), collider.name);
            }
        }

        [Test]
        public void FacingRuleMapsNativeRightArtworkAndRetainsLastMeaningfulDirection()
        {
            MethodInfo resolveFlip = GetLoadedType("Synaptrace.Player.PlayerVisualAnimator")
                .GetMethod("ResolveSpriteFlipX", BindingFlags.Public | BindingFlags.Static);

            Assert.That(resolveFlip, Is.Not.Null);
            Assert.That(InvokeFacingRule(resolveFlip, 1f, true, true), Is.False, "Positive movement must show native-right art unflipped.");
            Assert.That(InvokeFacingRule(resolveFlip, -1f, true, false), Is.True, "Negative movement must flip native-right art.");
            Assert.That(InvokeFacingRule(resolveFlip, 0.05f, true, true), Is.True, "Dead-zone input must retain the previous flip state.");
            Assert.That(InvokeFacingRule(resolveFlip, 0f, true, false), Is.False, "Zero input must retain the previous flip state.");
        }

        [Test]
        public void PixelCameraSnapPreservesDepthAndRoundsOnlyRenderAxes()
        {
            MethodInfo snap = GetLoadedType("Synaptrace.Presentation.PixelSnapCamera")
                .GetMethod("SnapPosition", BindingFlags.Public | BindingFlags.Static);
            Vector3 result = (Vector3)snap.Invoke(null, new object[] { new Vector3(1.031f, -0.081f, -10f), 18 });

            Assert.That(result.x, Is.EqualTo(1.0555556f).Within(0.0001f));
            Assert.That(result.y, Is.EqualTo(-0.0555556f).Within(0.0001f));
            Assert.That(result.z, Is.EqualTo(-10f));
        }

        [Test]
        public void IdleClipUsesCompleteFootAlignedSpritesAndNoTransformCurves()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            BuildSceneContents();

            const string clipPath = "Assets/Animations/Player/ProtagonistIdleBreathing.anim";
            const string artFolder = "Assets/Art/Player/Protagonist/Resources/Synaptrace/Player";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            Assert.That(clip, Is.Not.Null);

            EditorCurveBinding[] objectBindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            Assert.That(objectBindings, Has.Length.EqualTo(1));
            Assert.That(objectBindings[0].path, Is.EqualTo("Protagonist Sprite"));
            Assert.That(objectBindings[0].propertyName, Is.EqualTo("m_Sprite"));
            Assert.That(AnimationUtility.GetCurveBindings(clip), Is.Empty, "Idle clip must not animate transforms, scale, or other float properties.");

            ObjectReferenceKeyframe[] keyframes = AnimationUtility.GetObjectReferenceCurve(clip, objectBindings[0]);
            Assert.That(keyframes, Has.Length.EqualTo(6));

            int[] expectedPixelCounts = { 5826, 6052, 6023, 6041, 5786, 6507 };
            RectInt[] expectedAlphaBounds =
            {
                new RectInt(65, 1, 66, 169),
                new RectInt(59, 1, 74, 170),
                new RectInt(57, 0, 74, 171),
                new RectInt(52, 0, 77, 170),
                new RectInt(50, 0, 79, 171),
                new RectInt(58, 0, 71, 172)
            };

            List<float> horizontalFootAnchors = new List<float>();
            List<float> verticalFootAnchors = new List<float>();

            for (int i = 0; i < keyframes.Length; i++)
            {
                string expectedPath = artFolder + "/synaptrace-protagonist-idle-" + (i + 1).ToString("00") + ".png";
                Sprite sprite = keyframes[i].value as Sprite;
                Assert.That(sprite, Is.Not.Null, "Idle keyframe " + i + " has a null Sprite.");
                Assert.That(keyframes[i].time, Is.EqualTo(i * 0.25f).Within(0.001f));
                Assert.That(AssetDatabase.GetAssetPath(sprite), Is.EqualTo(expectedPath));
                Assert.That(sprite.rect.size, Is.EqualTo(new Vector2(196f, 196f)));

                AlphaMetrics metrics = AnalyzeAlpha(expectedPath);
                Assert.That(metrics.NonTransparentPixelCount, Is.EqualTo(expectedPixelCounts[i]), expectedPath);
                Assert.That(metrics.Bounds, Is.EqualTo(expectedAlphaBounds[i]), expectedPath);
                Assert.That(metrics.Bounds.width, Is.GreaterThanOrEqualTo(60), expectedPath + " is missing full-body width.");
                Assert.That(metrics.Bounds.height, Is.GreaterThanOrEqualTo(165), expectedPath + " is missing head-to-foot height.");
                Assert.That(metrics.SupportPixelCount, Is.GreaterThanOrEqualTo(300), expectedPath + " is missing planted feet.");

                horizontalFootAnchors.Add(metrics.SupportMeanX - sprite.pivot.x);
                verticalFootAnchors.Add(metrics.Bounds.yMin + 0.5f - sprite.pivot.y);
            }

            Assert.That(horizontalFootAnchors.Max() - horizontalFootAnchors.Min(), Is.LessThanOrEqualTo(1f));
            Assert.That(verticalFootAnchors.Max() - verticalFootAnchors.Min(), Is.LessThanOrEqualTo(1f));
        }

        [Test]
        public void AuthoredAnimationUsesIdleOnlyForIdleState()
        {
            Type animatorType = GetLoadedType("Synaptrace.Player.PlayerVisualAnimator");
            Type visualStateType = animatorType.GetNestedType("VisualState", BindingFlags.Public);
            MethodInfo shouldPlayIdle = animatorType.GetMethod("ShouldPlayIdleAnimation", BindingFlags.Public | BindingFlags.Static);

            Assert.That(visualStateType, Is.Not.Null);
            Assert.That(shouldPlayIdle, Is.Not.Null);

            foreach (string stateName in Enum.GetNames(visualStateType))
            {
                object state = Enum.Parse(visualStateType, stateName);
                bool actual = (bool)shouldPlayIdle.Invoke(null, new[] { state });
                Assert.That(actual, Is.EqualTo(stateName == "Idle"), stateName);
            }
        }

        [Test]
        public void PixelIdleHoldsOneGroundedFrameWithoutTimeBasedSnapping()
        {
            MethodInfo resolveIdleFrame = GetLoadedType("Synaptrace.Player.PlayerVisualAnimator")
                .GetMethod("ResolveIdlePixelFrame", BindingFlags.Public | BindingFlags.Static);
            float[] sampleTimes = { 0f, 0.49f, 0.5f, 1f, 8.25f, 60f };

            Assert.That(resolveIdleFrame, Is.Not.Null);

            foreach (float sampleTime in sampleTimes)
            {
                int frame = (int)resolveIdleFrame.Invoke(null, new object[] { sampleTime });
                Assert.That(frame, Is.EqualTo(0), "Idle changed Sprite frame at t=" + sampleTime + ".");
            }
        }

        [Test]
        public void CoreWeaponSeparatesTapFireFromChargedRelease()
        {
            MethodInfo isChargedRelease = GetLoadedType("Synaptrace.Combat.PlayerWeaponController")
                .GetMethod("IsChargedRelease", BindingFlags.Public | BindingFlags.Static);

            Assert.That(isChargedRelease, Is.Not.Null);
            Assert.That((bool)isChargedRelease.Invoke(null, new object[] { 0.1f }), Is.False);
            Assert.That((bool)isChargedRelease.Invoke(null, new object[] { 0.41f }), Is.False);
            Assert.That((bool)isChargedRelease.Invoke(null, new object[] { 0.42f }), Is.True);
            Assert.That((bool)isChargedRelease.Invoke(null, new object[] { 1.2f }), Is.True);
        }

        [Test]
        public void GeneratedStructuralTilesOverlapTheirCellEdges()
        {
            Type builderType = GetEditorToolType("Synaptrace.EditorTools.SynaptraceTileAssetBuilder");
            MethodInfo resolveScale = builderType.GetMethod(
                "ResolveTileOverlapScale",
                BindingFlags.Public | BindingFlags.Static);

            Assert.That(resolveScale, Is.Not.Null);

            for (int tileIndex = 0; tileIndex <= 9; tileIndex++)
            {
                Vector3 scale = (Vector3)resolveScale.Invoke(null, new object[] { tileIndex });
                Assert.That(scale.x, Is.GreaterThan(1f), "Tile " + tileIndex + " still leaves a horizontal cell gap.");
                Assert.That(scale.y, Is.GreaterThan(1f), "Tile " + tileIndex + " still leaves a vertical cell gap.");
            }

            foreach (int tileIndex in new[] { 20, 21 })
            {
                Vector3 scale = (Vector3)resolveScale.Invoke(null, new object[] { tileIndex });
                Assert.That(scale.x, Is.GreaterThanOrEqualTo(1.28f), "Background tile " + tileIndex + " still separates horizontally.");
                Assert.That(scale.y, Is.GreaterThanOrEqualTo(1.34f), "Background tile " + tileIndex + " still separates vertically.");
            }

            Assert.That(
                (Vector3)resolveScale.Invoke(null, new object[] { 18 }),
                Is.EqualTo(Vector3.one),
                "Isolated calibration markers should not be enlarged.");
        }

        [Test]
        public void WalkableTilesUseDarkSlateTintWhileOtherRolesStayNeutral()
        {
            MethodInfo resolveTint = GetEditorToolType("Synaptrace.EditorTools.SynaptraceTileAssetBuilder")
                .GetMethod("ResolveTileTint", BindingFlags.Public | BindingFlags.Static);

            Assert.That(resolveTint, Is.Not.Null);

            for (int tileIndex = 0; tileIndex <= 3; tileIndex++)
            {
                Color tint = (Color)resolveTint.Invoke(null, new object[] { tileIndex });
                Assert.That(tint.grayscale, Is.LessThan(0.45f), "Walkable tile is still too bright: " + tileIndex);
            }

            Assert.That(
                (Color)resolveTint.Invoke(null, new object[] { 4 }),
                Is.EqualTo(Color.white),
                "Wall roles should retain their authored palette.");
        }

        [Test]
        public void JumpPadLaunchIsStrongAndPreservesSomeHorizontalMomentum()
        {
            MethodInfo resolveVelocity = GetLoadedType("Synaptrace.Systems.JumpPad")
                .GetMethod("ResolveLaunchVelocity", BindingFlags.Public | BindingFlags.Static);

            Assert.That(resolveVelocity, Is.Not.Null);

            Vector2 result = (Vector2)resolveVelocity.Invoke(
                null,
                new object[] { new Vector2(8f, -6f), 17.5f, 0.82f });

            Assert.That(result.x, Is.EqualTo(6.56f).Within(0.001f));
            Assert.That(result.y, Is.EqualTo(17.5f).Within(0.001f));
        }

        [Test]
        public void GeneratedJumpPadTilesCarryTheirTriggerAndHaveDeliberatePlacements()
        {
            Type jumpPadType = GetLoadedType("Synaptrace.Systems.JumpPad");
            string[] tilePaths =
            {
                "Assets/Resources/Synaptrace/Tiles/Calibration/24_jump-pad.asset",
                "Assets/Resources/Synaptrace/Tiles/Transit/24_jump-pad.asset"
            };

            Assert.That(jumpPadType, Is.Not.Null);

            foreach (string tilePath in tilePaths)
            {
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);

                Assert.That(tile, Is.Not.Null, tilePath);
                Assert.That(tile.sprite, Is.Not.Null, tilePath);
                Assert.That(tile.gameObject, Is.Not.Null, tilePath);
                Assert.That(tile.gameObject.GetComponent(jumpPadType), Is.Not.Null, tilePath);
                Assert.That(tile.gameObject.GetComponent<BoxCollider2D>().isTrigger, Is.True, tilePath);
            }

            MethodInfo shouldPlace = GetLoadedType("Synaptrace.Presentation.PixelWorldStyler")
                .GetMethod("ShouldPlaceJumpPad", BindingFlags.Public | BindingFlags.Static);

            Assert.That(shouldPlace, Is.Not.Null);
            Assert.That((bool)shouldPlace.Invoke(null, new object[] { "Basic Jump Pad 01" }), Is.True);
            Assert.That((bool)shouldPlace.Invoke(null, new object[] { "THub_Geo_OptionalLiftBase" }), Is.True);
            Assert.That((bool)shouldPlace.Invoke(null, new object[] { "WBasin_Geo_EntryDeck" }), Is.True);
            Assert.That((bool)shouldPlace.Invoke(null, new object[] { "THub_Geo_SpawnCalibrationFloor" }), Is.False);
        }

        [Test]
        public void GeneratedWorldPalettesArePaintableAndContainEveryRole()
        {
            string[] palettePaths =
            {
                "Assets/Tiles/Synaptrace Palettes/Synaptrace - Calibration Complex.prefab",
                "Assets/Tiles/Synaptrace Palettes/Synaptrace - Ruined Transit Hub.prefab"
            };

            foreach (string palettePath in palettePaths)
            {
                GameObject palette = AssetDatabase.LoadAssetAtPath<GameObject>(palettePath);

                Assert.That(palette, Is.Not.Null, "Missing drag-and-drop Tile Palette: " + palettePath);
                Assert.That(
                    AssetDatabase.LoadAllAssetsAtPath(palettePath)
                        .Any(asset => asset != null && asset.GetType().Name == "GridPalette"),
                    Is.True,
                    "Unity will not discover this prefab as a Tile Palette: " + palettePath);

                Grid grid = palette.GetComponent<Grid>();
                Tilemap tilemap = palette.GetComponentInChildren<Tilemap>(true);

                Assert.That(grid, Is.Not.Null, palettePath);
                Assert.That(tilemap, Is.Not.Null, palettePath);
                Assert.That(grid.cellSize, Is.EqualTo(new Vector3(0.5f, 0.5f, 1f)), palettePath);
                Assert.That(tilemap.cellBounds.size, Is.EqualTo(new Vector3Int(6, 5, 1)), palettePath);
                Assert.That(
                    tilemap.GetTilesBlock(tilemap.cellBounds).Count(tile => tile != null),
                    Is.EqualTo(25),
                    palettePath);
            }
        }

        private static void BuildSceneContents()
        {
            GetEditorToolType("Synaptrace.EditorTools.RuinedTransitHubSceneGenerator")
                .GetMethod("BuildSceneContents", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, null);
        }

        private static object ValidateOpenScene()
        {
            return GetEditorToolType("Synaptrace.EditorTools.RuinedTransitHubValidator")
                .GetMethod("ValidateOpenScene", BindingFlags.Public | BindingFlags.Static)
                .Invoke(null, null);
        }

        private static IList GetErrors(object report)
        {
            return (IList)report.GetType()
                .GetField("Errors", BindingFlags.Public | BindingFlags.Instance)
                .GetValue(report);
        }

        private static Type GetEditorToolType(string fullName)
        {
            Type type = GetLoadedType(fullName);

            Assert.That(type, Is.Not.Null, "Could not find editor tool type " + fullName);
            return type;
        }

        private static Type GetLoadedType(string fullName)
        {
            return AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType(fullName))
                .FirstOrDefault(candidate => candidate != null);
        }

        private static bool InvokeFacingRule(MethodInfo method, float direction, bool nativeFacesRight, bool currentFlip)
        {
            return (bool)method.Invoke(null, new object[] { direction, nativeFacesRight, currentFlip, 0.1f });
        }

        private static AlphaMetrics AnalyzeAlpha(string assetPath)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            byte[] bytes = File.ReadAllBytes(Path.Combine(projectRoot, assetPath));
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);

            try
            {
                Assert.That(ImageConversion.LoadImage(texture, bytes, false), Is.True, assetPath);
                Color32[] pixels = texture.GetPixels32();
                int minX = texture.width;
                int minY = texture.height;
                int maxX = -1;
                int maxY = -1;
                int nonTransparent = 0;

                for (int y = 0; y < texture.height; y++)
                {
                    for (int x = 0; x < texture.width; x++)
                    {
                        if (pixels[y * texture.width + x].a == 0)
                        {
                            continue;
                        }

                        nonTransparent++;
                        minX = Mathf.Min(minX, x);
                        minY = Mathf.Min(minY, y);
                        maxX = Mathf.Max(maxX, x);
                        maxY = Mathf.Max(maxY, y);
                    }
                }

                int supportCount = 0;
                float supportX = 0f;

                for (int y = minY; y <= Mathf.Min(maxY, minY + 12); y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        if (pixels[y * texture.width + x].a == 0)
                        {
                            continue;
                        }

                        supportCount++;
                        supportX += x;
                    }
                }

                return new AlphaMetrics
                {
                    Bounds = new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1),
                    NonTransparentPixelCount = nonTransparent,
                    SupportPixelCount = supportCount,
                    SupportMeanX = supportX / supportCount
                };
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }

        private struct AlphaMetrics
        {
            public RectInt Bounds;
            public int NonTransparentPixelCount;
            public int SupportPixelCount;
            public float SupportMeanX;
        }
    }
}
