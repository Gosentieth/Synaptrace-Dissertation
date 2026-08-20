using System.Collections.Generic;
using Synaptrace.Combat;
using Synaptrace.Enemies;
using UnityEngine;

namespace Synaptrace.Presentation
{
    public static class PixelArtLibrary
    {
        private const string PlayerRunSheetPath = "Synaptrace/Pixel/synaptrace-signal-android-run-sheet";
        private const string PlayerActionSheetPath = "Synaptrace/Pixel/synaptrace-signal-android-action-sheet";
        private const string CoreWeaponPath = "Synaptrace/Pixel/synaptrace-core-weapon";
        private const string EnemySheetPath = "Synaptrace/Pixel/synaptrace-pixel-enemies-sheet";
        private const string SkitterAnimationPath = "Synaptrace/Pixel/synaptrace-enemy-skitter-animation-sheet";
        private const string SignalOrbAnimationPath = "Synaptrace/Pixel/synaptrace-enemy-signal-orb-animation-sheet";
        private const string SentinelAnimationPath = "Synaptrace/Pixel/synaptrace-enemy-sentinel-animation-sheet";
        private const string BruteAnimationPath = "Synaptrace/Pixel/synaptrace-enemy-brute-animation-sheet";
        private const string IndustrialSheetPath = "Synaptrace/Pixel/kenney-industrial-tilemap";
        private const int IndustrialTileSize = 18;
        private const int IndustrialColumns = 16;

        private static Sprite[] playerRunSprites;
        private static Sprite[] playerActionSprites;
        private static Sprite coreWeaponSprite;
        private static Sprite[] enemySprites;
        private static Sprite[] skitterAnimationSprites;
        private static Sprite[] signalOrbAnimationSprites;
        private static Sprite[] sentinelAnimationSprites;
        private static Sprite[] bruteAnimationSprites;
        private static readonly Dictionary<int, Sprite> IndustrialSprites = new Dictionary<int, Sprite>();

        public static Sprite GetPlayerFrame(int index)
        {
            return index switch
            {
                0 => GetPlayerActionFrame(0),
                1 => GetPlayerRunFrame(0),
                2 => GetPlayerRunFrame(4),
                _ => GetPlayerActionFrame(3)
            };
        }

        public static Sprite GetPlayerRunFrame(int index)
        {
            if (playerRunSprites == null || playerRunSprites.Length != 8 || playerRunSprites[0] == null)
            {
                playerRunSprites = SliceGrid(
                    Resources.Load<Texture2D>(PlayerRunSheetPath),
                    4,
                    2,
                    "Signal Android Run",
                    400f);
            }

            return playerRunSprites != null && playerRunSprites.Length == 8
                ? playerRunSprites[Mathf.Clamp(index, 0, 7)]
                : null;
        }

        public static Sprite GetPlayerActionFrame(int index)
        {
            if (playerActionSprites == null || playerActionSprites.Length != 8 || playerActionSprites[0] == null)
            {
                playerActionSprites = SliceGrid(
                    Resources.Load<Texture2D>(PlayerActionSheetPath),
                    4,
                    2,
                    "Signal Android Action",
                    400f);
            }

            return playerActionSprites != null && playerActionSprites.Length == 8
                ? playerActionSprites[Mathf.Clamp(index, 0, 7)]
                : null;
        }

        public static Sprite GetCoreWeapon()
        {
            if (coreWeaponSprite == null)
            {
                Texture2D texture = Resources.Load<Texture2D>(CoreWeaponPath);

                if (texture == null)
                {
                    return null;
                }

                texture.filterMode = FilterMode.Point;
                texture.wrapMode = TextureWrapMode.Clamp;
                Rect artRect = texture.width == 1747 && texture.height == 900
                    ? new Rect(50f, 197f, 1648f, 549f)
                    : new Rect(0f, 0f, texture.width, texture.height);
                coreWeaponSprite = Sprite.Create(
                    texture,
                    artRect,
                    new Vector2(0.5f, 0.5f),
                    1500f,
                    0,
                    SpriteMeshType.FullRect);
                coreWeaponSprite.name = "Synaptrace Core Weapon";
            }

            return coreWeaponSprite;
        }

        public static Sprite GetEnemy(EnemyArchetype archetype)
        {
            Sprite animatedIdle = GetEnemyFrame(archetype, 0);

            if (animatedIdle != null)
            {
                return animatedIdle;
            }

            if (enemySprites == null || enemySprites.Length != 4 || enemySprites[0] == null)
            {
                enemySprites = SliceQuadrants(Resources.Load<Texture2D>(EnemySheetPath), "Pixel Enemy", 510f);
            }

            int index = archetype switch
            {
                EnemyArchetype.Skitter => 0,
                EnemyArchetype.SignalOrb => 1,
                EnemyArchetype.Sentinel => 2,
                EnemyArchetype.Brute => 3,
                _ => 2
            };

            return enemySprites != null && enemySprites.Length == 4 ? enemySprites[index] : null;
        }

