using System;
using System.Collections.Generic;
using System.Linq;
using Synaptrace.Systems;
using UnityEditor;
using UnityEditor.Tilemaps;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Synaptrace.EditorTools
{
    public static class SynaptraceTileAssetBuilder
    {
        public const string CalibrationAtlasPath =
            "Assets/Resources/Synaptrace/Pixel/synaptrace-world-tiles-calibration.png";
        public const string TransitAtlasPath =
            "Assets/Resources/Synaptrace/Pixel/synaptrace-world-tiles-transit.png";
        public const string JumpPadTexturePath =
            "Assets/Resources/Synaptrace/Pixel/synaptrace-jump-pad.png";
        public const string CalibrationTileFolder =
            "Assets/Resources/Synaptrace/Tiles/Calibration";
        public const string TransitTileFolder =
            "Assets/Resources/Synaptrace/Tiles/Transit";
        public const string PaletteFolder =
            "Assets/Tiles/Synaptrace Palettes";
        public const string CalibrationPalettePath =
            PaletteFolder + "/Synaptrace - Calibration Complex.prefab";
        public const string TransitPalettePath =
            PaletteFolder + "/Synaptrace - Ruined Transit Hub.prefab";
        public const string JumpPadPrefabFolder =
            "Assets/Prefabs/World";
        public const string JumpPadPrefabPath =
            JumpPadPrefabFolder + "/Synaptrace Jump Pad Trigger.prefab";
        public const int AtlasColumns = 6;
        public const int AtlasRows = 4;
        public const int PaletteRows = 5;
        public const int JumpPadTileIndex = 24;
        public const int CellPixels = 256;
        public const float PixelsPerUnit = 512f;
        public const float JumpPadPixelsPerUnit = 1448f;

        private static readonly string[] TileRoleNames =
        {
            "platform-left",
            "platform-middle",
            "platform-right",
            "platform-isolated",
            "wall-top",
            "wall-middle",
            "wall-bottom",
            "structural-fill",
            "structural-fill-alt",
            "structural-fill-glitch",
            "void-frame",
            "micro-check",
            "signal-cyan",
            "signal-yellow",
            "signal-magenta",
            "signal-red",
            "route-right",
            "route-up",
            "calibration-marker",
            "data-rain",
            "background-panel",
            "support-rib",
            "glitch-shards",
            "cable-rail"
        };

        [MenuItem("Synaptrace/World/Build Synaptrace Tile Assets")]
        public static void BuildAll()
        {
            EnsureFolder(CalibrationTileFolder);
            EnsureFolder(TransitTileFolder);
            EnsureFolder(JumpPadPrefabFolder);
            Sprite jumpPadSprite = PrepareJumpPadSprite();
            GameObject jumpPadPrefab = BuildJumpPadPrefab();
            BuildTheme(CalibrationAtlasPath, CalibrationTileFolder, "calibration");
            BuildTheme(TransitAtlasPath, TransitTileFolder, "transit");
            BuildJumpPadTile(CalibrationTileFolder, jumpPadSprite, jumpPadPrefab);
            BuildJumpPadTile(TransitTileFolder, jumpPadSprite, jumpPadPrefab);
            BuildPaintablePalette(
                CalibrationTileFolder,
                CalibrationPalettePath,
                "Synaptrace - Calibration Complex");
            BuildPaintablePalette(
                TransitTileFolder,
                TransitPalettePath,
                "Synaptrace - Ruined Transit Hub");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(
                "[Synaptrace] Built 50 world Tile assets, a functional jump pad, and two populated Tile Palettes.");
        }

        public static void BuildAllBatch()
        {
            try
            {
                BuildAll();
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);

                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }

                throw;
            }
        }

        public static void BuildWorldAndGenerateHubBatch()
        {
            try
            {
                BuildAll();
                RuinedTransitHubSceneGenerator.GenerateScene();
                RuinedTransitHubValidationReport report = RuinedTransitHubValidator.ValidateOpenScene();

                if (!report.Passed)
                {
                    throw new InvalidOperationException(
                        "Generated Ruined Transit Hub validation failed: " + string.Join(" | ", report.Errors));
                }

                Debug.Log(
                    "[Synaptrace] World build complete. Generated scene validation passed with "
                    + report.Warnings.Count + " warning(s).");
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);

                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1);
                }

                throw;
            }
        }

        private static void BuildTheme(string atlasPath, string tileFolder, string themePrefix)
        {
            TextureImporter importer = AssetImporter.GetAtPath(atlasPath) as TextureImporter;

            if (importer == null)
            {
                throw new InvalidOperationException("Missing generated world atlas: " + atlasPath);
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.isReadable = true;
            importer.SaveAndReimport();

            SliceAtlas(importer, atlasPath, themePrefix);

            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(atlasPath)
                .OfType<Sprite>()
                .OrderBy(sprite => sprite.name, StringComparer.Ordinal)
                .ToArray();

            if (sprites.Length != TileRoleNames.Length)
            {
                throw new InvalidOperationException(
                    atlasPath + " must contain exactly " + TileRoleNames.Length + " sliced sprites, but found " + sprites.Length + ".");
            }

            for (int i = 0; i < sprites.Length; i++)
            {
                string tileName = i.ToString("00") + "_" + TileRoleNames[i];
                string tilePath = tileFolder + "/" + tileName + ".asset";
                Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);

                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    tile.name = tileName;
                    AssetDatabase.CreateAsset(tile, tilePath);
                }

                tile.sprite = sprites[i];
                tile.color = ResolveTileTint(i);
                tile.transform = Matrix4x4.Scale(ResolveTileOverlapScale(i));
                tile.flags = TileFlags.LockColor | TileFlags.LockTransform;
                tile.colliderType = Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
            }
        }

        public static Vector3 ResolveTileOverlapScale(int tileIndex)
        {
            if (tileIndex >= 0 && tileIndex <= 3)
            {
                return new Vector3(1.32f, 1.18f, 1f);
            }

            if (tileIndex >= 4 && tileIndex <= 6)
            {
                return new Vector3(1.18f, 1.32f, 1f);
            }

            if (tileIndex >= 7 && tileIndex <= 9)
            {
                return new Vector3(1.3f, 1.3f, 1f);
            }

            if (tileIndex >= 12 && tileIndex <= 17)
            {
                return new Vector3(1.22f, 1.22f, 1f);
            }

            if (tileIndex == 20)
            {
                return new Vector3(1.3f, 1.34f, 1f);
            }

            if (tileIndex == 21)
            {
                return new Vector3(1.28f, 1.36f, 1f);
            }

            return Vector3.one;
        }

        public static Color ResolveTileTint(int tileIndex)
        {
            return tileIndex >= 0 && tileIndex <= 3
                ? new Color(0.34f, 0.38f, 0.4f, 1f)
                : Color.white;
        }

        private static Sprite PrepareJumpPadSprite()
        {
            TextureImporter importer = AssetImporter.GetAtPath(JumpPadTexturePath) as TextureImporter;

            if (importer == null)
            {
                throw new InvalidOperationException("Missing generated jump-pad sprite: " + JumpPadTexturePath);
            }

            AssetDatabase.ImportAsset(
                JumpPadTexturePath,
                ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

            Sprite sprite = AssetDatabase.LoadAllAssetsAtPath(JumpPadTexturePath)
                .OfType<Sprite>()
                .FirstOrDefault();

            if (sprite == null)
            {
                throw new InvalidOperationException("Could not import jump-pad Sprite: " + JumpPadTexturePath);
            }

            return sprite;
        }

        private static GameObject BuildJumpPadPrefab()
        {
            GameObject prefabRoot = new GameObject("Synaptrace Jump Pad Trigger");

            try
            {
                BoxCollider2D padCollider = prefabRoot.AddComponent<BoxCollider2D>();
                padCollider.isTrigger = true;
                padCollider.size = new Vector2(1.3f, 0.18f);
                padCollider.offset = new Vector2(0f, 0.22f);
                JumpPad jumpPad = prefabRoot.AddComponent<JumpPad>();
                jumpPad.Configure(17.5f, 0.82f, 0.18f);
                return PrefabUtility.SaveAsPrefabAsset(prefabRoot, JumpPadPrefabPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(prefabRoot);
            }
        }

        private static void BuildJumpPadTile(string tileFolder, Sprite sprite, GameObject jumpPadPrefab)
        {
            string tilePath = tileFolder + "/24_jump-pad.asset";
            Tile tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);

            if (tile == null)
            {
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = "24_jump-pad";
                AssetDatabase.CreateAsset(tile, tilePath);
            }

            tile.sprite = sprite;
            tile.color = Color.white;
            tile.transform = Matrix4x4.identity;
            tile.gameObject = jumpPadPrefab;
            tile.flags = TileFlags.LockColor | TileFlags.LockTransform;
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
        }

        private static void BuildPaintablePalette(
            string tileFolder,
            string palettePath,
            string paletteName)
        {
            EnsureFolder(PaletteFolder);
            TileBase[] tiles = TileRoleNames
                .Select((role, index) => tileFolder + "/" + index.ToString("00") + "_" + role + ".asset")
                .Select(AssetDatabase.LoadAssetAtPath<TileBase>)
                .Concat(new[] { AssetDatabase.LoadAssetAtPath<TileBase>(tileFolder + "/24_jump-pad.asset") })
                .ToArray();

            if (tiles.Any(tile => tile == null))
            {
                throw new InvalidOperationException(
                    tileFolder + " is missing one or more generated Tile assets required by its palette.");
            }

            GameObject paletteAsset = AssetDatabase.LoadAssetAtPath<GameObject>(palettePath);

            if (paletteAsset == null)
            {
                paletteAsset = GridPaletteUtility.CreateNewPalette(
                    PaletteFolder,
                    paletteName,
                    GridLayout.CellLayout.Rectangle,
                    GridPalette.CellSizing.Manual,
                    new Vector3(0.5f, 0.5f, 1f),
                    GridLayout.CellSwizzle.XYZ);
            }

            if (paletteAsset == null || AssetDatabase.GetAssetPath(paletteAsset) != palettePath)
            {
                throw new InvalidOperationException("Could not create the Tile Palette at " + palettePath + ".");
            }

            GameObject paletteRoot = PrefabUtility.LoadPrefabContents(palettePath);

            try
            {
                Grid grid = paletteRoot.GetComponent<Grid>();
                Tilemap tilemap = paletteRoot.GetComponentInChildren<Tilemap>(true);

                if (grid == null || tilemap == null)
                {
                    throw new InvalidOperationException(
                        "Tile Palette prefab is missing its Grid or Tilemap: " + palettePath + ".");
                }

                paletteRoot.name = paletteName;
                tilemap.gameObject.name = "Paintable Tiles - 6x5 Role Grid";
                grid.cellLayout = GridLayout.CellLayout.Rectangle;
                grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;
                grid.cellSize = new Vector3(0.5f, 0.5f, 1f);
                grid.cellGap = Vector3.zero;
                tilemap.ClearAllTiles();
                tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);

                for (int i = 0; i < tiles.Length; i++)
                {
                    int column = i % AtlasColumns;
                    int rowFromTop = i / AtlasColumns;
                    tilemap.SetTile(
                        new Vector3Int(column, PaletteRows - rowFromTop - 1, 0),
                        tiles[i]);
                }

                tilemap.CompressBounds();
                EditorUtility.SetDirty(grid);
                EditorUtility.SetDirty(tilemap);
                PrefabUtility.SaveAsPrefabAsset(paletteRoot, palettePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(paletteRoot);
            }
        }

        private static void SliceAtlas(TextureImporter importer, string atlasPath, string themePrefix)
        {
            SpriteDataProviderFactories factories = new SpriteDataProviderFactories();
            factories.Init();
            ISpriteEditorDataProvider provider = factories.GetSpriteEditorDataProviderFromObject(importer);

            if (provider == null)
            {
                throw new InvalidOperationException("Could not create a Sprite data provider for " + atlasPath + ".");
            }

            provider.InitSpriteEditorDataProvider();
            Dictionary<string, GUID> existingIds = provider.GetSpriteRects()
                .ToDictionary(rect => rect.name, rect => rect.spriteID, StringComparer.Ordinal);
            SpriteRect[] rects = new SpriteRect[TileRoleNames.Length];

            for (int i = 0; i < rects.Length; i++)
            {
                int column = i % AtlasColumns;
                int rowFromTop = i / AtlasColumns;
                int y = (AtlasRows - rowFromTop - 1) * CellPixels;
                string spriteName = themePrefix + "_" + i.ToString("00") + "_" + TileRoleNames[i];
                rects[i] = new SpriteRect
                {
                    name = spriteName,
                    rect = new Rect(column * CellPixels, y, CellPixels, CellPixels),
                    alignment = SpriteAlignment.Center,
                    pivot = new Vector2(0.5f, 0.5f),
                    border = Vector4.zero,
                    spriteID = existingIds.TryGetValue(spriteName, out GUID existingId)
                        ? existingId
                        : GUID.Generate()
                };
            }

            provider.SetSpriteRects(rects);
            ISpriteNameFileIdDataProvider nameProvider =
                provider.GetDataProvider<ISpriteNameFileIdDataProvider>();

            if (nameProvider != null)
            {
                nameProvider.SetNameFileIdPairs(rects
                    .Select(rect => new SpriteNameFileIdPair(rect.name, rect.spriteID))
                    .ToArray());
            }

            provider.Apply();
            AssetDatabase.ImportAsset(atlasPath, ImportAssetOptions.ForceUpdate);
        }

        private static void EnsureFolder(string folderPath)
        {
            string[] parts = folderPath.Split('/');
            string current = parts[0];

            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];

                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }
    }
}
