using System.Collections.Generic;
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
        private readonly List<Object> ownedAssets = new List<Object>();
        private Transform worldRoot;
        private Transform enemyRoot;
        private PhysicsMaterial2D contactMaterial;
        private Font signageFont;
        private readonly Tile[] deck = new Tile[6];
        private readonly Tilemap[] structure = new Tilemap[5];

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
            BuildTilemaps();
            platforms.AddRange(CreatePlatformLayout());
            foreach (OpenWorldPlatform platform in platforms) BuildPlatform(platform);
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
            Grid grid = Container("City decks - 16 pixels per half unit", worldRoot).gameObject.AddComponent<Grid>();
            grid.cellSize = new Vector3(CellSize, CellSize, 1f);
            Sprite[] sprites = CitySprites.Load("deck", deck.Length, 16f / CellSize);
            for (int i = 0; i < deck.Length; i++)
            {
                var tile = ScriptableObject.CreateInstance<Tile>();
                tile.sprite = sprites[i];
                tile.colliderType = Tile.ColliderType.None;
                deck[i] = tile;
                ownedAssets.Add(tile);
            }
            for (int i = 0; i < Regions.Length; i++)
            {
                Transform root = Container(Regions[i].DisplayName, grid.transform);
                structure[i] = Map(root, "Collision matched terrain", 2);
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
            Rect bounds = spec.Bounds;
            int top = Mathf.RoundToInt(bounds.yMax / CellSize) - 1;
            int start = Mathf.RoundToInt(bounds.xMin / CellSize);
            for (int x = start; x < Mathf.RoundToInt(bounds.xMax / CellSize); x++)
            for (int y = Mathf.RoundToInt(bounds.yMin / CellSize); y <= top; y++)
            {
                int role = y == top ? (x - start) % 4 : 4 + Hash(x, y, spec.Region) % 2;
                structure[spec.Region].SetTile(new Vector3Int(x, y, 0), deck[role]);
            }
        }

        private void PaintWorldDetail()
        {
            for (int i = 0; i < Regions.Length; i++)
            {
                structure[i].CompressBounds();
                if (i == Regions.Length - 1) continue;
                float left = Regions[i].Bounds.xMin;
                Label("RELAY UPLINK", new Vector2(left + 44f, 11f), Color.white, .047f);
                Label("ARCHIVE  /  SERVICE TUNNELS", new Vector2(left + 42f, -3.9f), Color.white, .032f);
                Label("ASCEND  >", new Vector2(left + 13.5f, .7f), Color.white, .035f);
                Label("NEXT DISTRICT  >", new Vector2(left + 76f, 1.5f), Color.white, .035f);
            }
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
            var guard = enemy.AddComponent<RushEnemyController>();
            guard.Configure(Player, visual, archetype);
            guard.UseCityFrames();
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
            // The skyline snaps independently so the player and aiming remain smooth.
            PixelSnapCamera snap = camera.GetComponent<PixelSnapCamera>();
            if (snap != null) snap.enabled = false;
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