        public static Sprite GetEnemyFrame(EnemyArchetype archetype, int index)
        {
            Sprite[] frames = archetype switch
            {
                EnemyArchetype.Skitter => GetOrCreateEnemyAnimation(
                    ref skitterAnimationSprites,
                    SkitterAnimationPath,
                    "Neural Skitter",
                    true),
                EnemyArchetype.SignalOrb => GetOrCreateEnemyAnimation(
                    ref signalOrbAnimationSprites,
                    SignalOrbAnimationPath,
                    "Signal Orb",
                    false),
                EnemyArchetype.Brute => GetOrCreateEnemyAnimation(
                    ref bruteAnimationSprites,
                    BruteAnimationPath,
                    "Wreckage Brute",
                    true),
                _ => GetOrCreateEnemyAnimation(
                    ref sentinelAnimationSprites,
                    SentinelAnimationPath,
                    "Corrupted Sentinel",
                    true)
            };

            return frames != null && frames.Length == 8
                ? frames[Mathf.Clamp(index, 0, 7)]
                : null;
        }

        private static Sprite[] GetOrCreateEnemyAnimation(
            ref Sprite[] cache,
            string path,
            string prefix,
            bool footAligned)
        {
            if (cache == null || cache.Length != 8 || cache[0] == null)
            {
                cache = SliceGrid(Resources.Load<Texture2D>(path), 4, 2, prefix, 400f, footAligned);
            }

            return cache;
        }

        public static Sprite GetIndustrialTile(int index)
        {
            Texture2D texture = Resources.Load<Texture2D>(IndustrialSheetPath);

            if (texture == null)
            {
                return null;
            }

            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            int rows = texture.height / IndustrialTileSize;
            int tileCount = IndustrialColumns * rows;
            int clampedIndex = Mathf.Clamp(index, 0, Mathf.Max(0, tileCount - 1));

            if (IndustrialSprites.TryGetValue(clampedIndex, out Sprite cached) && cached != null)
            {
                return cached;
            }

            int column = clampedIndex % IndustrialColumns;
            int rowFromTop = clampedIndex / IndustrialColumns;
            int y = texture.height - (rowFromTop + 1) * IndustrialTileSize;
            Rect rect = new Rect(column * IndustrialTileSize, y, IndustrialTileSize, IndustrialTileSize);
            Sprite sprite = Sprite.Create(
                texture,
                rect,
                new Vector2(0.5f, 0.5f),
                IndustrialTileSize,
                0,
                SpriteMeshType.FullRect);
            sprite.name = "Kenney Industrial Tile " + clampedIndex.ToString("0000");
            IndustrialSprites[clampedIndex] = sprite;
            return sprite;
        }

        private static Sprite[] SliceQuadrants(Texture2D texture, string prefix, float pixelsPerUnit)
        {
            return SliceGrid(texture, 2, 2, prefix, pixelsPerUnit);
        }

        private static Sprite[] SliceGrid(
            Texture2D texture,
            int columns,
            int rows,
            string prefix,
            float pixelsPerUnit,
            bool footAligned = false)
        {
            if (texture == null)
            {
                Debug.LogError("Synaptrace pixel-art sheet is missing from Resources.");
                return null;
            }

            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;
            int safeColumns = Mathf.Max(1, columns);
            int safeRows = Mathf.Max(1, rows);
            int cellWidth = texture.width / safeColumns;
            int cellHeight = texture.height / safeRows;
            Sprite[] sprites = new Sprite[safeColumns * safeRows];
            Color32[] readablePixels = footAligned && texture.isReadable ? texture.GetPixels32() : null;

            for (int i = 0; i < sprites.Length; i++)
            {
                int column = i % safeColumns;
                int rowFromTop = i / safeColumns;
                int y = texture.height - (rowFromTop + 1) * cellHeight;
                Vector2 pivot = new Vector2(0.5f, 0.5f);

                if (readablePixels != null)
                {
                    int lowestOpaqueY = FindLowestOpaqueY(
                        readablePixels,
                        texture.width,
                        column * cellWidth,
                        y,
                        cellWidth,
                        cellHeight);
                    pivot.y = Mathf.Clamp01(lowestOpaqueY / (float)cellHeight);
                }

                sprites[i] = Sprite.Create(
                    texture,
                    new Rect(column * cellWidth, y, cellWidth, cellHeight),
                    pivot,
                    pixelsPerUnit,
                    0,
                    SpriteMeshType.FullRect);
                sprites[i].name = prefix + " " + i;
            }

            return sprites;
        }

        private static int FindLowestOpaqueY(
            Color32[] pixels,
            int textureWidth,
            int cellX,
            int cellY,
            int cellWidth,
            int cellHeight)
        {
            for (int localY = 0; localY < cellHeight; localY++)
            {
                int row = (cellY + localY) * textureWidth + cellX;

                for (int localX = 0; localX < cellWidth; localX++)
                {
                    if (pixels[row + localX].a >= 128)
                    {
                        return localY;
                    }
                }
            }

            return cellHeight / 2;
        }
    }
}
