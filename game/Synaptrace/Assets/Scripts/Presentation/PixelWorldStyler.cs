using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Synaptrace.Presentation
{
    public enum WorldTileTheme
    {
        Calibration,
        Transit
    }

    [DefaultExecutionOrder(900)]
    public sealed class PixelWorldStyler : MonoBehaviour
    {
        public const string TilemapRootName = "Synaptrace World Tilemaps";
        public const string BackgroundTilemapName = "01 Background Architecture Tilemap";
        public const string StructureTilemapName = "02 Structural Surface Tilemap";
        public const string SignalTilemapName = "03 Functional Signal Tilemap";
        public const string ForegroundTilemapName = "04 Foreground Distortion Tilemap";
        public const float CellSize = 0.5f;

        private const int RequiredTileCount = 25;
        private const string CalibrationResourcePath = "Synaptrace/Tiles/Calibration";
        private const string TransitResourcePath = "Synaptrace/Tiles/Transit";

        [SerializeField] private WorldTileTheme theme = WorldTileTheme.Calibration;
        [SerializeField] private bool hideLegacyWorldArt = true;

        public WorldTileTheme Theme => theme;

        private void Start()
        {
            QualitySettings.antiAliasing = 0;
            ApplyToScene();
        }

        public void ConfigureTheme(WorldTileTheme newTheme)
        {
            theme = newTheme;
        }

        [ContextMenu("Rebuild Synaptrace World Tilemaps")]
        public void ApplyToScene()
        {
            TileBase[] tiles = LoadThemeTiles();

            if (tiles.Length < RequiredTileCount)
            {
                Debug.LogWarning(
                    "[Synaptrace] World Tile assets are not ready for " + theme + ". "
                    + "Run Synaptrace/World/Build Synaptrace Tile Assets.");
                return;
            }

            int groundLayer = LayerMask.NameToLayer("Ground");
            BoxCollider2D[] ground = FindObjectsByType<BoxCollider2D>(FindObjectsSortMode.None)
                .Where(collider => collider != null
                    && !collider.isTrigger
                    && collider.gameObject.layer == groundLayer)
                .OrderBy(collider => collider.bounds.min.x)
                .ThenBy(collider => collider.bounds.min.y)
                .ToArray();

            if (ground.Length == 0)
            {
                return;
            }

            if (hideLegacyWorldArt)
            {
                HideLegacySceneArt(ground);
            }

            RemoveExistingTilemapRoot();
            Grid grid = CreateGrid();
            Tilemap background = CreateTilemap(grid.transform, BackgroundTilemapName, -24);
            Tilemap structure = CreateTilemap(grid.transform, StructureTilemapName, 4);
            Tilemap signals = CreateTilemap(grid.transform, SignalTilemapName, 6);
            Tilemap foreground = CreateTilemap(grid.transform, ForegroundTilemapName, 26);

            Bounds worldBounds = ground[0].bounds;

            for (int i = 1; i < ground.Length; i++)
            {
                worldBounds.Encapsulate(ground[i].bounds);
            }

            PaintBackground(background, tiles, worldBounds);

            for (int i = 0; i < ground.Length; i++)
            {
                PaintCollider(structure, signals, tiles, ground[i], i);
            }

            PaintForeground(foreground, tiles, worldBounds);
            ConfigureCameraPalette();
        }

        private TileBase[] LoadThemeTiles()
        {
            string path = theme == WorldTileTheme.Transit
                ? TransitResourcePath
                : CalibrationResourcePath;
            return Resources.LoadAll<TileBase>(path)
                .OrderBy(tile => tile.name, StringComparer.Ordinal)
                .ToArray();
        }

        private static Grid CreateGrid()
        {
            GameObject root = new GameObject(TilemapRootName);
            Grid grid = root.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Rectangle;
            grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;
            grid.cellSize = new Vector3(CellSize, CellSize, 1f);
            grid.cellGap = Vector3.zero;
            return grid;
        }

        private static Tilemap CreateTilemap(Transform parent, string objectName, int sortingOrder)
        {
            GameObject tilemapObject = new GameObject(objectName);
            tilemapObject.transform.SetParent(parent, false);
            Tilemap tilemap = tilemapObject.AddComponent<Tilemap>();
            TilemapRenderer renderer = tilemapObject.AddComponent<TilemapRenderer>();
            renderer.mode = TilemapRenderer.Mode.Chunk;
            renderer.sortOrder = TilemapRenderer.SortOrder.TopLeft;
            renderer.sortingOrder = sortingOrder;
            tilemap.animationFrameRate = 8f;
            tilemap.color = Color.white;
            tilemap.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
            return tilemap;
        }

        private static void PaintCollider(
            Tilemap structure,
            Tilemap signals,
            TileBase[] tiles,
            BoxCollider2D collider,
            int colliderIndex)
        {
            GetCellRange(collider.bounds, out int xMin, out int xMax, out int yMin, out int yMax);
            int width = xMax - xMin + 1;
            int height = yMax - yMin + 1;

            for (int y = yMin; y <= yMax; y++)
            {
                for (int x = xMin; x <= xMax; x++)
                {
                    int tileIndex;

                    if (height == 1)
                    {
                        tileIndex = width == 1
                            ? 3
                            : x == xMin
                                ? 0
                                : x == xMax
                                    ? 2
                                    : 1;
                    }
                    else if (width == 1)
                    {
                        tileIndex = y == yMax
                            ? 4
                            : y == yMin
                                ? 6
                                : 5;
                    }
                    else if (y == yMax)
                    {
                        tileIndex = x == xMin ? 0 : x == xMax ? 2 : 1;
                    }
                    else
                    {
                        tileIndex = 7 + PositiveHash(x, y, colliderIndex) % 3;
                    }

                    structure.SetTile(new Vector3Int(x, y, 0), tiles[tileIndex]);
                }
            }

            int accentIndex = ResolveSignalTile(collider.name, colliderIndex);
            int accentSpacing = ResolveSignalSpacing(collider.name);

            for (int x = xMin + Mathf.Max(0, accentSpacing / 2); x <= xMax; x += accentSpacing)
            {
                signals.SetTile(new Vector3Int(x, yMax, 0), tiles[accentIndex]);
            }

            if (ShouldPlaceJumpPad(collider.name))
            {
                int padX = Mathf.RoundToInt((xMin + xMax) * 0.5f);
                signals.SetTile(new Vector3Int(padX, yMax, 0), tiles[24]);
            }
        }

        public static bool ShouldPlaceJumpPad(string colliderName)
        {
            return !string.IsNullOrEmpty(colliderName)
                && (colliderName.IndexOf("Jump Pad", StringComparison.OrdinalIgnoreCase) >= 0
                    || colliderName.IndexOf("OptionalLiftBase", StringComparison.OrdinalIgnoreCase) >= 0
                    || colliderName.IndexOf("WBasin_Geo_EntryDeck", StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static int ResolveSignalSpacing(string colliderName)
        {
            return colliderName.IndexOf("Optional", StringComparison.OrdinalIgnoreCase) >= 0 ? 5 : 9;
        }

        private static int ResolveSignalTile(string colliderName, int seed)
        {
            if (colliderName.IndexOf("Sealed", StringComparison.OrdinalIgnoreCase) >= 0
                || colliderName.IndexOf("Locked", StringComparison.OrdinalIgnoreCase) >= 0
                || colliderName.IndexOf("Bulkhead", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 15;
            }

            if (colliderName.IndexOf("Optional", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return 12;
            }

            return 12 + Mathf.Abs(seed) % 3;
        }

        private void PaintBackground(Tilemap tilemap, TileBase[] tiles, Bounds bounds)
        {
            int xMin = Mathf.FloorToInt(bounds.min.x / CellSize) - 10;
            int xMax = Mathf.CeilToInt(bounds.max.x / CellSize) + 10;
            int yMin = Mathf.FloorToInt(bounds.min.y / CellSize) - 6;
            int yMax = Mathf.CeilToInt(bounds.max.y / CellSize) + 12;
            int themeSeed = theme == WorldTileTheme.Transit ? 47 : 11;

            for (int x = xMin; x <= xMax; x++)
            {
                int localX = x - xMin;

                if (localX % 18 == 0)
                {
                    for (int y = yMin + 2; y <= yMax; y++)
                    {
                        tilemap.SetTile(new Vector3Int(x, y, 0), tiles[21]);
                    }

                    continue;
                }

                if (localX % 18 == 7)
                {
                    int panelBottom = yMin + 6 + PositiveHash(x, yMin, themeSeed) % 8;

                    for (int panelX = x; panelX < x + 4 && panelX <= xMax; panelX++)
                    {
                        for (int panelY = panelBottom; panelY < panelBottom + 5 && panelY <= yMax; panelY++)
                        {
                            tilemap.SetTile(new Vector3Int(panelX, panelY, 0), tiles[20]);
                        }
                    }

                    tilemap.SetTile(new Vector3Int(x + 1, panelBottom + 2, 0), tiles[19]);
                }

                if (localX % 27 == 13)
                {
                    int markerY = yMin + 9 + PositiveHash(x, yMax, themeSeed) % 10;
                    tilemap.SetTile(new Vector3Int(x, markerY, 0), tiles[18]);
                    tilemap.SetTile(new Vector3Int(x + 2, markerY + 2, 0), tiles[22]);
                }

                if (localX % 31 == 21)
                {
                    tilemap.SetTile(new Vector3Int(x, yMin + 5, 0), tiles[11]);
                }
            }
        }

        private void PaintForeground(Tilemap tilemap, TileBase[] tiles, Bounds bounds)
        {
            int xMin = Mathf.FloorToInt(bounds.min.x / CellSize) - 4;
            int xMax = Mathf.CeilToInt(bounds.max.x / CellSize) + 4;
            int yMin = Mathf.FloorToInt(bounds.min.y / CellSize) - 3;

            for (int x = xMin + 6; x <= xMax; x += 28)
            {
                tilemap.SetTile(new Vector3Int(x, yMin, 0), tiles[23]);

                if (theme == WorldTileTheme.Transit)
                {
                    tilemap.SetTile(new Vector3Int(x + 2, yMin + 1, 0), tiles[22]);
                }
            }
        }

        private static void GetCellRange(
            Bounds bounds,
            out int xMin,
            out int xMax,
            out int yMin,
            out int yMax)
        {
            const float inset = 0.001f;
            xMin = Mathf.FloorToInt((bounds.min.x + inset) / CellSize);
            xMax = Mathf.CeilToInt((bounds.max.x - inset) / CellSize) - 1;
            yMin = Mathf.FloorToInt((bounds.min.y + inset) / CellSize);
            yMax = Mathf.CeilToInt((bounds.max.y - inset) / CellSize) - 1;
            xMax = Mathf.Max(xMin, xMax);
            yMax = Mathf.Max(yMin, yMax);
        }

        private static int PositiveHash(int x, int y, int seed)
        {
            unchecked
            {
                int value = x * 73856093 ^ y * 19349663 ^ seed * 83492791;
                return value == int.MinValue ? 0 : Mathf.Abs(value);
            }
        }

        private void ConfigureCameraPalette()
        {
            Camera camera = Camera.main;

            if (camera == null)
            {
                return;
            }

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = theme == WorldTileTheme.Transit
                ? new Color(0.76f, 0.76f, 0.73f, 1f)
                : new Color(0.86f, 0.88f, 0.87f, 1f);
        }

        private static void HideLegacySceneArt(BoxCollider2D[] ground)
        {
            for (int i = 0; i < ground.Length; i++)
            {
                SpriteRenderer[] renderers = ground[i].GetComponentsInChildren<SpriteRenderer>(true);

                for (int j = 0; j < renderers.Length; j++)
                {
                    renderers[j].enabled = false;
                }
            }

            DisableRootSprites("Background - Simulation Grid", null);
            DisableRootSprites("THub_Decoration", "ExitGate");
        }

        private static void DisableRootSprites(string rootName, string preservedNameFragment)
        {
            GameObject root = GameObject.Find(rootName);

            if (root == null)
            {
                return;
            }

            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (!string.IsNullOrEmpty(preservedNameFragment)
                    && renderers[i].name.IndexOf(preservedNameFragment, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    continue;
                }

                renderers[i].enabled = false;
            }
        }

        private static void RemoveExistingTilemapRoot()
        {
            GameObject existing = GameObject.Find(TilemapRootName);

            if (existing == null)
            {
                return;
            }

            if (Application.isPlaying)
            {
                Destroy(existing);
            }
            else
            {
                DestroyImmediate(existing);
            }
        }
    }
}
