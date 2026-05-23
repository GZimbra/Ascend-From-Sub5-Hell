using System.Collections.Generic;
using System.Linq;
using Sub5Hell.Boss;
using Sub5Hell.Enemy;
using Sub5Hell.Items;
using Sub5Hell.Player;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace Sub5Hell.Dungeon
{
    /// <summary>
    /// Attach to an empty GameObject named "DungeonGenerator" in GameScene.
    /// Generates BSP rooms, corridors, Tilemaps, fog, lights, enemies, items and boss-room lock.
    /// </summary>
    public sealed class DungeonGenerator : MonoBehaviour
    {
        private const int ForegroundOrder = 35;
        private const int PickupOrder = 18;
        private const int EntityOrder = 20;
        private const int BossOrder = 22;

        private enum TileKind
        {
            Empty,
            Floor,
            Wall,
            WallTop,
            Puddle
        }

        [Header("Tilemaps")]
        [SerializeField] private Tilemap floorTilemap;
        [SerializeField] private Tilemap wallTilemap;
        [SerializeField] private Tilemap puddleTilemap;
        [SerializeField] private TileBase floorTile;
        [SerializeField] private TileBase wallTile;
        [SerializeField] private TileBase wallTopTile;
        [SerializeField] private TileBase puddleTile;

        [Header("Generation")]
        [SerializeField] private int mapWidth = 112;
        [SerializeField] private int mapHeight = 82;
        [SerializeField] private int minRooms = 8;
        [SerializeField] private int maxRooms = 10;
        [SerializeField] private Vector2Int minRoomSize = new(8, 8);
        [SerializeField] private Vector2Int maxRoomSize = new(14, 12);
        [SerializeField, Range(0f, 1f)] private float puddleChance = 0.15f;
        [SerializeField] private int corridorWidth = 5;
        [SerializeField] private bool useMapArtBackdrop;
        [SerializeField] private float mapArtScaleMultiplier = 1.18f;
        [SerializeField] private float mapBoundaryPadding = 1.2f;

        [Header("Prefabs")]
        [SerializeField] private Transform player;
        [SerializeField] private GameObject enemyPrefab;
        [SerializeField] private GameObject[] enemyPrefabs = new GameObject[0];
        [SerializeField] private ItemPickup icePickupPrefab;
        [SerializeField] private ItemPickup gwashaPickupPrefab;
        [SerializeField] private ItemPickup coconutPickupPrefab;
        [SerializeField] private JamesSaphire bossPrefab;
        [SerializeField] private GameObject fogOverlayPrefab;
        [SerializeField] private GameObject bossDoorPrefab;
        [SerializeField] private GameObject pipePrefab;
        [SerializeField] private GameObject hangingBulbPrefab;
        [SerializeField] private GameObject floorCrackPrefab;
        [SerializeField] private GameObject debrisPrefab;
        [SerializeField] private GameObject concretePillarPrefab;
        [SerializeField] private GameObject wallStainPrefab;
        [SerializeField] private GameObject entranceMarkerPrefab;
        [SerializeField] private GameObject savePointPrefab;
        [SerializeField] private GameObject stairsDownPrefab;
        [SerializeField] private GameObject stairsUpPrefab;
        [SerializeField] private GameObject chestPrefab;
        [SerializeField] private GameObject altarPrefab;
        [SerializeField] private GameObject lockedDoorMarkerPrefab;
        [SerializeField] private GameObject unlockedDoorMarkerPrefab;
        [SerializeField] private GameObject blockedDoorMarkerPrefab;
        [SerializeField] private GameObject secretPassagePrefab;
        [SerializeField] private GameObject bookshelfPrefab;
        [SerializeField] private GameObject tortureRackPrefab;

        [Header("Enemies")]
        [SerializeField] private int maxEnemies = 32;
        [SerializeField] private Vector2Int enemiesPerRoomRange = new(2, 4);
        [SerializeField] private Vector2Int forcedEnemiesPerRoomRange = new(4, 6);

        [Header("Lighting")]
        [SerializeField] private Light2D globalLight;
        [SerializeField] private Color roomLightColor = new(1f, 0.74f, 0.34f);
        [SerializeField] private float roomLightRadiusMin = 7.2f;
        [SerializeField] private float roomLightRadiusMax = 9.2f;

        [Header("Cave Fog")]
        [SerializeField] private bool usePlayerFog = true;
        [SerializeField] private float playerFogRevealRadius = 3.2f;
        [SerializeField] private float playerFogFeatherRadius = 2.4f;

        [Header("Basement Dressing")]
        [SerializeField] private bool spawnScenarioDecorations;
        [SerializeField] private int cracksPerRoomMin;
        [SerializeField] private int cracksPerRoomMax;
        [SerializeField] private int debrisPerRoomMin;
        [SerializeField] private int debrisPerRoomMax;
        [SerializeField] private int pipesPerRoomMin;
        [SerializeField] private int pipesPerRoomMax;

        private readonly List<RoomData> rooms = new();
        private readonly HashSet<Vector2Int> floorPositions = new();
        private readonly HashSet<Vector2Int> wallPositions = new();
        private readonly List<Vector2Int> corridorDoorCandidates = new();
        private readonly List<Vector2Int> corridorPositions = new();
        private TileKind[,] tiles;
        private RoomData startRoom;
        private RoomData bossRoom;
        private JamesSaphire activeBoss;
        private Sprite ritualCircleSprite;
        private Sprite bonePileSprite;
        private Sprite spikeTrapSprite;
        private Sprite floorGrateSprite;
        private Sprite torchSprite;
        private Sprite chainSprite;
        private Sprite bloodMarkSprite;
        private Sprite crackedMirrorSprite;
        private Sprite beautyMaskSprite;
        private Sprite syringeSprite;
        private Sprite jawDiagramSprite;
        private Sprite perfectSmilePosterSprite;
        private Sprite skinJarSprite;
        private Sprite brickInsetSprite;
        private Sprite warningSignSprite;
        private Sprite portraitSprite;
        private Sprite candleShelfSprite;
        private Sprite laboratoryTableSprite;
        private Sprite surgicalChairSprite;
        private Sprite hangingToolsSprite;
        private Sprite lockedCabinetSprite;
        private Sprite crackedFrameSprite;
        private Sprite bloodCandleClusterSprite;
        private Sprite crackedFloorPlateSprite;
        private Sprite wallTrimSprite;
        private Sprite vanityLightSprite;
        private Sprite clinicCurtainSprite;
        private Sprite faceMoldRackSprite;
        private Sprite runtimeFloorTileSprite;
        private Sprite runtimeWallTileSprite;
        private Sprite runtimeWallTopTileSprite;
        private Sprite runtimePuddleTileSprite;

        public IReadOnlyList<RoomData> Rooms => rooms;
        public RoomData BossRoom => bossRoom;

        private void Start()
        {
            Generate();
        }

        /// <summary>
        /// Clears and regenerates the complete dungeon layout.
        /// </summary>
        public void Generate()
        {
            Clear();
            tiles = new TileKind[mapWidth, mapHeight];
            BuildRooms();
            ClassifyRooms();
            CarveRooms();
            ConnectRooms();
            BuildWalls();
            ConfigureWallCollision();
            PaintTiles();
            SpawnRuntimeObjects();
        }

        /// <summary>
        /// Marks the room containing worldPosition as explored and removes its fog overlay.
        /// </summary>
        public void RevealRoomAt(Vector3 worldPosition)
        {
            foreach (RoomData room in rooms)
            {
                if (!room.Explored && room.ContainsWorld(worldPosition))
                {
                    RevealRoom(room);
                    break;
                }
            }
        }

        private void Clear()
        {
            floorTilemap?.ClearAllTiles();
            wallTilemap?.ClearAllTiles();
            puddleTilemap?.ClearAllTiles();
            rooms.Clear();
            floorPositions.Clear();
            wallPositions.Clear();
            corridorDoorCandidates.Clear();
            corridorPositions.Clear();

            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Destroy(transform.GetChild(i).gameObject);
            }
        }

        private void BuildRooms()
        {
            rooms.Add(new RoomData(new RectInt(48, 2, 16, 8)));    // 01 escada/entrada sul
            rooms.Add(new RoomData(new RectInt(4, 16, 29, 15)));   // 02 banheiros e espelhos/item
            rooms.Add(new RoomData(new RectInt(78, 17, 30, 17)));  // 03 galeria de padroes/item
            rooms.Add(new RoomData(new RectInt(38, 29, 36, 22)));  // 04 salao ritual central
            rooms.Add(new RoomData(new RectInt(7, 43, 25, 15)));   // 05 estudo mentalidade
            rooms.Add(new RoomData(new RectInt(4, 62, 29, 16)));   // 06 sala disciplina/gym/item
            rooms.Add(new RoomData(new RectInt(39, 65, 34, 13)));  // 07 sala do espelho/boss
            rooms.Add(new RoomData(new RectInt(79, 62, 29, 16)));  // 08 molde seu rosto/item
            rooms.Add(new RoomData(new RectInt(80, 43, 28, 15)));  // 09 quimica da atracao
            rooms.Add(new RoomData(new RectInt(34, 50, 8, 14)));   // 10 corredor cranio oeste
        }

        private bool TrySplit(RectInt rect, out RectInt a, out RectInt b)
        {
            bool splitVertical = rect.width > rect.height;
            if (rect.width > rect.height * 1.25f)
            {
                splitVertical = true;
            }
            else if (rect.height > rect.width * 1.25f)
            {
                splitVertical = false;
            }

            if (splitVertical)
            {
                if (rect.width < maxRoomSize.x * 2)
                {
                    a = b = rect;
                    return false;
                }

                int split = Random.Range(minRoomSize.x + 2, rect.width - minRoomSize.x - 2);
                a = new RectInt(rect.x, rect.y, split, rect.height);
                b = new RectInt(rect.x + split, rect.y, rect.width - split, rect.height);
                return true;
            }

            if (rect.height < maxRoomSize.y * 2)
            {
                a = b = rect;
                return false;
            }

            int ySplit = Random.Range(minRoomSize.y + 2, rect.height - minRoomSize.y - 2);
            a = new RectInt(rect.x, rect.y, rect.width, ySplit);
            b = new RectInt(rect.x, rect.y + ySplit, rect.width, rect.height - ySplit);
            return true;
        }

        private bool CanContainRoom(RectInt rect)
        {
            return rect.width >= minRoomSize.x + 2 && rect.height >= minRoomSize.y + 2;
        }

        private void EnsureMinimumRooms()
        {
            int attempts = 0;
            while (rooms.Count < minRooms && attempts++ < 512)
            {
                int width = Random.Range(minRoomSize.x, maxRoomSize.x + 1);
                int height = Random.Range(minRoomSize.y, maxRoomSize.y + 1);
                int x = Random.Range(4, mapWidth - width - 4);
                int y = Random.Range(4, mapHeight - height - 4);
                RectInt candidate = new(x, y, width, height);
                bool overlaps = rooms.Any(room => OverlapsWithPadding(room.Bounds, candidate, 4));
                if (!overlaps)
                {
                    rooms.Add(new RoomData(candidate));
                }
            }
        }

        private static bool OverlapsWithPadding(RectInt a, RectInt b, int padding)
        {
            RectInt expanded = new(a.xMin - padding, a.yMin - padding, a.width + padding * 2, a.height + padding * 2);
            return expanded.Overlaps(b);
        }

        private void ClassifyRooms()
        {
            startRoom = rooms[0];
            bossRoom = rooms[6];
            startRoom.Kind = RoomData.RoomKind.Start;
            bossRoom.Kind = RoomData.RoomKind.Boss;

            rooms[1].Kind = RoomData.RoomKind.Item;
            rooms[5].Kind = RoomData.RoomKind.Item;
            rooms[7].Kind = RoomData.RoomKind.Item;
        }

        private void CarveRooms()
        {
            foreach (RoomData room in rooms)
            {
                for (int x = room.Bounds.xMin; x < room.Bounds.xMax; x++)
                {
                    for (int y = room.Bounds.yMin; y < room.Bounds.yMax; y++)
                    {
                        SetFloor(new Vector2Int(x, y), Random.value < puddleChance);
                    }
                }
            }
        }

        private void ConnectRooms()
        {
            Vector2Int centerJunction = rooms[3].Center;
            Vector2Int southHall = new(56, 16);
            Vector2Int westLowerHall = new(33, 22);
            Vector2Int eastLowerHall = new(78, 25);
            Vector2Int westMidHall = new(34, 51);
            Vector2Int eastMidHall = new(78, 51);
            Vector2Int westUpperHall = new(34, 70);
            Vector2Int eastUpperHall = new(78, 70);
            Vector2Int northHall = new(56, 62);

            ConnectPolyline(rooms[0].Center, southHall, centerJunction);
            ConnectPolyline(southHall, westLowerHall, rooms[1].Center);
            ConnectPolyline(southHall, eastLowerHall, rooms[2].Center);

            ConnectPolyline(centerJunction, westMidHall, rooms[4].Center);
            ConnectPolyline(rooms[4].Center, rooms[1].Center);
            ConnectPolyline(westMidHall, rooms[9].Center, westUpperHall, rooms[5].Center);

            ConnectPolyline(centerJunction, eastMidHall, rooms[8].Center);
            ConnectPolyline(rooms[8].Center, rooms[2].Center);
            ConnectPolyline(eastMidHall, eastUpperHall, rooms[7].Center);

            ConnectPolyline(centerJunction, northHall, rooms[6].Center);
            ConnectPolyline(westUpperHall, northHall);
            ConnectPolyline(eastUpperHall, northHall);
        }

        private void ConnectPolyline(params Vector2Int[] points)
        {
            for (int i = 0; i < points.Length - 1; i++)
            {
                ConnectDesignedRooms(points[i], points[i + 1]);
            }
        }

        private void ConnectDesignedRooms(Vector2Int from, Vector2Int to)
        {
            Vector2Int corner = Mathf.Abs(from.x - to.x) > Mathf.Abs(from.y - to.y)
                ? new Vector2Int(to.x, from.y)
                : new Vector2Int(from.x, to.y);
            CarveCorridor(from, corner);
            CarveCorridor(corner, to);
        }

        private void CarveCorridorPair(Vector2Int from, Vector2Int to)
        {
            Vector2Int corner = Random.value > 0.5f ? new Vector2Int(to.x, from.y) : new Vector2Int(from.x, to.y);
            if (Random.value > 0.65f)
            {
                corner += new Vector2Int(Random.Range(-3, 4), Random.Range(-3, 4));
            }

            CarveCorridor(from, corner);
            CarveCorridor(corner, to);
        }

        private void CarveCorridor(Vector2Int from, Vector2Int to)
        {
            Vector2Int current = from;
            while (current.x != to.x)
            {
                current.x += current.x < to.x ? 1 : -1;
                CarveCorridorStamp(current);
            }

            while (current.y != to.y)
            {
                current.y += current.y < to.y ? 1 : -1;
                CarveCorridorStamp(current);
            }
        }

        private void CarveCorridorStamp(Vector2Int center)
        {
            int start = -corridorWidth / 2;
            int end = start + corridorWidth;
            for (int x = start; x < end; x++)
            {
                for (int y = start; y < end; y++)
                {
                    Vector2Int pos = center + new Vector2Int(x, y);
                    SetFloor(pos, Random.value < puddleChance * 0.6f);
                    corridorDoorCandidates.Add(pos);
                    corridorPositions.Add(pos);
                }
            }
        }

        private void SetFloor(Vector2Int pos, bool puddle)
        {
            if (!InBounds(pos))
            {
                return;
            }

            tiles[pos.x, pos.y] = puddle ? TileKind.Puddle : TileKind.Floor;
            floorPositions.Add(pos);
        }

        private void BuildWalls()
        {
            foreach (Vector2Int floor in floorPositions)
            {
                for (int x = -1; x <= 1; x++)
                {
                    for (int y = -1; y <= 1; y++)
                    {
                        Vector2Int pos = floor + new Vector2Int(x, y);
                        if (!InBounds(pos) || floorPositions.Contains(pos))
                        {
                            continue;
                        }

                        tiles[pos.x, pos.y] = y > 0 ? TileKind.WallTop : TileKind.Wall;
                        wallPositions.Add(pos);
                    }
                }
            }
        }

        private void PaintTiles()
        {
            EnsureRuntimeTiles();
            ConfigureMapVisualLayers();

            foreach (Vector2Int floor in floorPositions)
            {
                floorTilemap?.SetTile((Vector3Int)floor, floorTile);
                if (tiles[floor.x, floor.y] == TileKind.Puddle)
                {
                    puddleTilemap?.SetTile((Vector3Int)floor, puddleTile);
                }
            }

            foreach (Vector2Int wall in wallPositions)
            {
                wallTilemap?.SetTile((Vector3Int)wall, tiles[wall.x, wall.y] == TileKind.WallTop ? wallTopTile : wallTile);
            }

            if (useMapArtBackdrop)
            {
                SpawnMapArtBackdrop();
            }
        }

        private void EnsureRuntimeTiles()
        {
            floorTile ??= CreateRuntimeTile(GetRuntimeFloorTileSprite());
            wallTile ??= CreateRuntimeTile(GetRuntimeWallTileSprite(false));
            wallTopTile ??= CreateRuntimeTile(GetRuntimeWallTileSprite(true));
            puddleTile ??= CreateRuntimeTile(GetRuntimePuddleTileSprite());
        }

        private static TileBase CreateRuntimeTile(Sprite sprite)
        {
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.color = Color.white;
            tile.hideFlags = HideFlags.HideAndDontSave;
            return tile;
        }

        private void ConfigureMapVisualLayers()
        {
            float alpha = useMapArtBackdrop ? 0f : 1f;
            ConfigureTilemapLayer(floorTilemap, -4, new Color(0.46f, 0.38f, 0.27f, alpha));
            ConfigureTilemapLayer(puddleTilemap, -3, new Color(0.42f, 0.05f, 0.035f, alpha));
            ConfigureTilemapLayer(wallTilemap, -2, new Color(0.58f, 0.50f, 0.39f, alpha));
        }

        private static void ConfigureTilemapLayer(Tilemap tilemap, int sortingOrder, Color color)
        {
            if (tilemap == null)
            {
                return;
            }

            tilemap.color = color;
            TilemapRenderer renderer = tilemap.GetComponent<TilemapRenderer>();
            if (renderer != null)
            {
                renderer.sortingOrder = sortingOrder;
            }
        }

        private void SpawnMapArtBackdrop()
        {
            Sprite mapSprite = Resources.Load<Sprite>("Sprites/sprite_map") ?? Resources.Load<Sprite>("Sprites/mapapng_game");
            if (mapSprite == null)
            {
                return;
            }

            GameObject backdrop = new("MapArtBackdrop");
            backdrop.transform.SetParent(transform);
            backdrop.transform.position = new Vector3(mapWidth * 0.5f, mapHeight * 0.5f, 0f);
            SpriteRenderer renderer = backdrop.AddComponent<SpriteRenderer>();
            renderer.sprite = mapSprite;
            renderer.sortingOrder = -5;
            renderer.color = Color.white;

            Vector2 spriteSize = renderer.bounds.size;
            if (spriteSize.x <= 0f || spriteSize.y <= 0f)
            {
                return;
            }

            float scale = Mathf.Max(mapWidth / spriteSize.x, mapHeight / spriteSize.y) * Mathf.Max(1f, mapArtScaleMultiplier);
            backdrop.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void ConfigureWallCollision()
        {
            if (wallTilemap == null)
            {
                return;
            }

            GameObject wallObject = wallTilemap.gameObject;
            Rigidbody2D body = wallObject.GetComponent<Rigidbody2D>() ?? wallObject.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            body.simulated = true;
            TilemapCollider2D tilemapCollider = wallObject.GetComponent<TilemapCollider2D>() ?? wallObject.AddComponent<TilemapCollider2D>();
            CompositeCollider2D composite = wallObject.GetComponent<CompositeCollider2D>() ?? wallObject.AddComponent<CompositeCollider2D>();
            tilemapCollider.isTrigger = false;
            tilemapCollider.usedByComposite = true;
            composite.isTrigger = false;
            composite.geometryType = CompositeCollider2D.GeometryType.Polygons;
        }

        private void SpawnRuntimeObjects()
        {
            if (globalLight != null)
            {
                globalLight.lightType = Light2D.LightType.Global;
                globalLight.intensity = 0.55f;
            }

            SpawnPlayer();
            CreatePlayerFog();
            if (spawnScenarioDecorations && !useMapArtBackdrop)
            {
                SpawnBasementDressing();
                SpawnDungeonCrawlerSetPieces();
                SpawnDesignedMapLandmarks();
                SpawnPhysicalMapScenario();
                SpawnSpriteMapReferenceDressing();
            }

            SpawnMapBoundaryColliders();
            SpawnRoomLightsAndFog();
            SpawnItems();
            if (!useMapArtBackdrop)
            {
                SpawnLooksmaxxingHorrorSetPieces();
            }
            SpawnBossAndDoor();
            SpawnEnemies();
        }

        private void SpawnPlayer()
        {
            if (player != null && startRoom != null)
            {
                player.position = (Vector2)startRoom.Center;
                SetSpriteOrder(player.gameObject, EntityOrder);
                RevealRoom(startRoom);
            }
        }

        private void SpawnBasementDressing()
        {
            foreach (RoomData room in rooms)
            {
                SpawnRoomDressing(room);
            }
        }

        private void SpawnRoomDressing(RoomData room)
        {
            Color theme = RoomThemeColor(room);
            int extraWear = room.Kind == RoomData.RoomKind.Boss ? 2 : room.Kind == RoomData.RoomKind.Item ? 1 : 0;
            SpawnPrefabInRoom(room, debrisPrefab, Random.Range(debrisPerRoomMin, debrisPerRoomMax + 1) + extraWear, 0.28f, 3f, false, theme);
            SpawnPrefabInRoom(room, wallStainPrefab, Random.Range(2, 5) + extraWear, 0.35f, 4f, true, theme);
            SpawnRoomThemeDressing(room, theme);

            if (hangingBulbPrefab != null)
            {
                int bulbCount = room.Kind == RoomData.RoomKind.Boss ? 3 : Random.Range(1, 3);
                for (int i = 0; i < bulbCount; i++)
                {
                    Vector2 position = RandomFloorPosition(room, 2.4f);
                    GameObject bulb = Instantiate(hangingBulbPrefab, position, Quaternion.identity, transform);
                    bulb.name = $"BareBulb_{room.Kind}_{i}";
                    ApplyRuntimePropVariation(bulb, theme, 0.15f, true);
                }
            }

            if (concretePillarPrefab != null && room.Bounds.width >= 10 && room.Bounds.height >= 9)
            {
                int pillarCount = room.Kind == RoomData.RoomKind.Start ? 1 : Random.Range(1, 3);
                for (int i = 0; i < pillarCount; i++)
                {
                    Vector2 position = RandomEdgeFloorPosition(room);
                    GameObject pillar = Instantiate(concretePillarPrefab, position, Quaternion.identity, transform);
                    pillar.name = $"ConcretePillar_{room.Kind}_{i}";
                    ApplyRuntimePropVariation(pillar, theme, 0.12f, false);
                }
            }
        }

        private void SpawnPrefabInRoom(RoomData room, GameObject prefab, int count, float scaleVariance, float centerClearance, bool edgeBiased, Color tint)
        {
            if (prefab == null)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                Vector2 position = edgeBiased ? RandomEdgeFloorPosition(room) : RandomFloorPosition(room, centerClearance);
                GameObject instance = Instantiate(prefab, position, Quaternion.Euler(0f, 0f, Random.Range(0f, 360f)), transform);
                float scale = Random.Range(1f - scaleVariance, 1f + scaleVariance);
                instance.transform.localScale = new Vector3(scale * Random.Range(0.85f, 1.18f), scale * Random.Range(0.85f, 1.18f), 1f);
                ApplyRuntimePropVariation(instance, tint, 0.18f, true);
            }
        }

        private void SpawnPipeAlongRoomWall(RoomData room, Color tint)
        {
            if (pipePrefab == null)
            {
                return;
            }

            bool horizontal = Random.value > 0.45f;
            float x = horizontal
                ? Random.Range(room.Bounds.xMin + 2f, room.Bounds.xMax - 2f)
                : (Random.value > 0.5f ? room.Bounds.xMin + 0.55f : room.Bounds.xMax - 0.55f);
            float y = horizontal
                ? (Random.value > 0.5f ? room.Bounds.yMin + 0.55f : room.Bounds.yMax - 0.55f)
                : Random.Range(room.Bounds.yMin + 2f, room.Bounds.yMax - 2f);

            Quaternion rotation = horizontal ? Quaternion.identity : Quaternion.Euler(0f, 0f, 90f);
            GameObject pipe = Instantiate(pipePrefab, new Vector2(x, y), rotation, transform);
            pipe.name = $"ExposedPipe_{room.Kind}";
            float length = Random.Range(1.2f, 2.4f);
            float thickness = Random.Range(0.78f, 1.18f);
            pipe.transform.localScale = horizontal ? new Vector3(length, thickness, 1f) : new Vector3(length, thickness, 1f);
            ApplyRuntimePropVariation(pipe, tint, 0.12f, false);
        }

        private void SpawnCorridorPipes()
        {
            if (pipePrefab == null || corridorDoorCandidates.Count == 0)
            {
                return;
            }

            int count = Mathf.Clamp(corridorDoorCandidates.Count / 18, 6, 18);
            for (int i = 0; i < count; i++)
            {
                Vector2Int tile = corridorDoorCandidates[Random.Range(0, corridorDoorCandidates.Count)];
                bool horizontal = Random.value > 0.5f;
                Quaternion rotation = horizontal ? Quaternion.identity : Quaternion.Euler(0f, 0f, 90f);
                GameObject pipe = Instantiate(pipePrefab, (Vector2)tile + Random.insideUnitCircle * 0.25f, rotation, transform);
                pipe.name = "CorridorExposedPipe";
                pipe.transform.localScale = new Vector3(Random.Range(1.4f, 2.8f), Random.Range(0.78f, 1.1f), 1f);
                ApplyRuntimePropVariation(pipe, new Color(0.72f, 0.68f, 0.62f, 1f), 0.1f, false);
            }
        }

        private void SpawnRoomThemeDressing(RoomData room, Color theme)
        {
            switch (room.Kind)
            {
                case RoomData.RoomKind.Start:
                    SpawnSpriteProp("MudTrail_Start", (Vector2)room.Center + new Vector2(0f, -2.2f), GetBloodMarkSprite(), new Color(0.18f, 0.07f, 0.035f, 0.48f), 1.15f, 2, -8f);
                    break;
                case RoomData.RoomKind.Item:
                    SpawnSpriteProp("ItemRoom_OldCloth", RandomEdgeFloorPosition(room), GetPerfectSmilePosterSprite(), MutateColor(theme, 0.16f, 0.62f), 0.75f, 4, Random.Range(-25f, 25f));
                    SpawnSpriteProp("ItemRoom_BloodNote", RandomEdgeFloorPosition(room), GetJawDiagramSprite(), new Color(0.72f, 0.55f, 0.42f, 0.82f), 0.85f, 4, Random.Range(-20f, 20f));
                    break;
                case RoomData.RoomKind.Boss:
                    for (int i = 0; i < 5; i++)
                    {
                        SpawnSpriteProp($"BossScatteredMask_{i}", RandomEdgeFloorPosition(room), GetBeautyMaskSprite(), new Color(0.74f, 0.58f, 0.54f, 0.78f), Random.Range(0.55f, 0.85f), 4, Random.Range(0f, 360f));
                    }
                    break;
                default:
                    if (Random.value > 0.45f)
                    {
                        SpawnSpriteProp("RoomBrokenMirrorShard", RandomEdgeFloorPosition(room), GetCrackedMirrorSprite(), MutateColor(theme, 0.2f, 0.74f), Random.Range(0.55f, 0.8f), 4, Random.Range(-28f, 28f));
                    }
                    break;
            }
        }

        private static Color RoomThemeColor(RoomData room)
        {
            return room.Kind switch
            {
                RoomData.RoomKind.Start => new Color(0.68f, 0.62f, 0.52f, 1f),
                RoomData.RoomKind.Item => new Color(0.58f, 0.74f, 0.68f, 1f),
                RoomData.RoomKind.Boss => new Color(0.82f, 0.22f, 0.20f, 1f),
                _ => ((room.Center.x + room.Center.y) % 3) switch
                {
                    0 => new Color(0.58f, 0.54f, 0.49f, 1f),
                    1 => new Color(0.45f, 0.52f, 0.58f, 1f),
                    _ => new Color(0.54f, 0.46f, 0.42f, 1f)
                }
            };
        }

        private static void ApplyRuntimePropVariation(GameObject instance, Color tint, float colorVariance, bool allowFlip)
        {
            if (instance == null)
            {
                return;
            }

            foreach (SpriteRenderer renderer in instance.GetComponentsInChildren<SpriteRenderer>(true))
            {
                renderer.color = MutateColor(tint, colorVariance, renderer.color.a);
                if (allowFlip)
                {
                    renderer.flipX = Random.value > 0.5f;
                    renderer.flipY = Random.value > 0.7f;
                }
            }
        }

        private static Color MutateColor(Color baseColor, float variance, float alpha)
        {
            return new Color(
                Mathf.Clamp01(baseColor.r + Random.Range(-variance, variance)),
                Mathf.Clamp01(baseColor.g + Random.Range(-variance, variance)),
                Mathf.Clamp01(baseColor.b + Random.Range(-variance, variance)),
                alpha);
        }

        private void SpawnDungeonCrawlerSetPieces()
        {
            foreach (RoomData room in rooms)
            {
                SpawnRoomSetPieces(room);
            }

            SpawnCorridorHazards();
        }

        private void SpawnRoomSetPieces(RoomData room)
        {
            switch (room.Kind)
            {
                case RoomData.RoomKind.Start:
                    SpawnEntranceSet(room);
                    break;
                case RoomData.RoomKind.Item:
                    SpawnLootRoomSet(room);
                    break;
                case RoomData.RoomKind.Boss:
                    SpawnBossRitualSet(room);
                    break;
                default:
                    SpawnGenericDungeonSet(room);
                    break;
            }

            int grateCount = room.Kind == RoomData.RoomKind.Boss ? 4 : Random.Range(1, 4);
            for (int i = 0; i < grateCount; i++)
            {
                SpawnSpriteProp("FloorGrate", RandomFloorPosition(room, 2.6f), GetFloorGrateSprite(), new Color(0.20f, 0.22f, 0.23f, 0.82f), Random.Range(0.65f, 1.05f), 3, Random.Range(0f, 360f));
            }

            int boneCount = room.Kind == RoomData.RoomKind.Start ? 1 : Random.Range(2, 6);
            for (int i = 0; i < boneCount; i++)
            {
                SpawnSpriteProp("BonePile", RandomEdgeFloorPosition(room), GetBonePileSprite(), new Color(0.76f, 0.70f, 0.57f, 0.95f), Random.Range(0.7f, 1.2f), 5, Random.Range(0f, 360f));
            }
        }

        private void SpawnEntranceSet(RoomData room)
        {
            Vector2 center = room.Center;
            SpawnTorch(new Vector2(center.x - 3.5f, room.Bounds.yMin + 1.2f), "EntranceTorch_Left");
            SpawnTorch(new Vector2(center.x + 3.5f, room.Bounds.yMin + 1.2f), "EntranceTorch_Right");
        }

        private void SpawnLootRoomSet(RoomData room)
        {
            Vector2 center = room.Center;
            SpawnSpriteProp("BloodMark_LootSeal", center + Random.insideUnitCircle * 1.1f, GetBloodMarkSprite(), new Color(0.45f, 0.02f, 0.01f, 0.75f), 1.7f, 2, Random.Range(0f, 360f));
            SpawnTorch(new Vector2(room.Bounds.xMin + 1.2f, center.y), $"Torch_Item_{room.Center.x}_{room.Center.y}_L");
            SpawnTorch(new Vector2(room.Bounds.xMax - 1.2f, center.y), $"Torch_Item_{room.Center.x}_{room.Center.y}_R");
        }

        private void SpawnBossRitualSet(RoomData room)
        {
            Vector2 center = room.Center;
            SpawnSpriteProp("BossRitualCircle", center, GetRitualCircleSprite(), new Color(0.72f, 0.05f, 0.03f, 0.82f), 3.4f, 2, 0f);
            SpawnSpriteProp("BossBloodSigil", center + new Vector2(0f, -2.1f), GetBloodMarkSprite(), new Color(0.62f, 0.01f, 0.01f, 0.72f), 2.3f, 2, 35f);

            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI * 2f / 6f;
                Vector2 pos = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 4.4f;
                SpawnTorch(pos, $"BossCandle_{i}", 0.75f, 4.8f, 1.15f);
            }

        }

        private void SpawnGenericDungeonSet(RoomData room)
        {
            SpawnSpriteProp("BloodMark", RandomFloorPosition(room, 3f), GetBloodMarkSprite(), new Color(0.34f, 0.01f, 0.01f, 0.62f), Random.Range(1.0f, 1.8f), 2, Random.Range(0f, 360f));

            int torchCount = Random.Range(1, 3);
            for (int i = 0; i < torchCount; i++)
            {
                SpawnTorch(RandomEdgeFloorPosition(room), $"WallTorch_{room.Center.x}_{room.Center.y}_{i}");
            }
        }

        private void SpawnCorridorHazards()
        {
            if (corridorPositions.Count == 0)
            {
                return;
            }

            int spikeCount = Mathf.Clamp(corridorPositions.Count / 24, 8, 20);
            for (int i = 0; i < spikeCount; i++)
            {
                Vector2Int tile = corridorPositions[Random.Range(0, corridorPositions.Count)];
                Vector2 position = (Vector2)tile + new Vector2(0.5f, 0.5f);
                GameObject trap = SpawnSpriteProp("SpikeTrap", position, GetSpikeTrapSprite(), new Color(0.55f, 0.52f, 0.47f, 0.95f), Random.Range(0.75f, 1.1f), 6, Random.Range(0f, 360f));
                BoxCollider2D collider = trap.AddComponent<BoxCollider2D>();
                collider.isTrigger = true;
                collider.size = new Vector2(0.7f, 0.7f);
            }

        }

        private void SpawnTorch(Vector2 position, string name, float scale = 1f, float radius = 5.8f, float intensity = 1.45f)
        {
            GameObject torch = SpawnSpriteProp(name, position, GetTorchSprite(), new Color(1f, 0.68f, 0.25f, 1f), scale, 12, 0f);
            Light2D light = torch.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.47f, 0.18f, 1f);
            light.pointLightOuterRadius = radius;
            light.intensity = intensity;
            torch.AddComponent<DungeonLightFlicker>();
        }

        private GameObject SpawnSpriteProp(string name, Vector2 position, Sprite sprite, Color color, float scale, int sortingOrder, float rotationDegrees)
        {
            GameObject prop = new(name);
            prop.transform.SetParent(transform);
            prop.transform.position = position;
            prop.transform.rotation = Quaternion.Euler(0f, 0f, rotationDegrees);
            prop.transform.localScale = Vector3.one * scale;
            SpriteRenderer renderer = prop.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.color = color;
            renderer.sortingOrder = sortingOrder;
            return prop;
        }

        private void SpawnDesignedMapLandmarks()
        {
            SpawnLandmark(entranceMarkerPrefab, new Vector2(56f, 4.2f), "Map_Entrance_SouthStairs", 1.25f);
            SpawnLandmark(altarPrefab, new Vector2(56f, 39f), "Map_RitualCircle_Hub", 1.95f);
            SpawnLandmark(savePointPrefab, new Vector2(19f, 23f), "Map_SavePoint_Bathroom", 1.2f);
            SpawnLandmark(chestPrefab, new Vector2(20f, 50f), "Map_StudyChest_West", 1.15f);

            SpawnLandmark(tortureRackPrefab, new Vector2(93f, 70f), "Map_TortureRack_FaceMold", 1.45f);
            SpawnLandmark(bookshelfPrefab, new Vector2(86f, 50f), "Map_LabShelf_A", 1.25f);
            SpawnLandmark(bookshelfPrefab, new Vector2(101f, 50f), "Map_LabShelf_B", 1.25f);
        }

        private void SpawnPhysicalMapScenario()
        {
            foreach (RoomData room in rooms)
            {
                SpawnRoomFloorPlates(room);
                SpawnRoomWallTrims(room);
                SpawnLooksmaxxingRoomScenery(room);
            }

            SpawnCorridorFloorPlates();
            SpawnCorridorWallTrims();
        }

        private void SpawnRoomFloorPlates(RoomData room)
        {
            int plateCount = room.Kind == RoomData.RoomKind.Boss ? 16 : Mathf.Clamp(room.Bounds.width * room.Bounds.height / 24, 5, 11);
            for (int i = 0; i < plateCount; i++)
            {
                Color tint = room.Kind == RoomData.RoomKind.Boss
                    ? new Color(0.42f, 0.16f, 0.14f, 0.78f)
                    : MutateColor(new Color(0.42f, 0.39f, 0.32f, 0.72f), 0.08f, 0.72f);
                SpawnSpriteProp(
                    $"ScenarioFloorPlate_{room.Center.x}_{room.Center.y}_{i}",
                    RandomFloorPosition(room, 2.2f),
                    GetCrackedFloorPlateSprite(),
                    tint,
                    Random.Range(0.85f, 1.18f),
                    -1,
                    Random.Range(0f, 360f));
            }
        }

        private void SpawnRoomWallTrims(RoomData room)
        {
            int horizontalCount = Mathf.Clamp(room.Bounds.width / 4, 2, 5);
            int verticalCount = Mathf.Clamp(room.Bounds.height / 4, 2, 4);

            for (int i = 0; i < horizontalCount; i++)
            {
                float x = Mathf.Lerp(room.Bounds.xMin + 2f, room.Bounds.xMax - 2f, horizontalCount == 1 ? 0.5f : i / (horizontalCount - 1f));
                SpawnWallTrim(new Vector2(x, room.Bounds.yMax - 0.65f), 0f, room, i);
                SpawnWallTrim(new Vector2(x, room.Bounds.yMin + 0.65f), 180f, room, i + 20);
            }

            for (int i = 0; i < verticalCount; i++)
            {
                float y = Mathf.Lerp(room.Bounds.yMin + 2f, room.Bounds.yMax - 2f, verticalCount == 1 ? 0.5f : i / (verticalCount - 1f));
                SpawnWallTrim(new Vector2(room.Bounds.xMin + 0.65f, y), 90f, room, i + 40);
                SpawnWallTrim(new Vector2(room.Bounds.xMax - 0.65f, y), -90f, room, i + 60);
            }
        }

        private void SpawnWallTrim(Vector2 position, float rotation, RoomData room, int index)
        {
            SpawnSpriteProp(
                $"ScenarioWallTrim_{room.Center.x}_{room.Center.y}_{index}",
                position,
                GetWallTrimSprite(),
                MutateColor(new Color(0.22f, 0.19f, 0.15f, 0.92f), 0.06f, 0.92f),
                Random.Range(0.88f, 1.18f),
                8,
                rotation + Random.Range(-2.5f, 2.5f));
        }

        private void SpawnLooksmaxxingRoomScenery(RoomData room)
        {
            switch (room.Kind)
            {
                case RoomData.RoomKind.Start:
                    SpawnSpriteProp("Scenario_ReceptionMirror", (Vector2)room.Center + new Vector2(-3.8f, 2.4f), GetCrackedMirrorSprite(), new Color(0.64f, 0.72f, 0.74f, 0.94f), 1.55f, 10, -8f);
                    SpawnSpriteProp("Scenario_WaitingCurtain", (Vector2)room.Center + new Vector2(3.7f, 2.1f), GetClinicCurtainSprite(), new Color(0.38f, 0.08f, 0.08f, 0.93f), 1.35f, 9, 5f);
                    break;
                case RoomData.RoomKind.Item:
                    SpawnSpriteProp("Scenario_VanityLight", RandomEdgeFloorPosition(room), GetVanityLightSprite(), new Color(1f, 0.66f, 0.32f, 0.96f), 1.35f, 13, Random.Range(-10f, 10f));
                    SpawnSpriteProp("Scenario_PerfectSkinJar", RandomFloorPosition(room, 3f), GetSkinJarSprite(), new Color(0.72f, 0.92f, 0.86f, 0.96f), 1.12f, 11, Random.Range(-18f, 18f));
                    break;
                case RoomData.RoomKind.Boss:
                    SpawnSpriteProp("Scenario_FaceMoldRack_Boss", (Vector2)room.Center + new Vector2(-4.6f, -2.8f), GetFaceMoldRackSprite(), new Color(0.86f, 0.72f, 0.64f, 0.98f), 1.75f, 11, -6f);
                    SpawnSpriteProp("Scenario_BossVanityLight", (Vector2)room.Center + new Vector2(4.4f, 2.8f), GetVanityLightSprite(), new Color(1f, 0.20f, 0.12f, 0.98f), 1.65f, 13, 8f);
                    SpawnSpriteProp("Scenario_SurgeryCurtain_Boss", (Vector2)room.Center + new Vector2(0f, -4.8f), GetClinicCurtainSprite(), new Color(0.45f, 0.015f, 0.012f, 0.95f), 1.8f, 10, 0f);
                    break;
                default:
                    if (Random.value > 0.35f)
                    {
                        SpawnSpriteProp("Scenario_FaceMoldRack", RandomEdgeFloorPosition(room), GetFaceMoldRackSprite(), new Color(0.68f, 0.57f, 0.50f, 0.94f), Random.Range(0.95f, 1.25f), 9, Random.Range(-12f, 12f));
                    }

                    if (Random.value > 0.45f)
                    {
                        SpawnSpriteProp("Scenario_ClinicCurtain", RandomEdgeFloorPosition(room), GetClinicCurtainSprite(), new Color(0.30f, 0.05f, 0.055f, 0.9f), Random.Range(1.0f, 1.35f), 9, Random.Range(-10f, 10f));
                    }

                    break;
            }
        }

        private void SpawnCorridorFloorPlates()
        {
            if (corridorPositions.Count == 0)
            {
                return;
            }

            int count = Mathf.Clamp(corridorPositions.Count / 9, 18, 42);
            for (int i = 0; i < count; i++)
            {
                Vector2Int tile = corridorPositions[Random.Range(0, corridorPositions.Count)];
                SpawnSpriteProp(
                    $"ScenarioCorridorFloorPlate_{i}",
                    (Vector2)tile + new Vector2(0.5f, 0.5f),
                    GetCrackedFloorPlateSprite(),
                    MutateColor(new Color(0.33f, 0.30f, 0.25f, 0.62f), 0.07f, 0.62f),
                    Random.Range(0.72f, 0.96f),
                    -1,
                    Random.Range(0f, 360f));
            }
        }

        private void SpawnCorridorWallTrims()
        {
            if (corridorDoorCandidates.Count == 0)
            {
                return;
            }

            int count = Mathf.Clamp(corridorDoorCandidates.Count / 7, 18, 52);
            for (int i = 0; i < count; i++)
            {
                Vector2Int tile = corridorDoorCandidates[Random.Range(0, corridorDoorCandidates.Count)];
                Vector2 position = (Vector2)tile + new Vector2(0.5f, 0.5f);
                SpawnSpriteProp(
                    $"ScenarioCorridorWallTrim_{i}",
                    position,
                    GetWallTrimSprite(),
                    MutateColor(new Color(0.18f, 0.15f, 0.12f, 0.86f), 0.05f, 0.86f),
                    Random.Range(0.65f, 0.95f),
                    8,
                    Random.value > 0.5f ? 0f : 90f);
            }
        }

        private void SpawnSpriteMapReferenceDressing()
        {
            if (rooms.Count < 9)
            {
                return;
            }

            SpawnWallExhibit(rooms[0], "Entrada_WeakMen", GetWarningSignSprite(), new Color(1f, 0.23f, 0.12f, 0.96f), 1.35f);
            SpawnWallExhibit(rooms[1], "Banheiro_CrackedMirror", GetCrackedMirrorSprite(), new Color(0.70f, 0.78f, 0.78f, 0.94f), 1.55f);
            SpawnWallExhibit(rooms[2], "Galeria_Padroes", GetPortraitSprite(), new Color(0.82f, 0.68f, 0.54f, 0.95f), 1.45f);
            SpawnWallExhibit(rooms[3], "Hub_SubshellSign", GetWarningSignSprite(), new Color(1f, 0.08f, 0.04f, 0.98f), 1.8f);
            SpawnWallExhibit(rooms[4], "Estudo_Mentalidade", GetCandleShelfSprite(), new Color(0.82f, 0.56f, 0.26f, 0.95f), 1.5f);
            SpawnWallExhibit(rooms[5], "Disciplina_GymBrick", GetBrickInsetSprite(), new Color(0.62f, 0.54f, 0.43f, 0.9f), 2.1f);
            SpawnWallExhibit(rooms[6], "Boss_MirrorStage", GetCrackedMirrorSprite(), new Color(0.88f, 0.68f, 0.36f, 0.96f), 2.05f);
            SpawnWallExhibit(rooms[7], "FaceMold_PortraitWall", GetPortraitSprite(), new Color(0.75f, 0.52f, 0.38f, 0.95f), 1.65f);
            SpawnWallExhibit(rooms[8], "Quimica_Table", GetLaboratoryTableSprite(), new Color(0.76f, 0.48f, 0.24f, 0.94f), 1.75f);
            SpawnSpriteProp("FaceMold_SurgicalChair", (Vector2)rooms[7].Center + new Vector2(4.2f, -1.4f), GetSurgicalChairSprite(), new Color(0.62f, 0.52f, 0.44f, 0.98f), 1.35f, 9, -12f);
            SpawnSpriteProp("Chemistry_HangingTools", (Vector2)rooms[8].Center + new Vector2(-5.2f, 3.4f), GetHangingToolsSprite(), new Color(0.72f, 0.70f, 0.64f, 0.96f), 1.45f, 10, 0f);
            SpawnSpriteProp("Study_LockedCabinet", (Vector2)rooms[4].Center + new Vector2(-6.2f, 2.1f), GetLockedCabinetSprite(), new Color(0.55f, 0.34f, 0.15f, 0.98f), 1.35f, 9, 0f);
            SpawnSpriteProp("Boss_BloodCandles", (Vector2)rooms[6].Center + new Vector2(0f, -4.2f), GetBloodCandleClusterSprite(), new Color(1f, 0.48f, 0.12f, 0.98f), 1.8f, 12, 0f);

            foreach (RoomData room in rooms)
            {
                int brickCount = room.Kind == RoomData.RoomKind.Boss ? 4 : 2;
                for (int i = 0; i < brickCount; i++)
                {
                    SpawnSpriteProp(
                        $"SpriteMapBrickPatch_{room.Center.x}_{room.Center.y}_{i}",
                        RandomEdgeFloorPosition(room),
                        GetBrickInsetSprite(),
                        MutateColor(new Color(0.50f, 0.44f, 0.36f, 0.72f), 0.08f, 0.72f),
                        Random.Range(0.9f, 1.45f),
                        1,
                        Random.Range(-6f, 6f));
                }

                if (room.Kind != RoomData.RoomKind.Start)
                {
                    SpawnSpriteProp(
                        $"SpriteMapShelf_{room.Center.x}_{room.Center.y}",
                        RandomEdgeFloorPosition(room),
                        GetCandleShelfSprite(),
                        MutateColor(new Color(0.78f, 0.46f, 0.18f, 0.92f), 0.1f, 0.92f),
                        Random.Range(0.9f, 1.25f),
                        10,
                        Random.Range(-8f, 8f));
                }

                if (Random.value > 0.25f)
                {
                    SpawnSpriteProp(
                        $"SpriteMapCrackedFrame_{room.Center.x}_{room.Center.y}",
                        RandomEdgeFloorPosition(room),
                        GetCrackedFrameSprite(),
                        MutateColor(new Color(0.54f, 0.38f, 0.22f, 0.9f), 0.12f, 0.9f),
                        Random.Range(0.9f, 1.25f),
                        9,
                        Random.Range(-16f, 16f));
                }
            }
        }

        private void SpawnWallExhibit(RoomData room, string name, Sprite sprite, Color color, float scale)
        {
            Vector2 position = new(room.Center.x, room.Bounds.yMax - 1.15f);
            SpawnSpriteProp(name, position, sprite, color, scale, 10, 0f);
        }

        private void SpawnStructuralCollisionLines()
        {
            CreateCollisionLine("MapWall_LeftStudy_RightColumn_A", new Vector2(33.4f, 45.5f), new Vector2(1f, 7.5f));
            CreateCollisionLine("MapWall_LeftStudy_RightColumn_B", new Vector2(33.4f, 57.4f), new Vector2(1f, 5.2f));
            CreateCollisionLine("MapWall_LeftStudy_Bottom_A", new Vector2(14f, 38.2f), new Vector2(13f, 1f));
            CreateCollisionLine("MapWall_LeftStudy_Bottom_B", new Vector2(28f, 38.2f), new Vector2(7f, 1f));
            CreateCollisionLine("MapWall_LeftBath_Upper_A", new Vector2(13.5f, 32.2f), new Vector2(11f, 1f));
            CreateCollisionLine("MapWall_LeftBath_Upper_B", new Vector2(28.5f, 32.2f), new Vector2(8f, 1f));
            CreateCollisionLine("MapWall_LeftGym_Lower_A", new Vector2(15f, 59.2f), new Vector2(16f, 1f));
            CreateCollisionLine("MapWall_LeftGym_Lower_B", new Vector2(30f, 59.2f), new Vector2(5f, 1f));

            CreateCollisionLine("MapWall_RightGallery_Top_A", new Vector2(86.5f, 36f), new Vector2(13f, 1f));
            CreateCollisionLine("MapWall_RightGallery_Top_B", new Vector2(102f, 36f), new Vector2(8f, 1f));
            CreateCollisionLine("MapWall_RightChemistry_LeftColumn_A", new Vector2(77.4f, 46f), new Vector2(1f, 7f));
            CreateCollisionLine("MapWall_RightChemistry_LeftColumn_B", new Vector2(77.4f, 56.6f), new Vector2(1f, 4.4f));
            CreateCollisionLine("MapWall_RightFaceMold_Lower_A", new Vector2(86f, 59.2f), new Vector2(12f, 1f));
            CreateCollisionLine("MapWall_RightFaceMold_Lower_B", new Vector2(102f, 59.2f), new Vector2(8f, 1f));

            CreateCollisionLine("MapWall_Hub_NorthLintel_A", new Vector2(46.5f, 59.2f), new Vector2(13f, 1f));
            CreateCollisionLine("MapWall_Hub_NorthLintel_B", new Vector2(65.5f, 59.2f), new Vector2(13f, 1f));
            CreateCollisionLine("MapWall_Hub_SouthLintel_A", new Vector2(46.5f, 24.8f), new Vector2(13f, 1f));
            CreateCollisionLine("MapWall_Hub_SouthLintel_B", new Vector2(65.5f, 24.8f), new Vector2(13f, 1f));
            CreateCollisionLine("MapWall_Hub_WestNib_A", new Vector2(36.5f, 32.5f), new Vector2(1f, 10f));
            CreateCollisionLine("MapWall_Hub_WestNib_B", new Vector2(36.5f, 47.5f), new Vector2(1f, 7f));
            CreateCollisionLine("MapWall_Hub_EastNib_A", new Vector2(75.5f, 32.5f), new Vector2(1f, 10f));
            CreateCollisionLine("MapWall_Hub_EastNib_B", new Vector2(75.5f, 47.5f), new Vector2(1f, 7f));
        }

        private void SpawnMapBoundaryColliders()
        {
            float thickness = Mathf.Max(1.2f, mapBoundaryPadding);
            float half = thickness * 0.5f;
            CreateCollisionLine("MapBounds_Left", new Vector2(-half, mapHeight * 0.5f), new Vector2(thickness, mapHeight + thickness * 2f));
            CreateCollisionLine("MapBounds_Right", new Vector2(mapWidth + half, mapHeight * 0.5f), new Vector2(thickness, mapHeight + thickness * 2f));
            CreateCollisionLine("MapBounds_Bottom", new Vector2(mapWidth * 0.5f, -half), new Vector2(mapWidth + thickness * 2f, thickness));
            CreateCollisionLine("MapBounds_Top", new Vector2(mapWidth * 0.5f, mapHeight + half), new Vector2(mapWidth + thickness * 2f, thickness));
        }

        private void CreateCollisionLine(string name, Vector2 position, Vector2 size)
        {
            GameObject line = new(name);
            line.transform.SetParent(transform);
            line.transform.position = position;
            int wallLayer = LayerMask.NameToLayer("Wall");
            if (wallLayer >= 0)
            {
                line.layer = wallLayer;
            }

            BoxCollider2D collider = line.AddComponent<BoxCollider2D>();
            collider.size = size;
            collider.isTrigger = false;
            Rigidbody2D body = line.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Static;
            body.simulated = true;
        }

        private void SpawnLandmark(GameObject prefab, Vector2 position, string name, float scale)
        {
            if (prefab == null)
            {
                return;
            }

            GameObject instance = Instantiate(prefab, position, Quaternion.identity, transform);
            instance.name = name;
            instance.transform.localScale = new Vector3(scale, scale, 1f);
        }

        private void SpawnSecretPassage(Vector2 start, Vector2 end, int points)
        {
            if (secretPassagePrefab == null)
            {
                return;
            }

            for (int i = 0; i < points; i++)
            {
                float t = points <= 1 ? 0f : i / (points - 1f);
                GameObject dot = Instantiate(secretPassagePrefab, Vector2.Lerp(start, end, t), Quaternion.identity, transform);
                dot.name = $"Map_SecretPassage_{i:00}";
            }
        }

        private Vector2 RandomFloorPosition(RoomData room, float centerClearance)
        {
            for (int attempt = 0; attempt < 32; attempt++)
            {
                Vector2Int tile = new(
                    Random.Range(room.Bounds.xMin + 1, room.Bounds.xMax - 1),
                    Random.Range(room.Bounds.yMin + 1, room.Bounds.yMax - 1));

                if (floorPositions.Contains(tile) && Vector2.Distance(tile, room.Center) >= centerClearance)
                {
                    return (Vector2)tile + new Vector2(0.5f, 0.5f);
                }
            }

            return (Vector2)room.Center + Random.insideUnitCircle * 1.5f;
        }

        private Vector2 RandomEdgeFloorPosition(RoomData room)
        {
            for (int attempt = 0; attempt < 32; attempt++)
            {
                bool horizontalEdge = Random.value > 0.5f;
                int x = horizontalEdge
                    ? Random.Range(room.Bounds.xMin + 1, room.Bounds.xMax - 1)
                    : (Random.value > 0.5f ? room.Bounds.xMin + 1 : room.Bounds.xMax - 2);
                int y = horizontalEdge
                    ? (Random.value > 0.5f ? room.Bounds.yMin + 1 : room.Bounds.yMax - 2)
                    : Random.Range(room.Bounds.yMin + 1, room.Bounds.yMax - 1);
                Vector2Int tile = new(x, y);
                if (floorPositions.Contains(tile) && Vector2Int.Distance(tile, room.Center) > 3f)
                {
                    return (Vector2)tile + new Vector2(0.5f, 0.5f);
                }
            }

            return (Vector2)room.Center + Random.insideUnitCircle * 2f;
        }

        private void SpawnRoomLightsAndFog()
        {
            foreach (RoomData room in rooms)
            {
                int lightCount = Random.Range(1, 3);
                for (int i = 0; i < lightCount; i++)
                {
                    GameObject lightObject = new($"RoomLight_{room.Kind}_{i}");
                    lightObject.transform.SetParent(transform);
                    lightObject.transform.position = (Vector2)room.Center + Random.insideUnitCircle * 1.5f;
                    Light2D light = lightObject.AddComponent<Light2D>();
                    light.lightType = Light2D.LightType.Point;
                    light.color = roomLightColor;
                    light.pointLightOuterRadius = Random.Range(roomLightRadiusMin, roomLightRadiusMax);
                    light.intensity = Random.Range(1.35f, 1.75f);
                    lightObject.AddComponent<DungeonLightFlicker>();
                }

                CreateRevealTrigger(room);
            }
        }

        private void CreatePlayerFog()
        {
            if (!usePlayerFog || player == null)
            {
                return;
            }

            GameObject fog = new("PlayerCaveFog");
            fog.transform.SetParent(transform);
            fog.AddComponent<SpriteRenderer>();
            PlayerFogOfWar fogOfWar = fog.AddComponent<PlayerFogOfWar>();
            fogOfWar.Configure(player, Camera.main, playerFogRevealRadius, playerFogFeatherRadius);
        }

        private void CreateFog(RoomData room)
        {
            if (fogOverlayPrefab == null || room == startRoom)
            {
                return;
            }

            GameObject fog = Instantiate(fogOverlayPrefab, (Vector2)room.Center, Quaternion.identity, transform);
            fog.name = $"Fog_{room.Kind}_{room.Center.x}_{room.Center.y}";
            fog.transform.localScale = new Vector3(room.Bounds.width, room.Bounds.height, 1f);
            room.FogOverlay = fog;
        }

        private void CreateRevealTrigger(RoomData room)
        {
            GameObject trigger = new($"RoomTrigger_{room.Kind}_{room.Center.x}_{room.Center.y}");
            trigger.transform.SetParent(transform);
            trigger.transform.position = (Vector2)room.Center;
            BoxCollider2D collider = trigger.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;
            collider.size = new Vector2(room.Bounds.width, room.Bounds.height);
            RoomRevealTrigger reveal = trigger.AddComponent<RoomRevealTrigger>();
            reveal.Configure(this, room);
        }

        private void SpawnItems()
        {
            List<ItemPickup> prefabs = new() { icePickupPrefab, gwashaPickupPrefab, coconutPickupPrefab };
            List<RoomData> itemRooms = rooms.Where(r => r.Kind == RoomData.RoomKind.Item).ToList();
            for (int i = 0; i < itemRooms.Count && i < prefabs.Count; i++)
            {
                if (prefabs[i] != null)
                {
                    ItemPickup pickup = Instantiate(prefabs[i], (Vector2)itemRooms[i].Center, Quaternion.identity, transform);
                    SetSpriteOrder(pickup.gameObject, PickupOrder);
                }
            }
        }

        private void SpawnLooksmaxxingHorrorSetPieces()
        {
            if (rooms.Count == 0)
            {
                return;
            }

            SpawnLooksProp("CrackedMirror_Start", RoomAtOrLast(0), GetCrackedMirrorSprite(), new Color(0.58f, 0.68f, 0.72f, 0.95f), 1.4f, 9);
            SpawnLooksProp("BeautyMask_Item", RoomAtOrLast(1), GetBeautyMaskSprite(), new Color(0.92f, 0.82f, 0.76f, 0.95f), 1.15f, 9);
            SpawnLooksProp("BlackSyringe_Item", RoomAtOrLast(5), GetSyringeSprite(), new Color(0.9f, 0.9f, 0.86f, 0.95f), 1.2f, 9);
            SpawnLooksProp("CrackedMirror_Workshop", RoomAtOrLast(7), GetCrackedMirrorSprite(), new Color(0.58f, 0.68f, 0.72f, 0.95f), 1.35f, 9);
            SpawnLooksProp("JawlineDiagram_Hub", RoomAtOrLast(3), GetJawDiagramSprite(), new Color(0.82f, 0.76f, 0.66f, 0.95f), 1.35f, 9);
            SpawnLooksProp("PerfectSmilePoster_Depot", RoomAtOrLast(4), GetPerfectSmilePosterSprite(), new Color(0.95f, 0.86f, 0.82f, 0.95f), 1.25f, 9);
            SpawnLooksProp("PerfectSkinJar_Library", RoomAtOrLast(9), GetSkinJarSprite(), new Color(0.72f, 0.90f, 0.88f, 0.95f), 1.15f, 9);

            if (bossRoom != null)
            {
                SpawnSpriteProp("PerfectFaceSigil_Boss", (Vector2)bossRoom.Center + new Vector2(-3f, 2.4f), GetBeautyMaskSprite(), new Color(1f, 0.78f, 0.78f, 0.85f), 1.55f, 9, -12f);
                SpawnSpriteProp("JawlineNeedle_Boss", (Vector2)bossRoom.Center + new Vector2(3.3f, -2.3f), GetSyringeSprite(), new Color(0.78f, 0.05f, 0.06f, 0.95f), 1.35f, 9, 28f);
                SpawnSpriteProp("MoggedJawDiagram_Boss", (Vector2)bossRoom.Center + new Vector2(0f, 3.6f), GetJawDiagramSprite(), new Color(0.80f, 0.10f, 0.10f, 0.95f), 1.45f, 9, 0f);
            }
        }

        private RoomData RoomAtOrLast(int index)
        {
            return rooms[Mathf.Clamp(index, 0, rooms.Count - 1)];
        }

        private void SpawnLooksProp(string name, RoomData room, Sprite sprite, Color color, float scale, int order)
        {
            Vector2 position = RandomEdgeFloorPosition(room);
            SpawnSpriteProp(name, position, sprite, color, scale, order, Random.Range(-18f, 18f));
        }

        private void SpawnBossAndDoor()
        {
            if (bossRoom == null)
            {
                return;
            }

            if (bossPrefab != null)
            {
                activeBoss = Instantiate(bossPrefab, (Vector2)bossRoom.Center, Quaternion.identity, transform);
                SetSpriteOrder(activeBoss.gameObject, BossOrder);
                activeBoss.ConfigureActivationRoom(bossRoom);
                AttachMovementAnimator(activeBoss.gameObject, 0.04f, 5.5f, true);
                ItemCollectionTracker.Instance?.SetBoss(activeBoss);
                activeBoss.gameObject.SetActive(ItemCollectionTracker.Instance != null && ItemCollectionTracker.Instance.HasAllItems());
            }

            bool fixedBossDoor = rooms.Count > 6 && bossRoom == rooms[6];
            Vector2Int doorTile = fixedBossDoor
                ? new Vector2Int(56, 61)
                : corridorDoorCandidates.OrderBy(p => Vector2Int.Distance(p, bossRoom.Center)).FirstOrDefault();
            if (doorTile == default)
            {
                doorTile = bossRoom.Center + Vector2Int.left * (bossRoom.Bounds.width / 2);
            }

            Vector2 doorPosition = fixedBossDoor ? new Vector2(56.5f, 62f) : (Vector2)doorTile;
            GameObject door = bossDoorPrefab != null
                ? Instantiate(bossDoorPrefab, doorPosition, Quaternion.identity, transform)
                : new GameObject("BossDoor");
            door.transform.position = doorPosition;
            Collider2D doorCollider = door.GetComponent<Collider2D>() ?? door.AddComponent<BoxCollider2D>();
            if (fixedBossDoor && doorCollider is BoxCollider2D box)
            {
                box.size = new Vector2(2.1f, 1.1f);
            }

            ItemCollectionTracker.Instance?.SetBossDoor(doorCollider, door);
        }

        private void SpawnEnemies()
        {
            PlayerHealth health = player != null ? player.GetComponent<PlayerHealth>() : null;
            int spawned = 0;
            foreach (RoomData room in rooms)
            {
                if (spawned >= maxEnemies)
                {
                    break;
                }

                bool forcedEnemyRoom = rooms.Count > 7 && room == rooms[7];
                if (room.Kind != RoomData.RoomKind.Normal && !forcedEnemyRoom)
                {
                    continue;
                }

                Vector2Int range = forcedEnemyRoom ? forcedEnemiesPerRoomRange : enemiesPerRoomRange;
                int count = Random.Range(range.x, range.y + 1);
                for (int i = 0; i < count; i++)
                {
                    if (spawned >= maxEnemies)
                    {
                        break;
                    }

                    GameObject selectedEnemyPrefab = GetEnemyPrefab();
                    if (selectedEnemyPrefab == null)
                    {
                        continue;
                    }

                    Vector2 spawn = RandomEnemySpawnPosition(room);
                    GameObject enemy = Instantiate(selectedEnemyPrefab, spawn, Quaternion.identity, transform);
                    ConfigureMovableEntity(enemy);
                    SetSpriteOrder(enemy, EntityOrder);
                    AttachMovementAnimator(enemy, 0.06f, 8.5f, true);
                    EnemyAI ai = enemy.GetComponent<EnemyAI>();
                    if (ai != null)
                    {
                        ai.SetPlayer(player, health);
                        ai.ConfigureNavigation(floorTilemap);
                    }

                    spawned++;
                }
            }
        }

        private GameObject GetEnemyPrefab()
        {
            if (enemyPrefabs != null && enemyPrefabs.Length > 0)
            {
                int validCount = 0;
                for (int i = 0; i < enemyPrefabs.Length; i++)
                {
                    if (enemyPrefabs[i] != null)
                    {
                        validCount++;
                    }
                }

                if (validCount > 0)
                {
                    int selected = Random.Range(0, validCount);
                    for (int i = 0; i < enemyPrefabs.Length; i++)
                    {
                        if (enemyPrefabs[i] == null)
                        {
                            continue;
                        }

                        if (selected == 0)
                        {
                            return enemyPrefabs[i];
                        }

                        selected--;
                    }
                }
            }

            return enemyPrefab;
        }

        private Vector2 RandomEnemySpawnPosition(RoomData room)
        {
            for (int attempt = 0; attempt < 24; attempt++)
            {
                Vector2 candidate = (Vector2)room.Center + Random.insideUnitCircle * Mathf.Min(3f, Mathf.Max(1f, room.Bounds.width * 0.25f));
                Vector3Int cell = floorTilemap != null ? floorTilemap.WorldToCell(candidate) : Vector3Int.RoundToInt(candidate);
                Vector2 center = floorTilemap != null ? (Vector2)floorTilemap.GetCellCenterWorld(cell) : candidate;
                if ((floorTilemap == null || floorTilemap.HasTile(cell)) && HasOpenEntitySpace(center))
                {
                    return center;
                }
            }

            if (TryFindOpenFloorNear(room.Center, out Vector2 openPosition))
            {
                return openPosition;
            }

            return (Vector2)room.Center;
        }

        private bool TryFindOpenFloorNear(Vector2Int origin, out Vector2 openPosition)
        {
            openPosition = origin;
            if (floorTilemap == null)
            {
                return HasOpenEntitySpace(openPosition);
            }

            Vector3Int originCell = floorTilemap.WorldToCell((Vector2)origin);
            for (int radius = 0; radius <= 12; radius++)
            {
                for (int x = -radius; x <= radius; x++)
                {
                    for (int y = -radius; y <= radius; y++)
                    {
                        if (radius > 0 && Mathf.Abs(x) != radius && Mathf.Abs(y) != radius)
                        {
                            continue;
                        }

                        Vector3Int cell = originCell + new Vector3Int(x, y, 0);
                        if (!floorTilemap.HasTile(cell))
                        {
                            continue;
                        }

                        Vector2 center = floorTilemap.GetCellCenterWorld(cell);
                        if (!HasOpenEntitySpace(center))
                        {
                            continue;
                        }

                        openPosition = center;
                        return true;
                    }
                }
            }

            return false;
        }

        private static bool HasOpenEntitySpace(Vector2 position)
        {
            int wallLayer = LayerMask.GetMask("Wall");
            return wallLayer == 0 || Physics2D.OverlapCircle(position, 0.46f, wallLayer) == null;
        }

        private static void ConfigureMovableEntity(GameObject entity)
        {
            if (entity == null)
            {
                return;
            }

            int entityLayer = LayerMask.NameToLayer("Entity");
            if (entityLayer >= 0)
            {
                entity.layer = entityLayer;
                Physics2D.IgnoreLayerCollision(entityLayer, entityLayer, true);
            }

            Rigidbody2D body = entity.GetComponent<Rigidbody2D>();
            if (body != null)
            {
                body.bodyType = RigidbodyType2D.Dynamic;
                body.simulated = true;
                body.gravityScale = 0f;
                body.freezeRotation = true;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
                body.linearDamping = 0f;
                body.linearVelocity = Vector2.zero;
                body.angularVelocity = 0f;
            }

            Collider2D collider = entity.GetComponent<Collider2D>();
            if (collider != null)
            {
                collider.isTrigger = false;
            }
        }

        private static void AttachMovementAnimator(GameObject entity, float amplitude, float frequency, bool flipHorizontal)
        {
            if (entity == null)
            {
                return;
            }

            EntityMovementAnimator animator = entity.GetComponent<EntityMovementAnimator>() ?? entity.AddComponent<EntityMovementAnimator>();
            animator.Configure(amplitude, frequency, flipHorizontal);
        }

        private static void SetSpriteOrder(GameObject root, int order)
        {
            if (root == null)
            {
                return;
            }

            foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                renderer.sortingOrder = Mathf.Max(renderer.sortingOrder, order);
            }
        }

        private void RevealRoom(RoomData room)
        {
            room.Explored = true;
            if (room.FogOverlay != null)
            {
                room.FogOverlay.SetActive(false);
            }
        }

        private void ActivateBossIfNeeded(RoomData room)
        {
            if (room == bossRoom && ItemCollectionTracker.Instance != null && ItemCollectionTracker.Instance.HasAllItems())
            {
                activeBoss?.Activate();
            }
        }

        private Sprite GetRitualCircleSprite()
        {
            return ritualCircleSprite ??= CreateProceduralSprite("RitualCircle", 64, texture =>
            {
                DrawCircle(texture, 32, 32, 27, new Color(1f, 0f, 0f, 0.75f));
                DrawCircle(texture, 32, 32, 19, new Color(1f, 0.2f, 0.1f, 0.55f));
                DrawLine(texture, 32, 8, 12, 45, new Color(1f, 0.05f, 0.03f, 0.7f));
                DrawLine(texture, 12, 45, 52, 45, new Color(1f, 0.05f, 0.03f, 0.7f));
                DrawLine(texture, 52, 45, 32, 8, new Color(1f, 0.05f, 0.03f, 0.7f));
                DrawLine(texture, 6, 32, 58, 32, new Color(1f, 0.05f, 0.03f, 0.42f));
                DrawLine(texture, 32, 6, 32, 58, new Color(1f, 0.05f, 0.03f, 0.42f));
            });
        }

        private Sprite GetBonePileSprite()
        {
            return bonePileSprite ??= CreateProceduralSprite("BonePile", 32, texture =>
            {
                Color bone = new(0.88f, 0.82f, 0.66f, 0.95f);
                Color shade = new(0.48f, 0.42f, 0.32f, 0.55f);
                DrawThickLine(texture, 5, 22, 25, 9, bone, 2);
                DrawThickLine(texture, 7, 9, 26, 22, bone, 2);
                DrawCircle(texture, 9, 22, 3, bone);
                DrawCircle(texture, 24, 8, 3, bone);
                DrawCircle(texture, 8, 9, 3, bone);
                DrawCircle(texture, 25, 22, 3, bone);
                DrawRect(texture, 12, 16, 9, 5, shade);
            });
        }

        private Sprite GetSpikeTrapSprite()
        {
            return spikeTrapSprite ??= CreateProceduralSprite("SpikeTrap", 32, texture =>
            {
                DrawRect(texture, 5, 5, 22, 22, new Color(0.16f, 0.16f, 0.15f, 0.75f));
                Color spike = new(0.86f, 0.82f, 0.72f, 0.95f);
                for (int x = 8; x <= 22; x += 7)
                {
                    DrawTriangle(texture, new Vector2Int(x, 9), new Vector2Int(x - 3, 22), new Vector2Int(x + 3, 22), spike);
                }
            });
        }

        private Sprite GetFloorGrateSprite()
        {
            return floorGrateSprite ??= CreateProceduralSprite("FloorGrate", 32, texture =>
            {
                Color metal = new(0.32f, 0.34f, 0.35f, 0.85f);
                DrawRect(texture, 5, 8, 22, 16, new Color(0.04f, 0.04f, 0.04f, 0.42f));
                for (int x = 8; x <= 24; x += 5)
                {
                    DrawThickLine(texture, x, 8, x, 24, metal, 1);
                }

                DrawThickLine(texture, 5, 11, 27, 11, metal, 1);
                DrawThickLine(texture, 5, 21, 27, 21, metal, 1);
            });
        }

        private Sprite GetTorchSprite()
        {
            return torchSprite ??= CreateProceduralSprite("Torch", 32, texture =>
            {
                DrawRect(texture, 14, 12, 4, 15, new Color(0.36f, 0.18f, 0.08f, 1f));
                DrawRect(texture, 12, 11, 8, 4, new Color(0.12f, 0.10f, 0.08f, 1f));
                DrawTriangle(texture, new Vector2Int(16, 3), new Vector2Int(9, 14), new Vector2Int(23, 14), new Color(1f, 0.25f, 0.04f, 0.95f));
                DrawTriangle(texture, new Vector2Int(16, 6), new Vector2Int(12, 14), new Vector2Int(20, 14), new Color(1f, 0.86f, 0.22f, 0.95f));
            });
        }

        private Sprite GetChainSprite()
        {
            return chainSprite ??= CreateProceduralSprite("Chain", 32, texture =>
            {
                Color chain = new(0.52f, 0.50f, 0.46f, 0.95f);
                for (int i = 0; i < 4; i++)
                {
                    int y = 4 + i * 7;
                    DrawRect(texture, 13, y, 6, 4, chain);
                    DrawRect(texture, 11, y + 2, 3, 5, chain);
                    DrawRect(texture, 18, y + 2, 3, 5, chain);
                }
            });
        }

        private Sprite GetBloodMarkSprite()
        {
            return bloodMarkSprite ??= CreateProceduralSprite("BloodMark", 32, texture =>
            {
                Color blood = new(0.85f, 0.02f, 0.01f, 0.7f);
                DrawCircle(texture, 15, 15, 8, blood);
                DrawCircle(texture, 9, 20, 4, blood);
                DrawCircle(texture, 22, 12, 5, blood);
                DrawThickLine(texture, 15, 15, 25, 26, blood, 2);
                DrawThickLine(texture, 12, 18, 7, 27, blood, 1);
            });
        }

        private Sprite GetCrackedMirrorSprite()
        {
            return crackedMirrorSprite ??= CreateProceduralSprite("CrackedMirror", 40, texture =>
            {
                Color frame = new(0.08f, 0.055f, 0.045f, 1f);
                Color glass = new(0.48f, 0.62f, 0.66f, 0.82f);
                Color shine = new(0.90f, 0.96f, 0.98f, 0.72f);
                DrawRect(texture, 8, 3, 24, 34, frame);
                DrawRect(texture, 11, 6, 18, 28, glass);
                DrawThickLine(texture, 13, 30, 24, 19, shine, 1);
                DrawLine(texture, 20, 32, 17, 22, Color.black);
                DrawLine(texture, 17, 22, 24, 15, Color.black);
                DrawLine(texture, 17, 22, 12, 13, Color.black);
                DrawLine(texture, 24, 15, 28, 9, Color.black);
            });
        }

        private Sprite GetBeautyMaskSprite()
        {
            return beautyMaskSprite ??= CreateProceduralSprite("BeautyMask", 40, texture =>
            {
                Color porcelain = new(0.92f, 0.82f, 0.76f, 0.96f);
                Color shadow = new(0.36f, 0.18f, 0.18f, 0.78f);
                Color blood = new(0.70f, 0.02f, 0.02f, 0.85f);
                DrawCircle(texture, 20, 22, 15, porcelain);
                DrawRect(texture, 10, 17, 20, 14, porcelain);
                DrawRect(texture, 13, 22, 5, 3, shadow);
                DrawRect(texture, 23, 22, 5, 3, shadow);
                DrawThickLine(texture, 14, 13, 26, 13, blood, 1);
                DrawLine(texture, 20, 20, 18, 16, shadow);
                DrawLine(texture, 20, 20, 22, 16, shadow);
                DrawThickLine(texture, 9, 29, 4, 35, blood, 1);
                DrawThickLine(texture, 31, 28, 36, 34, blood, 1);
            });
        }

        private Sprite GetSyringeSprite()
        {
            return syringeSprite ??= CreateProceduralSprite("BlackSyringe", 40, texture =>
            {
                Color metal = new(0.82f, 0.82f, 0.78f, 0.95f);
                Color blackGel = new(0.015f, 0.012f, 0.014f, 1f);
                Color red = new(0.66f, 0.02f, 0.02f, 0.9f);
                DrawThickLine(texture, 8, 10, 28, 30, metal, 2);
                DrawThickLine(texture, 12, 10, 30, 28, blackGel, 1);
                DrawThickLine(texture, 27, 29, 35, 37, metal, 1);
                DrawRect(texture, 5, 5, 7, 3, metal);
                DrawRect(texture, 4, 8, 3, 7, metal);
                DrawCircle(texture, 31, 31, 3, red);
            });
        }

        private Sprite GetJawDiagramSprite()
        {
            return jawDiagramSprite ??= CreateProceduralSprite("JawlineDiagram", 44, texture =>
            {
                Color paper = new(0.82f, 0.76f, 0.66f, 0.92f);
                Color ink = new(0.08f, 0.04f, 0.035f, 1f);
                Color red = new(0.72f, 0.02f, 0.02f, 0.95f);
                DrawRect(texture, 7, 5, 30, 34, paper);
                DrawRect(texture, 7, 5, 30, 2, ink);
                DrawRect(texture, 7, 37, 30, 2, ink);
                DrawLine(texture, 17, 30, 13, 19, ink);
                DrawLine(texture, 27, 30, 31, 19, ink);
                DrawThickLine(texture, 13, 19, 22, 12, red, 1);
                DrawThickLine(texture, 22, 12, 31, 19, red, 1);
                DrawLine(texture, 13, 19, 31, 19, ink);
                DrawLine(texture, 24, 11, 33, 8, red);
                DrawLine(texture, 24, 11, 31, 16, red);
            });
        }

        private Sprite GetPerfectSmilePosterSprite()
        {
            return perfectSmilePosterSprite ??= CreateProceduralSprite("PerfectSmilePoster", 44, texture =>
            {
                Color paper = new(0.92f, 0.84f, 0.80f, 0.95f);
                Color ink = new(0.06f, 0.035f, 0.035f, 1f);
                Color teeth = new(0.96f, 0.96f, 0.88f, 1f);
                Color blood = new(0.66f, 0.01f, 0.01f, 0.9f);
                DrawRect(texture, 6, 6, 32, 32, paper);
                DrawRect(texture, 9, 19, 26, 8, ink);
                DrawRect(texture, 11, 21, 22, 4, teeth);
                for (int x = 14; x <= 30; x += 4)
                {
                    DrawLine(texture, x, 21, x, 25, ink);
                }

                DrawThickLine(texture, 10, 15, 34, 31, blood, 1);
                DrawThickLine(texture, 34, 15, 10, 31, blood, 1);
            });
        }

        private Sprite GetSkinJarSprite()
        {
            return skinJarSprite ??= CreateProceduralSprite("PerfectSkinJar", 40, texture =>
            {
                Color glass = new(0.60f, 0.86f, 0.84f, 0.65f);
                Color lid = new(0.12f, 0.10f, 0.11f, 1f);
                Color cream = new(0.92f, 0.78f, 0.70f, 0.95f);
                Color black = new(0.01f, 0.008f, 0.01f, 1f);
                DrawRect(texture, 12, 25, 16, 5, lid);
                DrawRect(texture, 10, 9, 20, 17, glass);
                DrawRect(texture, 12, 10, 16, 9, cream);
                DrawRect(texture, 11, 21, 18, 2, black);
                DrawCircle(texture, 20, 15, 3, black);
                DrawLine(texture, 14, 8, 8, 4, cream);
                DrawLine(texture, 26, 8, 32, 4, cream);
            });
        }

        private Sprite GetBrickInsetSprite()
        {
            return brickInsetSprite ??= CreateProceduralSprite("SpriteMapBrickInset", 48, texture =>
            {
                Color mortar = new(0.06f, 0.055f, 0.05f, 0.88f);
                Color brickA = new(0.34f, 0.30f, 0.24f, 0.92f);
                Color brickB = new(0.46f, 0.39f, 0.29f, 0.92f);
                DrawRect(texture, 3, 6, 42, 32, mortar);
                for (int y = 8; y < 36; y += 7)
                {
                    int offset = (y / 7) % 2 == 0 ? 0 : 6;
                    for (int x = 5 - offset; x < 44; x += 12)
                    {
                        DrawRect(texture, x, y, 10, 5, ((x + y) % 3 == 0) ? brickA : brickB);
                    }
                }

                DrawRect(texture, 2, 5, 44, 3, new Color(0.09f, 0.07f, 0.055f, 0.95f));
                DrawRect(texture, 2, 37, 44, 3, new Color(0.03f, 0.025f, 0.02f, 0.95f));
            });
        }

        private Sprite GetWarningSignSprite()
        {
            return warningSignSprite ??= CreateProceduralSprite("SpriteMapWarningSign", 56, texture =>
            {
                Color wood = new(0.16f, 0.09f, 0.045f, 1f);
                Color glow = new(1f, 0.68f, 0.18f, 0.95f);
                Color red = new(1f, 0.05f, 0.03f, 0.95f);
                DrawRect(texture, 5, 8, 46, 36, wood);
                DrawRect(texture, 7, 10, 42, 32, new Color(0.05f, 0.035f, 0.025f, 1f));
                DrawThickLine(texture, 13, 31, 43, 31, glow, 1);
                DrawThickLine(texture, 13, 24, 39, 24, glow, 1);
                DrawThickLine(texture, 13, 17, 34, 17, red, 1);
                DrawRect(texture, 4, 7, 48, 2, new Color(0.42f, 0.28f, 0.10f, 1f));
            });
        }

        private Sprite GetPortraitSprite()
        {
            return portraitSprite ??= CreateProceduralSprite("SpriteMapPortrait", 48, texture =>
            {
                Color frame = new(0.17f, 0.10f, 0.045f, 1f);
                Color canvas = new(0.24f, 0.18f, 0.12f, 1f);
                Color face = new(0.62f, 0.47f, 0.34f, 0.96f);
                DrawRect(texture, 7, 5, 34, 38, frame);
                DrawRect(texture, 11, 9, 26, 30, canvas);
                DrawCircle(texture, 24, 25, 8, face);
                DrawRect(texture, 17, 12, 14, 12, new Color(0.10f, 0.07f, 0.05f, 1f));
                DrawRect(texture, 19, 26, 3, 2, Color.black);
                DrawRect(texture, 27, 26, 3, 2, Color.black);
                DrawThickLine(texture, 19, 18, 30, 18, new Color(0.22f, 0.05f, 0.03f, 0.95f), 1);
            });
        }

        private Sprite GetCandleShelfSprite()
        {
            return candleShelfSprite ??= CreateProceduralSprite("SpriteMapCandleShelf", 56, texture =>
            {
                Color shelf = new(0.20f, 0.12f, 0.055f, 1f);
                Color wax = new(0.86f, 0.75f, 0.54f, 0.96f);
                Color flame = new(1f, 0.52f, 0.08f, 0.96f);
                DrawRect(texture, 6, 12, 44, 6, shelf);
                DrawRect(texture, 8, 9, 40, 3, new Color(0.06f, 0.04f, 0.025f, 1f));
                for (int x = 13; x <= 41; x += 14)
                {
                    DrawRect(texture, x, 18, 5, 12, wax);
                    DrawTriangle(texture, new Vector2Int(x + 2, 37), new Vector2Int(x - 2, 29), new Vector2Int(x + 7, 29), flame);
                    DrawTriangle(texture, new Vector2Int(x + 2, 34), new Vector2Int(x, 29), new Vector2Int(x + 5, 29), new Color(1f, 0.88f, 0.22f, 0.98f));
                }
            });
        }

        private Sprite GetLaboratoryTableSprite()
        {
            return laboratoryTableSprite ??= CreateProceduralSprite("SpriteMapLaboratoryTable", 64, texture =>
            {
                Color wood = new(0.24f, 0.13f, 0.055f, 1f);
                Color dark = new(0.05f, 0.035f, 0.025f, 1f);
                Color bottle = new(0.34f, 0.70f, 0.62f, 0.78f);
                DrawRect(texture, 5, 13, 54, 12, wood);
                DrawRect(texture, 8, 7, 6, 11, dark);
                DrawRect(texture, 50, 7, 6, 11, dark);
                DrawRect(texture, 13, 26, 8, 16, bottle);
                DrawRect(texture, 15, 42, 4, 5, bottle);
                DrawRect(texture, 31, 28, 6, 13, new Color(0.65f, 0.48f, 0.22f, 0.82f));
                DrawCircle(texture, 46, 34, 6, new Color(0.58f, 0.14f, 0.08f, 0.88f));
            });
        }

        private Sprite GetSurgicalChairSprite()
        {
            return surgicalChairSprite ??= CreateProceduralSprite("SpriteMapSurgicalChair", 64, texture =>
            {
                Color metal = new(0.55f, 0.53f, 0.48f, 0.98f);
                Color leather = new(0.10f, 0.07f, 0.055f, 1f);
                Color blood = new(0.55f, 0.02f, 0.01f, 0.9f);
                DrawRect(texture, 18, 26, 30, 10, leather);
                DrawRect(texture, 12, 37, 18, 8, leather);
                DrawRect(texture, 35, 16, 18, 8, leather);
                DrawThickLine(texture, 22, 25, 15, 8, metal, 2);
                DrawThickLine(texture, 42, 25, 50, 8, metal, 2);
                DrawThickLine(texture, 28, 25, 28, 11, metal, 1);
                DrawThickLine(texture, 40, 25, 40, 11, metal, 1);
                DrawThickLine(texture, 24, 34, 46, 18, blood, 1);
                DrawRect(texture, 48, 25, 8, 3, metal);
                DrawRect(texture, 10, 43, 6, 3, metal);
            });
        }

        private Sprite GetHangingToolsSprite()
        {
            return hangingToolsSprite ??= CreateProceduralSprite("SpriteMapHangingTools", 64, texture =>
            {
                Color rail = new(0.22f, 0.20f, 0.18f, 1f);
                Color metal = new(0.76f, 0.73f, 0.66f, 0.96f);
                Color dark = new(0.05f, 0.045f, 0.04f, 1f);
                DrawRect(texture, 8, 50, 48, 4, rail);
                for (int x = 14; x <= 50; x += 9)
                {
                    DrawThickLine(texture, x, 50, x, 20 + (x % 3) * 4, metal, 1);
                    DrawRect(texture, x - 3, 16 + (x % 3) * 4, 6, 8, dark);
                    DrawLine(texture, x - 4, 15 + (x % 3) * 4, x + 4, 15 + (x % 3) * 4, metal);
                }
            });
        }

        private Sprite GetLockedCabinetSprite()
        {
            return lockedCabinetSprite ??= CreateProceduralSprite("SpriteMapLockedCabinet", 56, texture =>
            {
                Color wood = new(0.26f, 0.13f, 0.055f, 1f);
                Color gold = new(0.82f, 0.52f, 0.12f, 0.96f);
                Color dark = new(0.045f, 0.03f, 0.02f, 1f);
                DrawRect(texture, 9, 7, 38, 42, wood);
                DrawRect(texture, 12, 11, 14, 34, new Color(0.16f, 0.08f, 0.035f, 1f));
                DrawRect(texture, 30, 11, 14, 34, new Color(0.18f, 0.09f, 0.04f, 1f));
                DrawRect(texture, 27, 9, 2, 38, dark);
                DrawCircle(texture, 28, 26, 5, gold);
                DrawRect(texture, 25, 18, 7, 9, dark);
                DrawLine(texture, 13, 40, 24, 14, new Color(0.40f, 0.23f, 0.09f, 1f));
                DrawLine(texture, 32, 13, 42, 42, new Color(0.40f, 0.23f, 0.09f, 1f));
            });
        }

        private Sprite GetCrackedFrameSprite()
        {
            return crackedFrameSprite ??= CreateProceduralSprite("SpriteMapCrackedFrame", 48, texture =>
            {
                Color frame = new(0.20f, 0.12f, 0.05f, 1f);
                Color paper = new(0.42f, 0.34f, 0.24f, 0.92f);
                Color crack = new(0.03f, 0.02f, 0.015f, 1f);
                DrawRect(texture, 6, 7, 36, 32, frame);
                DrawRect(texture, 10, 11, 28, 24, paper);
                DrawLine(texture, 13, 32, 22, 21, crack);
                DrawLine(texture, 22, 21, 33, 29, crack);
                DrawLine(texture, 22, 21, 18, 13, crack);
                DrawThickLine(texture, 12, 16, 32, 16, new Color(0.80f, 0.55f, 0.16f, 0.88f), 1);
            });
        }

        private Sprite GetBloodCandleClusterSprite()
        {
            return bloodCandleClusterSprite ??= CreateProceduralSprite("SpriteMapBloodCandleCluster", 56, texture =>
            {
                Color wax = new(0.82f, 0.71f, 0.50f, 1f);
                Color blood = new(0.55f, 0.015f, 0.01f, 0.95f);
                Color flame = new(1f, 0.45f, 0.08f, 0.98f);
                DrawRect(texture, 8, 9, 40, 4, new Color(0.12f, 0.07f, 0.035f, 1f));
                for (int i = 0; i < 5; i++)
                {
                    int x = 11 + i * 8;
                    int h = 13 + (i % 3) * 4;
                    DrawRect(texture, x, 13, 5, h, wax);
                    DrawThickLine(texture, x + 2, 13 + h, x + 2, 9, blood, 1);
                    DrawTriangle(texture, new Vector2Int(x + 2, 35 + h / 2), new Vector2Int(x - 1, 26 + h), new Vector2Int(x + 6, 26 + h), flame);
                }
            });
        }

        private Sprite GetCrackedFloorPlateSprite()
        {
            return crackedFloorPlateSprite ??= CreateProceduralSprite("ScenarioCrackedFloorPlate", 48, texture =>
            {
                Color baseTile = new(0.36f, 0.33f, 0.27f, 0.82f);
                Color edge = new(0.06f, 0.05f, 0.045f, 0.92f);
                Color stain = new(0.20f, 0.025f, 0.018f, 0.45f);
                DrawRect(texture, 3, 3, 42, 42, baseTile);
                DrawRect(texture, 3, 3, 42, 2, edge);
                DrawRect(texture, 3, 43, 42, 2, edge);
                DrawRect(texture, 3, 3, 2, 42, edge);
                DrawRect(texture, 43, 3, 2, 42, edge);
                DrawLine(texture, 24, 4, 24, 44, new Color(0.08f, 0.07f, 0.06f, 0.65f));
                DrawLine(texture, 4, 24, 44, 24, new Color(0.08f, 0.07f, 0.06f, 0.65f));
                DrawThickLine(texture, 8, 37, 21, 24, edge, 1);
                DrawThickLine(texture, 21, 24, 34, 29, edge, 1);
                DrawCircle(texture, 34, 13, 7, stain);
                DrawCircle(texture, 13, 32, 4, stain);
            });
        }

        private Sprite GetWallTrimSprite()
        {
            return wallTrimSprite ??= CreateProceduralSprite("ScenarioWallTrim", 64, texture =>
            {
                Color wood = new(0.18f, 0.12f, 0.07f, 0.96f);
                Color dark = new(0.035f, 0.028f, 0.022f, 1f);
                Color grime = new(0.32f, 0.26f, 0.18f, 0.70f);
                DrawRect(texture, 4, 24, 56, 15, wood);
                DrawRect(texture, 4, 22, 56, 3, dark);
                DrawRect(texture, 4, 39, 56, 4, dark);
                for (int x = 8; x < 58; x += 10)
                {
                    DrawRect(texture, x, 26, 2, 10, grime);
                }

                DrawThickLine(texture, 10, 35, 28, 26, dark, 1);
                DrawThickLine(texture, 36, 27, 54, 36, dark, 1);
            });
        }

        private Sprite GetVanityLightSprite()
        {
            return vanityLightSprite ??= CreateProceduralSprite("ScenarioVanityLight", 64, texture =>
            {
                Color frame = new(0.08f, 0.055f, 0.045f, 1f);
                Color glass = new(0.52f, 0.64f, 0.64f, 0.84f);
                Color bulb = new(1f, 0.78f, 0.35f, 0.96f);
                DrawRect(texture, 8, 10, 48, 36, frame);
                DrawRect(texture, 14, 15, 36, 26, glass);
                DrawLine(texture, 18, 37, 46, 18, new Color(0.94f, 0.96f, 0.92f, 0.55f));
                for (int x = 12; x <= 52; x += 10)
                {
                    DrawCircle(texture, x, 50, 4, bulb);
                    DrawCircle(texture, x, 6, 4, bulb);
                }

                DrawLine(texture, 31, 40, 26, 28, Color.black);
                DrawLine(texture, 26, 28, 37, 18, Color.black);
            });
        }

        private Sprite GetClinicCurtainSprite()
        {
            return clinicCurtainSprite ??= CreateProceduralSprite("ScenarioClinicCurtain", 64, texture =>
            {
                Color rail = new(0.40f, 0.38f, 0.34f, 0.95f);
                Color cloth = new(0.32f, 0.035f, 0.035f, 0.92f);
                Color shadow = new(0.07f, 0.015f, 0.012f, 0.95f);
                DrawRect(texture, 6, 52, 52, 4, rail);
                for (int x = 10; x < 55; x += 7)
                {
                    DrawThickLine(texture, x, 51, x, 45, rail, 1);
                    DrawRect(texture, x - 3, 13, 7, 34, x % 14 == 0 ? shadow : cloth);
                }

                DrawRect(texture, 8, 10, 48, 5, shadow);
                DrawThickLine(texture, 18, 41, 39, 18, new Color(0.55f, 0.02f, 0.018f, 0.82f), 1);
            });
        }

        private Sprite GetFaceMoldRackSprite()
        {
            return faceMoldRackSprite ??= CreateProceduralSprite("ScenarioFaceMoldRack", 64, texture =>
            {
                Color wood = new(0.18f, 0.10f, 0.05f, 1f);
                Color mask = new(0.78f, 0.67f, 0.60f, 0.96f);
                Color dark = new(0.06f, 0.035f, 0.025f, 1f);
                DrawRect(texture, 8, 10, 48, 42, wood);
                DrawRect(texture, 10, 28, 44, 3, dark);
                DrawRect(texture, 30, 12, 4, 38, dark);
                DrawCircle(texture, 21, 39, 9, mask);
                DrawCircle(texture, 43, 39, 9, mask);
                DrawCircle(texture, 21, 19, 8, mask);
                DrawCircle(texture, 43, 19, 8, mask);
                DrawRect(texture, 17, 39, 3, 2, dark);
                DrawRect(texture, 24, 39, 3, 2, dark);
                DrawRect(texture, 39, 19, 3, 2, dark);
                DrawRect(texture, 46, 19, 3, 2, dark);
                DrawThickLine(texture, 14, 49, 50, 13, new Color(0.45f, 0.025f, 0.018f, 0.84f), 1);
            });
        }

        private Sprite GetRuntimeFloorTileSprite()
        {
            return runtimeFloorTileSprite ??= CreateProceduralSprite("RuntimeClinicFloorTile", 32, texture =>
            {
                Color baseA = new(0.31f, 0.29f, 0.24f, 1f);
                Color baseB = new(0.24f, 0.22f, 0.18f, 1f);
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        int tileX = x / 16;
                        int tileY = y / 16;
                        float n = Mathf.PerlinNoise(x * 0.23f, y * 0.23f) * 0.22f;
                        Color color = Color.Lerp((tileX + tileY) % 2 == 0 ? baseA : baseB, new Color(0.50f, 0.43f, 0.32f, 1f), n);
                        bool grout = x % 16 == 0 || y % 16 == 0 || x % 16 == 15 || y % 16 == 15;
                        bool crack = Mathf.Abs((y % 16) - 4 - Mathf.Sin((x % 16) * 0.55f + tileY) * 2f) < 0.8f && x % 16 > 3 && x % 16 < 14;
                        bool stain = Vector2.Distance(new Vector2(x % 16, y % 16), new Vector2(11f, 5f)) < 3.4f && (x + y) % 3 != 0;
                        if (grout || crack)
                        {
                            color = new Color(0.035f, 0.032f, 0.030f, 1f);
                        }

                        if (stain)
                        {
                            color = Color.Lerp(color, new Color(0.18f, 0.035f, 0.028f, 1f), 0.55f);
                        }

                        SetPixelSafe(texture, x, y, color);
                    }
                }
            });
        }

        private Sprite GetRuntimeWallTileSprite(bool top)
        {
            if (top)
            {
                return runtimeWallTopTileSprite ??= CreateRuntimeWallTileSprite("RuntimeWallTopTile", new Color(0.36f, 0.30f, 0.22f, 1f), new Color(0.07f, 0.055f, 0.04f, 1f));
            }

            return runtimeWallTileSprite ??= CreateRuntimeWallTileSprite("RuntimeWallTile", new Color(0.23f, 0.20f, 0.16f, 1f), new Color(0.045f, 0.038f, 0.032f, 1f));
        }

        private Sprite CreateRuntimeWallTileSprite(string name, Color baseColor, Color inkColor)
        {
            return CreateProceduralSprite(name, 32, texture =>
            {
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        float noise = Mathf.PerlinNoise(x * 0.19f, y * 0.19f) * 0.13f;
                        bool outline = x <= 1 || y <= 1 || x >= 30 || y >= 30;
                        bool blockSeam = x == 10 || x == 21 || y == 9 || y == 22;
                        bool lowerShadow = y <= 5;
                        bool upperHighlight = y >= 25 && x > 3 && x < 28;
                        bool verticalCrack = Mathf.Abs(x - 15 - Mathf.Sin(y * 0.5f) * 3f) < 0.85f && y > 7 && y < 27;
                        bool speck = (x * 13 + y * 7) % 47 == 0;
                        Color color = Color.Lerp(baseColor, Color.white, noise);
                        if (lowerShadow)
                        {
                            color = Color.Lerp(color, Color.black, 0.48f);
                        }

                        if (upperHighlight)
                        {
                            color = Color.Lerp(color, new Color(0.62f, 0.52f, 0.38f, 1f), 0.25f);
                        }

                        if (outline || blockSeam || verticalCrack || speck)
                        {
                            color = inkColor;
                        }

                        SetPixelSafe(texture, x, y, color);
                    }
                }
            });
        }

        private Sprite GetRuntimePuddleTileSprite()
        {
            return runtimePuddleTileSprite ??= CreateProceduralSprite("RuntimeBlackBloodPuddleTile", 32, texture =>
            {
                Vector2 center = new(16f, 15f);
                for (int y = 0; y < 32; y++)
                {
                    for (int x = 0; x < 32; x++)
                    {
                        float n = Mathf.PerlinNoise(x * 0.24f, y * 0.24f);
                        float d = Vector2.Distance(new Vector2(x, y), center);
                        if (d < 12f + n * 4f)
                        {
                            Color color = Color.Lerp(new Color(0.015f, 0.008f, 0.009f, 0.82f), new Color(0.42f, 0.02f, 0.018f, 0.78f), n * 0.45f);
                            SetPixelSafe(texture, x, y, color);
                        }
                    }
                }
            });
        }

        private static Sprite CreateProceduralSprite(string name, int size, System.Action<Texture2D> paint)
        {
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color clear = new(0f, 0f, 0f, 0f);
            for (int x = 0; x < size; x++)
            {
                for (int y = 0; y < size; y++)
                {
                    texture.SetPixel(x, y, clear);
                }
            }

            paint(texture);
            texture.Apply();

            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
            sprite.name = name;
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static void DrawRect(Texture2D texture, int x, int y, int width, int height, Color color)
        {
            for (int px = x; px < x + width; px++)
            {
                for (int py = y; py < y + height; py++)
                {
                    SetPixelSafe(texture, px, py, color);
                }
            }
        }

        private static void DrawCircle(Texture2D texture, int cx, int cy, int radius, Color color)
        {
            int r2 = radius * radius;
            for (int x = -radius; x <= radius; x++)
            {
                for (int y = -radius; y <= radius; y++)
                {
                    int d = x * x + y * y;
                    if (d <= r2 && d >= (radius - 2) * (radius - 2))
                    {
                        SetPixelSafe(texture, cx + x, cy + y, color);
                    }
                }
            }
        }

        private static void DrawLine(Texture2D texture, int x0, int y0, int x1, int y1, Color color)
        {
            int dx = Mathf.Abs(x1 - x0);
            int sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0);
            int sy = y0 < y1 ? 1 : -1;
            int error = dx + dy;

            while (true)
            {
                SetPixelSafe(texture, x0, y0, color);
                if (x0 == x1 && y0 == y1)
                {
                    break;
                }

                int e2 = 2 * error;
                if (e2 >= dy)
                {
                    error += dy;
                    x0 += sx;
                }

                if (e2 <= dx)
                {
                    error += dx;
                    y0 += sy;
                }
            }
        }

        private static void DrawThickLine(Texture2D texture, int x0, int y0, int x1, int y1, Color color, int radius)
        {
            int dx = Mathf.Abs(x1 - x0);
            int sx = x0 < x1 ? 1 : -1;
            int dy = -Mathf.Abs(y1 - y0);
            int sy = y0 < y1 ? 1 : -1;
            int error = dx + dy;

            while (true)
            {
                DrawRect(texture, x0 - radius, y0 - radius, radius * 2 + 1, radius * 2 + 1, color);
                if (x0 == x1 && y0 == y1)
                {
                    break;
                }

                int e2 = 2 * error;
                if (e2 >= dy)
                {
                    error += dy;
                    x0 += sx;
                }

                if (e2 <= dx)
                {
                    error += dx;
                    y0 += sy;
                }
            }
        }

        private static void DrawTriangle(Texture2D texture, Vector2Int a, Vector2Int b, Vector2Int c, Color color)
        {
            int minX = Mathf.Min(a.x, Mathf.Min(b.x, c.x));
            int maxX = Mathf.Max(a.x, Mathf.Max(b.x, c.x));
            int minY = Mathf.Min(a.y, Mathf.Min(b.y, c.y));
            int maxY = Mathf.Max(a.y, Mathf.Max(b.y, c.y));

            for (int x = minX; x <= maxX; x++)
            {
                for (int y = minY; y <= maxY; y++)
                {
                    Vector2Int p = new(x, y);
                    if (SameSide(p, a, b, c) && SameSide(p, b, a, c) && SameSide(p, c, a, b))
                    {
                        SetPixelSafe(texture, x, y, color);
                    }
                }
            }
        }

        private static bool SameSide(Vector2Int p1, Vector2Int p2, Vector2Int a, Vector2Int b)
        {
            int cp1 = Cross(b - a, p1 - a);
            int cp2 = Cross(b - a, p2 - a);
            return cp1 * cp2 >= 0;
        }

        private static int Cross(Vector2Int a, Vector2Int b)
        {
            return a.x * b.y - a.y * b.x;
        }

        private static void SetPixelSafe(Texture2D texture, int x, int y, Color color)
        {
            if (x >= 0 && y >= 0 && x < texture.width && y < texture.height)
            {
                texture.SetPixel(x, y, color);
            }
        }

        private bool InBounds(Vector2Int pos)
        {
            return pos.x >= 0 && pos.y >= 0 && pos.x < mapWidth && pos.y < mapHeight;
        }

        private sealed class RoomRevealTrigger : MonoBehaviour
        {
            private DungeonGenerator generator;
            private RoomData room;

            /// <summary>
            /// Assigns the generator and room this trigger reveals.
            /// </summary>
            public void Configure(DungeonGenerator dungeonGenerator, RoomData data)
            {
                generator = dungeonGenerator;
                room = data;
            }

            private void OnTriggerEnter2D(Collider2D other)
            {
                if (!other.CompareTag("Player"))
                {
                    return;
                }

                generator?.RevealRoomAt(other.transform.position);
                if (room?.Kind == RoomData.RoomKind.Boss)
                {
                    generator?.ActivateBossIfNeeded(room);
                }
            }
        }
    }
}
