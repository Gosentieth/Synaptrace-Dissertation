using System.Collections.Generic;
using System.Linq;
using Synaptrace.Adaptation;
using Synaptrace.Combat;
using Synaptrace.Core;
using Synaptrace.Enemies;
using Synaptrace.Player;
using Synaptrace.Presentation;
using Synaptrace.Systems;
using Synaptrace.Telemetry;
using Synaptrace.UI;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Synaptrace.World
{
    /// <summary>
    /// Deterministic connected campaign. The authored collision route is independent of adaptation;
    /// learned difficulty never moves a ledge or removes a recovery route.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class OpenWorldBootstrapper : MonoBehaviour
    {
        public const float WorldWidth = 400f;
        public const float CellSize = 0.5f;
        public static readonly OpenWorldRegion[] Regions =
        {
            new OpenWorldRegion("transit-hub", "Transit Hub", 0f, new Color(0.25f, 0.91f, 1f)),
            new OpenWorldRegion("wreckage-basin", "Wreckage Basin", 80f, new Color(1f, 0.63f, 0.26f)),
            new OpenWorldRegion("sunken-district", "Sunken District", 160f, new Color(0.27f, 1f, 0.74f)),
            new OpenWorldRegion("neural-facility", "Neural Facility", 240f, new Color(0.75f, 0.55f, 1f)),
            new OpenWorldRegion("signal-spire", "Signal Spire", 320f, new Color(1f, 0.36f, 0.46f), true)
        };

        public PlayerController Player { get; private set; }
        public IReadOnlyList<OpenWorldPlatform> Platforms => platforms;
        public bool IsBuilt { get; private set; }
        private readonly List<OpenWorldPlatform> platforms = new List<OpenWorldPlatform>();
        private readonly Dictionary<int, Tile> industrialTiles = new Dictionary<int, Tile>();
        private readonly List<Object> ownedAssets = new List<Object>();
        private Transform worldRoot;
        private Transform enemyRoot;
        private PhysicsMaterial2D contactMaterial;
        private Font signageFont;
        private TileBase[] structuralTiles;
        private readonly Tilemap[] structure = new Tilemap[5];
        private readonly Tilemap[] decoration = new Tilemap[5];
        private readonly Tilemap[] backdrop = new Tilemap[5];
        private readonly OpenWorldMeshBuilder[] platformEdges = new OpenWorldMeshBuilder[5];

        private void Awake()
        {
            BuildWorld();
        }

        public void BuildWorld()
        {
            if (IsBuilt || FindFirstObjectByType<PlayerController>() != null) return;
            IsBuilt = true;
            QualitySettings.antiAliasing = 0;
            Application.targetFrameRate = 60;
            Ensure<TelemetryTracker>();
            Ensure<DifficultyManager>();
            Ensure<GameManager>();
            Ensure<LevelManager>();
            Ensure<PrototypeHUD>();
            worldRoot = Container("Synaptrace - The Severed City", transform);
            enemyRoot = Container("Encounters - persistent open world", worldRoot);
            contactMaterial = new PhysicsMaterial2D("Open world zero friction") { friction = 0f, bounciness = 0f };
            ownedAssets.Add(contactMaterial);
            structuralTiles = Resources.LoadAll<TileBase>("Synaptrace/Tiles/Transit").OrderBy(tile => tile.name).ToArray();
            BuildTilemaps();
            platforms.AddRange(CreatePlatformLayout());
            foreach (OpenWorldPlatform platform in platforms) BuildPlatform(platform);
            for (int i = 0; i < Regions.Length; i++)
                platformEdges[i].Create("Bevels and walkable edges / " + Regions[i].DisplayName, worldRoot, 3);
            PaintWorldDetail();
            BuildRecoveryPads();
            BuildHazards();
            Player = CreatePlayer(Regions[0].Spawn);
            GameObject spawn = new GameObject("Campaign Checkpoint Spawn");
            spawn.transform.SetParent(worldRoot, false);
            spawn.transform.position = Regions[0].Spawn;
            spawn.AddComponent<PlayerSpawnPoint>();
            Physics2D.SyncTransforms();
            PopulateEncounters();
            ConfigureCamera();
            gameObject.AddComponent<OpenWorldAtmosphere>().Initialize(Camera.main, Regions);
            Ensure<OpenWorldProgression>().Initialize(Player);
        }

        /// <summary>Public pure layout enables deterministic reachability checks without starting a game.</summary>
        public static List<OpenWorldPlatform> CreatePlatformLayout()
        {
            List<OpenWorldPlatform> result = new List<OpenWorldPlatform>();
            for (int region = 0; region < 4; region++)
            {
                float x = region * 80f;
                result.Add(new OpenWorldPlatform("Arrival concourse", region, x, 0f, 24f, 1f));
                result.Add(new OpenWorldPlatform("Service avenue", region, x + 28f, 0f, 26f, 1f));
                result.Add(new OpenWorldPlatform("Outbound viaduct", region, x + 58f, 0f, 22f, 1f));
                result.Add(new OpenWorldPlatform("Underpass recovery floor", region, x + 21f, -6f, 41f, 1f, true));
                result.Add(new OpenWorldPlatform("Underpass west stair", region, x + 21f, -4.5f, 3f, 0.5f, true));
                result.Add(new OpenWorldPlatform("Underpass west launch ledge", region, x + 24f, -3f, 4f, 0.5f, true));
                result.Add(new OpenWorldPlatform("Underpass east stair", region, x + 59f, -4.5f, 3f, 0.5f, true));
                result.Add(new OpenWorldPlatform("Underpass east launch ledge", region, x + 54f, -3f, 4f, 0.5f, true));
                // Each district has a different rhythm: narrow station stairs, broad crane
                // decks, low aqueduct steps and a longer sequence of server balconies.
                Vector3[][] districtAscents =
                {
                    new[] { new Vector3(13,1.5f,4), new Vector3(18,3,4), new Vector3(23,4.5f,5), new Vector3(29,6,5), new Vector3(35,7.5f,4) },
                    new[] { new Vector3(11,1.5f,6), new Vector3(19,3,5), new Vector3(26,4.5f,4), new Vector3(31,6,4), new Vector3(36,7.5f,3) },
                    new[] { new Vector3(13,1,3), new Vector3(17,2,3), new Vector3(21,3.5f,3), new Vector3(25,5,3), new Vector3(29,6.5f,3), new Vector3(34,7.5f,4) },
                    new[] { new Vector3(13,1,3), new Vector3(17,2.5f,3), new Vector3(21,4,3), new Vector3(25,5.5f,3), new Vector3(30,6.5f,4), new Vector3(35,7.5f,4) }
                };
                Vector3[] ascent = districtAscents[region];
                for (int step = 0; step < ascent.Length; step++)
                    result.Add(new OpenWorldPlatform("Ascension " + (step + 1).ToString("00"), region, x + ascent[step].x, ascent[step].y, ascent[step].z));
                result.Add(new OpenWorldPlatform("Relay observatory", region, x + 40f, 9f, 9f));
                result.Add(new OpenWorldPlatform("Return roof 01", region, x + 50f, 7.5f, region == 3 ? 7f : 5f));
                result.Add(new OpenWorldPlatform("Return roof 02", region, x + 57f, 6f, 5f));
                result.Add(new OpenWorldPlatform("Return roof 03", region, x + 64f, 4.5f, region == 1 ? 7f : 5f));
                result.Add(new OpenWorldPlatform("Return roof 04", region, x + 71f, 3f, 5f));
                result.Add(new OpenWorldPlatform("Antenna secret perch", region, x + 47f, 10.5f, 3f, 0.5f, true));
                result.Add(new OpenWorldPlatform("Antenna summit", region, x + 52f, 12f, 4f, 0.5f, true));
                if (region == 1)
                {
                    result.Add(new OpenWorldPlatform("Salvage cargo mezzanine", region, x + 32f, 1.5f, 6f, 0.5f, true));
                    result.Add(new OpenWorldPlatform("Freight gantry loop", region, x + 39f, 3f, 11f, 0.5f, true));
                    result.Add(new OpenWorldPlatform("Freight gantry return", region, x + 51f, 4.5f, 5f, 0.5f, true));
                }
                else if (region == 2)
                {
                    result.Add(new OpenWorldPlatform("Aqueduct observation bridge", region, x + 31f, -3f, 6f, 0.5f, true));
                    result.Add(new OpenWorldPlatform("Collapsed pump station", region, x + 46f, -3f, 5f, 0.5f, true));
                    result.Add(new OpenWorldPlatform("Pump station foothold", region, x + 50f, -4.5f, 3f, 0.5f, true));
                }
                else if (region == 3)
                {
                    result.Add(new OpenWorldPlatform("Data vault mezzanine", region, x + 32f, 1.5f, 8f, 0.5f, true));
                    result.Add(new OpenWorldPlatform("Data vault crossing", region, x + 43f, 3f, 10f, 0.5f, true));
                    result.Add(new OpenWorldPlatform("Data vault return", region, x + 55f, 4.5f, 6f, 0.5f, true));
                }
            }

            result.Add(new OpenWorldPlatform("Spire approach", 4, 320f, 0f, 80f, 1f));
            result.Add(new OpenWorldPlatform("Spire roof 01", 4, 333f, 1.5f, 4f));
            result.Add(new OpenWorldPlatform("Spire roof 02", 4, 338f, 3f, 4f));
            result.Add(new OpenWorldPlatform("Spire roof 03", 4, 343f, 4.5f, 4f));
            result.Add(new OpenWorldPlatform("Archive overlook", 4, 348f, 6f, 7f));
            result.Add(new OpenWorldPlatform("Observatory return", 4, 356f, 4.5f, 4f));
            result.Add(new OpenWorldPlatform("Spire ascent 01", 4, 360f, 1.5f, 4f));
            result.Add(new OpenWorldPlatform("Spire ascent 02", 4, 364f, 3f, 4f));
            result.Add(new OpenWorldPlatform("Spire ascent 03", 4, 368f, 4.5f, 4f));
            result.Add(new OpenWorldPlatform("Spire ascent 04", 4, 372f, 6f, 4f));
            result.Add(new OpenWorldPlatform("Spire ascent 05", 4, 376f, 7.5f, 2f));
            result.Add(new OpenWorldPlatform("Warden arena", 4, 378f, 8f, 22f, 1f));
            result.Add(new OpenWorldPlatform("Warden cover west", 4, 382f, 10f, 3f, 0.5f, true));
            result.Add(new OpenWorldPlatform("Warden cover east", 4, 392f, 10f, 3f, 0.5f, true));
            result.Add(new OpenWorldPlatform("Western perimeter", 0, -1f, 20f, 1f, 28f));
            result.Add(new OpenWorldPlatform("Eastern perimeter", 4, 400f, 25f, 1f, 33f));
            return result;
        }

        private void BuildTilemaps()
        {
            Grid grid = Container("Tile world - 0.5 unit / 18 pixel CC0 tiles", worldRoot).gameObject.AddComponent<Grid>();
            grid.cellSize = new Vector3(CellSize, CellSize, 1f);
            for (int i = 0; i < Regions.Length; i++)
            {
                Transform root = Container(Regions[i].DisplayName, grid.transform);
                backdrop[i] = Map(root, "Architecture and infrastructure", -14);
                structure[i] = Map(root, "Collision matched terrain", 2);
                decoration[i] = Map(root, "Kenney props and functional signs", 4);
                platformEdges[i] = new OpenWorldMeshBuilder();
            }
        }

        private void BuildPlatform(OpenWorldPlatform spec)
        {
            GameObject platform = new GameObject(Regions[spec.Region].Id + " / " + spec.Name);
            platform.transform.SetParent(worldRoot, false);
            platform.transform.position = spec.Bounds.center;
            platform.layer = GroundLayer;
            BoxCollider2D collider = platform.AddComponent<BoxCollider2D>();
            collider.size = spec.Bounds.size;
            collider.sharedMaterial = contactMaterial;
            if (spec.Region == 2 && spec.Name == "Underpass recovery floor")
            {
                platform.AddComponent<SurfaceModifier>().Configure(SurfaceType.Water, 0.82f, 1f, 1f, 1f, 1f, 1f, true, true, 0f);
            }
            PaintRect(structure[spec.Region], spec.Bounds, spec.Region, true);
            // Continuous fine edges make the exact collision boundary readable at every resolution.
            OpenWorldMeshBuilder edge = platformEdges[spec.Region];
            Color c = Regions[spec.Region].Accent;
            // Front fascia, lit bevel and cast underside shadow give tile geometry depth.
            edge.QuadGradient(spec.Bounds.xMin, spec.Bounds.yMin - 0.12f, spec.Bounds.width, 0.18f,
                new Color(0.016f, 0.023f, 0.035f, 0.5f), new Color(0.024f, 0.037f, 0.055f, 0.9f));
            edge.QuadGradient(spec.Bounds.xMin, spec.Bounds.yMax - 0.19f, spec.Bounds.width, 0.14f,
                new Color(0.13f, 0.19f, 0.23f, 0.55f), new Color(0.4f, 0.53f, 0.59f, 0.75f));
            edge.Quad(spec.Bounds.xMin, spec.Bounds.yMax - 0.045f, spec.Bounds.width, 0.045f, c);
            edge.Quad(spec.Bounds.xMin, spec.Bounds.yMin, spec.Bounds.width, 0.065f, new Color(0.025f, 0.04f, 0.06f));
        }

        private void PaintWorldDetail()
        {
            for (int r = 0; r < 5; r++)
            {
                float left = r * 80;
                Tilemap map = backdrop[r];
                Color accent = Regions[r].Accent;
                // Sparse ruined frames expose the skyline. Dense opaque panel walls
                // destroy parallax depth and compete with the playable silhouettes.
                for (int building = 0; building < 5; building++)
                {
                    int bx = (int)((left + building * 14f + 17f) / CellSize);
                    int height = 6 + Hash(building, r, 7) % 14;
                    for (int y = -11; y < height; y++)
                    {
                        for (int x = bx; x < bx + 5; x++)
                        {
                            bool rim = x == bx || x == bx + 4 || y == height - 1;
                            bool crossbeam = y % 8 == 0;
                            if (!rim && !crossbeam && y > -3) continue;
                            TileBase tile = Structural(rim ? 21 : 20, 1);
                            Put(map, x, y, tile, new Color(0.10f + r * 0.006f, 0.14f, 0.18f, 0.86f));
                        }
                    }
                    Put(map, bx + 2, 1 + building % 3, Industrial(10),
                        new Color(accent.r * 0.38f, accent.g * 0.38f, accent.b * 0.38f, 0.55f));
                }
                // Actual open licensed props: suspended pipes, ladders, cargo, fans and industrial rails.
                for (int x = 5; x < 157; x += 15)
                {
                    int wx = (int)(left / CellSize) + x;
                    int tile = new[] { 69, 70, 74, 89, 90, 104, 105 }[Hash(x, r, 9) % 7];
                    Put(decoration[r], wx, 0, Industrial(tile), Color.Lerp(new Color(.55f,.61f,.64f), accent, 0.16f));
                    if (Hash(x, r, 12) % 5 == 0)
                        for (int y = 1; y < 7; y++) Put(map, wx, y, Industrial(11), new Color(0.22f, 0.29f, 0.33f, 0.64f));
                    Put(map, wx, -3, Industrial(23), new Color(0.18f, 0.25f, 0.3f, 0.7f));
                }
                for (int x = 0; x < 160; x++)
                {
                    Put(map, (int)(left / CellSize) + x, -14, Industrial(r == 1 ? 17 : 81), new Color(0.22f, 0.27f, 0.32f));
                    if (x % 14 == 5)
                        Put(decoration[r], (int)(left / CellSize) + x, -2, Industrial(53), new Color(accent.r * .6f, accent.g * .6f, accent.b * .6f, 0.65f));
                }
                AddArchitecture(r);
                Label(Regions[r].DisplayName.ToUpperInvariant(), new Vector2(left + 6.5f, 3.65f), accent, 0.061f);
                Label("0" + (r + 1) + "   /   THE SEVERED CITY", new Vector2(left + 6.5f, 3.08f), new Color(0.4f, 0.52f, 0.62f), 0.029f);
                if (r < 4)
                {
                    Label("RELAY UPLINK", new Vector2(left + 44f, 11f), accent, 0.047f);
                    Label("ARCHIVE  /  SERVICE TUNNELS", new Vector2(left + 42f, -3.9f), new Color(0.5f, 0.62f, 0.68f), 0.032f);
                    Label("ASCEND  >", new Vector2(left + 13.5f, 0.7f), accent, 0.035f);
                    Label("NEXT DISTRICT  >", new Vector2(left + 76f, 1.5f), accent, 0.035f);
                }
                structure[r].CompressBounds();
                decoration[r].CompressBounds();
                backdrop[r].CompressBounds();
            }
        }

        private void AddArchitecture(int region)
        {
            OpenWorldMeshBuilder art = new OpenWorldMeshBuilder();
            float left = region * 80f;
            Color dark = new Color(0.035f, 0.065f, 0.095f);
            Color metal = new Color(0.11f, 0.17f, 0.22f);
            Color accent = Regions[region].Accent;
            // An arrival canopy gives district lettering a physical home.
            art.QuadGradient(left + 2.8f, 2.65f, 7.4f, 1.65f, dark, new Color(.07f,.11f,.15f));
            art.Quad(left + 2.8f, 4.27f, 7.4f, .035f, new Color(accent.r,accent.g,accent.b,.42f));
            art.Quad(left + 2.8f, 2.65f, .06f, 1.65f, accent * .62f);
            art.Line(new Vector2(left + 3.25f,4.3f), new Vector2(left + 3.25f,6.2f), .04f, metal);
            art.Line(new Vector2(left + 9.7f,4.3f), new Vector2(left + 9.7f,6.2f), .04f, metal);
            for (int i = 0; i < 4; i++)
            {
                float x = left + 12f + i * 21f;
                art.Quad(x, -6f, 0.24f, 19f, dark);
                art.Quad(x + .2f, -6f, .045f, 19f, metal);
                art.Quad(x - 0.4f, 6.2f, 7f, 0.14f, dark);
                art.Quad(x + 0.15f, 2.4f, 0.035f, 1.4f, new Color(accent.r, accent.g, accent.b, 0.13f));
                for (int cable = 0; cable < 3; cable++)
                    art.Line(new Vector2(x, 12f + cable * 0.15f), new Vector2(x + 21f, 11f + cable * 0.15f), 0.018f, metal);
            }
            if (region == 0)
            {
                // Wrecked transit car with lit windows, bogies and its severed overhead rail.
                art.Quad(left + 30f, 1.1f, 16f, 2.1f, metal);
                art.Quad(left + 29.5f, 3.2f, 17f, 0.18f, dark);
                for (int i = 0; i < 7; i++) art.Quad(left + 31f + i * 2f, 2.1f, 1.3f, 0.65f, new Color(0.12f, 0.4f, 0.48f));
                art.Quad(left + 31f, 1.5f, 13f, 0.08f, accent * 0.55f);
                art.QuadGradient(left + 30f, 1.1f, 16f, .45f, dark, metal);
                for (int wheel = 0; wheel < 4; wheel++) art.Disc(new Vector2(left + 32f + wheel * 3.8f,.85f),.36f,dark,24);
                art.Line(new Vector2(left + 31f,3.4f),new Vector2(left + 34f,5f),.055f,metal);
            }
            else if (region == 1)
            {
                // Crane silhouettes and stacked cargo make the salvage basin distinct.
                for (int i = 0; i < 3; i++)
                {
                    float x = left + 14f + i * 24f;
                    art.Line(new Vector2(x, 1f), new Vector2(x + 3f, 15f), 0.5f, metal);
                    art.Line(new Vector2(x - 5f, 15f), new Vector2(x + 12f, 15f), 0.3f, metal);
                    art.Line(new Vector2(x + 10f, 15f), new Vector2(x + 10f, 5f), 0.04f, accent * 0.4f);
                    art.Triangle(new Vector2(x - 5f, 15f), new Vector2(x + 3f, 18f), new Vector2(x + 12f, 15f), dark);
                }
                for (int i = 0; i < 18; i++)
                    art.Quad(left + 3f + i * 4.2f, 0.3f, 2.9f, 1f + (i % 3) * 0.7f, Color.Lerp(dark, new Color(0.35f, 0.22f, 0.14f), (i % 4) * 0.18f));
            }
            else if (region == 2)
            {
                art.Quad(left, -5.8f, 80f, 1.8f, new Color(0.035f, 0.28f, 0.28f, 0.8f));
                art.Quad(left, -4f, 80f, 0.06f, accent * 0.6f);
                for (int i = 0; i < 38; i++)
                {
                    float x = left + i * 2.1f;
                    art.Quad(x, -4.7f + (i % 3) * 0.12f, 0.8f, 0.035f, new Color(0.15f, 0.67f, 0.53f, 0.45f));
                    art.Line(new Vector2(x, 7f), new Vector2(x + 0.8f, 3f + i % 3), 0.075f, new Color(0.12f, 0.28f, 0.22f));
                }
            }
            else if (region == 3)
            {
                for (int i = 0; i < 17; i++)
                {
                    float x = left + 2f + i * 4.6f;
                    art.Quad(x, 0.6f, 2.4f, 4.4f, dark);
                    for (int slot = 0; slot < 8; slot++)
                    {
                        art.Quad(x + 0.2f, 1f + slot * 0.48f, 1.8f, 0.18f, metal);
                        art.Quad(x + 0.22f, 1f + slot * 0.48f, 0.12f, 0.13f, accent * (slot % 2 == 0 ? 0.7f : 0.3f));
                    }
                }
                art.Line(new Vector2(left + 7f, 14f), new Vector2(left + 73f, 14f), 0.25f, metal);
                for (int i = 0; i < 15; i++) art.Quad(left + i * 5f, 13.5f, 1.3f, 0.08f, accent * 0.8f);
            }
            else
            {
                art.Quad(382f, 4f, 13f, 25f, dark);
                art.Triangle(new Vector2(381f, 29f), new Vector2(388.5f, 42f), new Vector2(396f, 29f), metal);
                for (int i = 0; i < 7; i++) art.Quad(384f + i * 1.5f, 4f, 0.11f, 30f, new Color(accent.r, accent.g, accent.b, 0.26f));
                art.Quad(388.1f, 9f, 0.8f, 30f, new Color(0.9f, 0.3f, 0.48f, 0.17f));
                Label("THE SIGNAL WARDEN", new Vector2(388f, 14.5f), accent, 0.063f);
            }
            art.Create("District landmark / " + Regions[region].DisplayName, worldRoot, -9);
        }

        private void PopulateEncounters()
        {
            for (int region = 0; region < 5; region++)
            {
                float x = region * 80f;
                CreateWeaponPickup(new Vector2(x + 8f, 0.7f));
                CreateWeaponPickup(new Vector2(x + 32f, 0.7f));
                if (region < 4)
                {
                    CreateEnemy(region, "Avenue scout", new Vector2(x + 33f, 0.8f), region == 2 ? EnemyArchetype.SignalOrb : EnemyArchetype.Skitter);
                    CreateEnemy(region, "Viaduct guardian", new Vector2(x + 67f, 0.8f), region == 1 ? EnemyArchetype.Brute : EnemyArchetype.Sentinel);
                    CreateEnemy(region, "Relay sentinel", new Vector2(x + 46.5f, 9.8f), region == 0 ? EnemyArchetype.Skitter : EnemyArchetype.Sentinel);
                    CreateEnemy(region, "Rooftop patrol", new Vector2(x + 60f, 6.8f), EnemyArchetype.SignalOrb);
                    CreateEnemy(region, "Archive guardian", new Vector2(x + 39f, -5.2f), region == 1 ? EnemyArchetype.Brute : EnemyArchetype.Skitter);
                    CreateWeaponPickup(new Vector2(x + 43f, -5.3f));
                    CreateWeaponPickup(new Vector2(x + 53.5f, 12.7f));
                    CreateWeaponPickup(new Vector2(x + 42f, 9.7f));
                }
                else
                {
                    CreateEnemy(region, "Spire approach sentinel", new Vector2(344f, 0.8f), EnemyArchetype.Sentinel);
                    CreateEnemy(region, "Spire approach brute", new Vector2(354f, 0.8f), EnemyArchetype.Brute);
                    CreateWeaponPickup(new Vector2(379.5f, 8.7f));
                    CreateWeaponPickup(new Vector2(396f, 8.7f));
                }
            }
        }

        private void BuildRecoveryPads()
        {
            for (int i = 0; i < 4; i++)
            {
                foreach (float offset in new[] { 26f, 56f })
                {
                    Vector2 position = new Vector2(i * 80f + offset, -2.88f);
                    GameObject pad = new GameObject("Service lift - safe return to avenue");
                    pad.transform.SetParent(worldRoot, false);
                    pad.transform.position = position;
                    BoxCollider2D trigger = pad.AddComponent<BoxCollider2D>();
                    trigger.size = new Vector2(2f, 0.2f);
                    trigger.isTrigger = true;
                    pad.AddComponent<JumpPad>().Configure(20f, 0.55f, 0.4f);
                    SpriteRenderer visual = new GameObject("Lift chevrons").AddComponent<SpriteRenderer>();
                    visual.transform.SetParent(pad.transform, false);
                    visual.sprite = PixelArtLibrary.GetIndustrialTile(53);
                    visual.color = Regions[i].Accent;
                    visual.sortingOrder = 5;
                    visual.transform.localScale = new Vector3(2f, 0.2f, 1f);
                    Label("LIFT  ^", position + new Vector2(0f, 1f), Regions[i].Accent, 0.035f);
                }
            }
        }

        private void BuildHazards()
        {
            for (int region = 0; region < 4; region++)
            {
                float x = region * 80f;
                CreateHazard("Exposed conduit", new Rect(x + 48f, -6f, 1.7f, 0.25f), region);
                CreateHazard("Optional rooftop corruption", new Rect(x + 73.5f, 3f, 1f, 0.2f), region);
            }
            GameObject reset = new GameObject("Void recovery boundary");
            reset.transform.SetParent(worldRoot, false);
            reset.transform.position = new Vector2(200f, -11f);
            BoxCollider2D collider = reset.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(450f, 3f);
            collider.isTrigger = true;
            reset.AddComponent<Hazard>().Configure("Void signal loss", false);
        }

        private void CreateHazard(string title, Rect rect, int region)
        {
            GameObject go = new GameObject(title);
            go.transform.SetParent(worldRoot, false);
            go.transform.position = rect.center;
            BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
            collider.size = rect.size;
            collider.isTrigger = true;
            go.AddComponent<Hazard>().Configure(title, true);
            OpenWorldMeshBuilder visual = new OpenWorldMeshBuilder();
            visual.Quad(rect.x, rect.y, rect.width, 0.05f, new Color(1f, 0.13f, 0.25f));
            for (float x = rect.x; x < rect.xMax; x += 0.28f)
                visual.Triangle(new Vector2(x, rect.y), new Vector2(x + 0.12f, rect.yMax), new Vector2(x + 0.24f, rect.y), new Color(1f, 0.22f, 0.31f));
            visual.Create(title + " danger silhouette", worldRoot, 6);
        }

        private PlayerController CreatePlayer(Vector2 position)
        {
            GameObject player = new GameObject("Player - Signal Operator");
            player.transform.SetParent(worldRoot, false);
            player.transform.position = position;
            Rigidbody2D body = player.AddComponent<Rigidbody2D>();
            body.gravityScale = 3.2f;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            BoxCollider2D collider = player.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.78f, 1.18f);
            collider.sharedMaterial = contactMaterial;
            PlayerController controller = player.AddComponent<PlayerController>();
            controller.SetGroundLayers(1 << GroundLayer);
            player.AddComponent<OperatorLoadout>();
            OperatorRig.Create(controller);
            player.AddComponent<PlayerWeaponController>();
            player.AddComponent<DeveloperSession>();
            player.AddComponent<PlayerPhaseTrailFx>();
            return controller;
        }

        private void CreateEnemy(int region, string label, Vector2 position, EnemyArchetype archetype)
        {
            GameObject enemy = new GameObject(Regions[region].Id + " / " + label);
            enemy.transform.SetParent(enemyRoot, false);
            enemy.transform.position = position;
            Transform visual = EnemyVisualFactory.Create(enemy.transform, archetype);
            Rigidbody2D body = enemy.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.constraints = RigidbodyConstraints2D.FreezeRotation;
            EnemyVisualFactory.ConfigureCollider(enemy.AddComponent<BoxCollider2D>(), archetype);
            enemy.AddComponent<EnemyHealth>();
            enemy.AddComponent<RushEnemyController>().Configure(Player, visual, archetype);
            enemy.AddComponent<OpenWorldEncounterActivator>().Configure(Player.transform, 23f);
        }

        private void CreateWeaponPickup(Vector2 position)
        {
            GameObject pickup = new GameObject("Core energy resupply");
            pickup.transform.SetParent(worldRoot, false);
            pickup.transform.position = position;
            CircleCollider2D trigger = pickup.AddComponent<CircleCollider2D>();
            trigger.radius = 0.48f;
            trigger.isTrigger = true;
            var cache=pickup.AddComponent<WeaponPickup>();
            cache.Configure(15f);cache.UseSupplyCacheVisual();
        }

        private void ConfigureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                GameObject go = new GameObject("Main Camera");
                go.tag = "MainCamera";
                camera = go.AddComponent<Camera>();
                go.AddComponent<AudioListener>();
            }
            camera.orthographic = true;
            camera.orthographicSize = 6f;
            camera.transform.position = new Vector3(10.7f, 2f, -10f);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.027f, 0.055f, 0.09f);
            camera.farClipPlane = 100f;
            CameraFollow2D follow = camera.GetComponent<CameraFollow2D>() ?? camera.gameObject.AddComponent<CameraFollow2D>();
            follow.Configure(Player.transform, new Vector3(1.6f, 1.35f, -10f), 6f, new Vector2(10f, -3.5f), new Vector2(390f, 17f));
            // Smooth camera suits the dimensional heroine and layered scenery. Classic stages retain pixel snapping.
            PixelSnapCamera snap = camera.GetComponent<PixelSnapCamera>();
            if (snap != null) snap.enabled = false;
        }

        private void PaintRect(Tilemap map, Rect rect, int region, bool solid)
        {
            int xMin = Mathf.RoundToInt(rect.xMin / CellSize);
            int xMax = Mathf.RoundToInt(rect.xMax / CellSize);
            int yMin = Mathf.RoundToInt(rect.yMin / CellSize);
            int yMax = Mathf.RoundToInt(rect.yMax / CellSize);
            Color tint = Color.Lerp(new Color(0.34f, 0.42f, 0.49f), Regions[region].Accent, 0.13f);
            for (int x = xMin; x < xMax; x++)
            for (int y = yMin; y < yMax; y++)
            {
                int role = y == yMax - 1 ? 1 : 7 + Hash(x, y, region) % 3;
                if (y == yMax - 1 && x == xMin) role = 0;
                if (y == yMax - 1 && x == xMax - 1) role = 2;
                TileBase tile = Structural(role, y == yMax - 1 ? 1 : region == 1 ? 17 : 0);
                Put(map, x, y, tile, tint);
            }
        }

        private TileBase Structural(int role, int fallback)
        {
            return structuralTiles != null && role < structuralTiles.Length ? structuralTiles[role] : Industrial(fallback);
        }

        private Tile Industrial(int index)
        {
            if (industrialTiles.TryGetValue(index, out Tile tile)) return tile;
            tile = ScriptableObject.CreateInstance<Tile>();
            tile.name = "CC0 Kenney industrial / " + index;
            tile.sprite = PixelArtLibrary.GetIndustrialTile(index);
            tile.transform = Matrix4x4.Scale(new Vector3(CellSize, CellSize, 1f));
            tile.colliderType = Tile.ColliderType.None;
            tile.flags = TileFlags.None;
            industrialTiles[index] = tile;
            ownedAssets.Add(tile);
            return tile;
        }

        private static void Put(Tilemap map, int x, int y, TileBase tile, Color color)
        {
            Vector3Int cell = new Vector3Int(x, y, 0);
            map.SetTile(cell, tile);
            map.SetTileFlags(cell, TileFlags.None);
            map.SetColor(cell, QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color);
        }

        private static Tilemap Map(Transform parent, string name, int sorting)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Tilemap map = go.AddComponent<Tilemap>();
            TilemapRenderer renderer = go.AddComponent<TilemapRenderer>();
            renderer.sortingOrder = sorting;
            renderer.mode = TilemapRenderer.Mode.Chunk;
            map.tileAnchor = new Vector3(0.5f, 0.5f, 0f);
            return map;
        }

        private void Label(string text, Vector2 position, Color color, float size)
        {
            GameObject label = new GameObject(text);
            label.transform.SetParent(worldRoot, false);
            label.transform.position = position;
            TextMesh mesh = label.AddComponent<TextMesh>();
            if (signageFont == null) signageFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mesh.font = signageFont;
            mesh.text = text;
            mesh.fontSize = 64;
            mesh.characterSize = size;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = color;
            MeshRenderer renderer = mesh.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = signageFont.material;
            renderer.sortingOrder = -3;
        }

        private T Ensure<T>() where T : Component => GetComponent<T>() ?? gameObject.AddComponent<T>();
        private static int GroundLayer => Mathf.Max(0, LayerMask.NameToLayer("Ground"));
        private static int Hash(int a, int b, int c) => (int)((uint)(a * 73856093 ^ b * 19349663 ^ c * 83492791) & 0x7fffffff);
        private static Transform Container(string name, Transform parent)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private void OnDestroy()
        {
            foreach (Object asset in ownedAssets) if (asset != null) Destroy(asset);
        }
    }
}
