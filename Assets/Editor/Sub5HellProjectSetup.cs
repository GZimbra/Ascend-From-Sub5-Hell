using System.Collections.Generic;
using System.IO;
using Sub5Hell.Boss;
using Sub5Hell.Core;
using Sub5Hell.Dungeon;
using Sub5Hell.Enemy;
using Sub5Hell.Items;
using Sub5Hell.Player;
using Sub5Hell.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Sub5Hell.EditorTools
{
    /// <summary>
    /// Editor-only bootstrap for creating the playable SUB5 HELL scene setup.
    /// Run from Tools/SUB5 HELL/Setup Complete Project or by batchmode executeMethod.
    /// </summary>
    public static class Sub5HellProjectSetup
    {
        private const string Root = "Assets";
        private const string Generated = Root + "/Generated";
        private const string Sprites = Generated + "/Sprites";
        private const string ResourcesRoot = Root + "/Resources";
        private const string ResourceSprites = ResourcesRoot + "/Sprites";
        private const string PlayerAnimationSprites = ResourceSprites + "/PlayerAnimation";
        private const string EnemySprites = Root + "/Inimigos";
        private const string BossSprites = Root + "/Boss";
        private const string Tiles = Root + "/Tilemaps";
        private const string Prefabs = Root + "/Prefabs";
        private const string Scenes = Root + "/Scenes";
        private const string SourceAssets = "SourceAssets";
        private const string SourcePlayerAnimation = SourceAssets + "/PlayerAnimation";

        [MenuItem("Tools/SUB5 HELL/Setup Complete Project")]
        public static void SetupCompleteProject()
        {
            EnsureFolders();
            EnsureLayer("Wall");
            EnsureLayer("Entity");
            EnsureTag("Enemy");
            EnsureTag("Boss");
            EnsureBothInputHandlers();
            Dictionary<string, Sprite> sprites = CreateSprites();
            Dictionary<string, TileBase> tiles = CreateTiles(sprites);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Sprite playerSprite = LoadArtSprite("player.png", sprites["Player"]);
            if (!EnsureDirectionalPlayerAnimationSprites())
            {
                string playerAnimationSource = File.Exists($"{SourcePlayerAnimation}/davidgandy.png") ? $"{SourcePlayerAnimation}/davidgandy.png" : $"{Root}/Art/player.png";
                EnsurePlayerAnimationSprites(playerAnimationSource);
            }
            playerSprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{PlayerAnimationSprites}/player_down_0.png") ?? playerSprite;
            Sprite hammerSprite = LoadArtSprite("martelo.png", sprites["Hammer"]);
            Sprite iceSprite = LoadArtSprite("gelo.png", sprites["Ice"]);
            Sprite gwashaSprite = LoadArtSprite("gwasha.png", sprites["Gwasha"]);
            Sprite coconutSprite = LoadArtSprite("agua de coco.png", sprites["Coconut"]);
            Sprite enemy1Sprite = LoadEnemySprite("Inimigo1.png", "inimigo1.png", sprites["Enemy1"]);
            Sprite enemy2Sprite = LoadEnemySprite("Inimigo2.png", "inimigo2.png", sprites["Enemy2"]);
            Sprite enemy3Sprite = LoadEnemySprite("Inimigo3.png", "inimigo3.png", sprites["Enemy3"]);
            Sprite bossSprite = LoadBossSprite("Boss.png", "boss.png", sprites["Boss"]);
            GameObject hammerPrefab = CreateHammerPrefab(hammerSprite);
            GameObject playerPrefab = CreatePlayerPrefab(playerSprite, hammerSprite, sprites["SwingArc"], hammerPrefab);
            GameObject enemy1Prefab = CreateEnemyPrefab<EnemyMeleeAttack>("Inimigo1", enemy1Sprite, 3, 2.1f, 10);
            GameObject enemy2Prefab = CreateEnemyPrefab<EnemyRunner>("Inimigo2", enemy2Sprite, 4, 2.0f, 12);
            GameObject enemy3Prefab = CreateEnemyPrefab<EnemyDasher>("Inimigo3", enemy3Sprite, 5, 1.85f, 15);
            GameObject[] enemyPrefabs = { enemy1Prefab, enemy2Prefab, enemy3Prefab };
            GameObject bossPrefab = CreateBossPrefab(bossSprite);
            GameObject fogPrefab = CreateFogPrefab(sprites["Fog"]);
            GameObject pipePrefab = CreateDecorationPrefab("ExposedPipe", sprites["Pipe"], 4);
            GameObject bulbPrefab = CreateHangingBulbPrefab(sprites["Bulb"]);
            GameObject crackPrefab = CreateDecorationPrefab("FloorCrack", sprites["Crack"], 2);
            GameObject debrisPrefab = CreateDecorationPrefab("DebrisPile", sprites["Debris"], 3);
            GameObject pillarPrefab = CreateConcretePillarPrefab(sprites["Pillar"]);
            GameObject stainPrefab = CreateDecorationPrefab("WallStain", sprites["Stain"], 1);
            GameObject entranceMarkerPrefab = CreateDecorationPrefab("MapEntranceMarker", sprites["EntranceMarker"], 12);
            GameObject savePointPrefab = CreateMapLightPrefab("MapSavePoint", sprites["SavePoint"], new Color(0.15f, 0.7f, 1f), 1.2f);
            GameObject stairsDownPrefab = CreateDecorationPrefab("MapStairsDown", sprites["StairsDown"], 12);
            GameObject stairsUpPrefab = CreateDecorationPrefab("MapStairsUp", sprites["StairsUp"], 12);
            GameObject chestPrefab = CreateDecorationPrefab("MapChest", sprites["Chest"], 12);
            GameObject altarPrefab = CreateMapLightPrefab("MapAltar", sprites["Altar"], new Color(0.8f, 0.1f, 0.05f), 1.35f);
            GameObject lockedDoorMarkerPrefab = CreateDecorationPrefab("MapLockedDoor", sprites["LockedDoorMarker"], 13);
            GameObject unlockedDoorMarkerPrefab = CreateDecorationPrefab("MapUnlockedDoor", sprites["UnlockedDoorMarker"], 13);
            GameObject blockedDoorMarkerPrefab = CreateDecorationPrefab("MapBlockedDoor", sprites["BlockedDoorMarker"], 13);
            GameObject secretPassagePrefab = CreateDecorationPrefab("MapSecretPassageDot", sprites["SecretPassage"], 13);
            GameObject bookshelfPrefab = CreateDecorationPrefab("MapBookshelf", sprites["Bookshelf"], 11);
            GameObject tortureRackPrefab = CreateDecorationPrefab("MapTortureRack", sprites["TortureRack"], 11);
            GameObject icePrefab = CreateItemPrefab("PedacoDeGelo", iceSprite, ItemType.PedacoDeGelo, new Color(0.2f, 0.8f, 1f));
            GameObject gwashaPrefab = CreateItemPrefab("Gwasha", gwashaSprite, ItemType.Gwasha, new Color(0.1f, 1f, 0.2f));
            GameObject coconutPrefab = CreateItemPrefab("AguaDeCoco", coconutSprite, ItemType.AguaDeCoco, new Color(1f, 0.6f, 0.1f));

            CreateTitleScene();
            CreateGameScene(playerPrefab, enemyPrefabs, bossPrefab, icePrefab, gwashaPrefab, coconutPrefab, fogPrefab, pipePrefab, bulbPrefab, crackPrefab, debrisPrefab, pillarPrefab, stainPrefab, entranceMarkerPrefab, savePointPrefab, stairsDownPrefab, stairsUpPrefab, chestPrefab, altarPrefab, lockedDoorMarkerPrefab, unlockedDoorMarkerPrefab, blockedDoorMarkerPrefab, secretPassagePrefab, bookshelfPrefab, tortureRackPrefab, tiles);
            ConfigureBuildSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("SUB5 HELL setup completed: scenes, prefabs, tilemaps, UI and runtime managers generated.");
        }

        private static void EnsureFolders()
        {
            foreach (string folder in new[] { Generated, Sprites, ResourcesRoot, ResourceSprites, PlayerAnimationSprites, EnemySprites, BossSprites, Tiles, Prefabs, Scenes, Root + "/Scripts", Root + "/ScriptableObjects" })
            {
                EnsureFolder(folder);
            }
        }

        private static Sprite LoadArtSprite(string fileName, Sprite fallback)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Root}/Art/{fileName}");
            return sprite != null ? sprite : fallback;
        }

        private static Sprite LoadEnemySprite(string preferredName, string fallbackName, Sprite fallback)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{EnemySprites}/{preferredName}");
            sprite ??= AssetDatabase.LoadAssetAtPath<Sprite>($"{EnemySprites}/{fallbackName}");
            return sprite != null ? sprite : fallback;
        }

        private static Sprite LoadBossSprite(string preferredName, string fallbackName, Sprite fallback)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{BossSprites}/{preferredName}");
            sprite ??= AssetDatabase.LoadAssetAtPath<Sprite>($"{BossSprites}/{fallbackName}");
            return sprite != null ? sprite : fallback;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path)?.Replace("\\", "/") ?? Root;
            string name = Path.GetFileName(path);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }

        private static void EnsureLayer(string layerName)
        {
            if (LayerMask.NameToLayer(layerName) >= 0)
            {
                return;
            }

            SerializedObject tagManager = new(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++)
            {
                SerializedProperty layer = layers.GetArrayElementAtIndex(i);
                if (string.IsNullOrEmpty(layer.stringValue))
                {
                    layer.stringValue = layerName;
                    tagManager.ApplyModifiedPropertiesWithoutUndo();
                    return;
                }
            }

            Debug.LogWarning($"No free user layer slot available for {layerName}. Configure collision layers manually.");
        }

        private static void EnsureTag(string tagName)
        {
            SerializedObject tagManager = new(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty tags = tagManager.FindProperty("tags");
            for (int i = 0; i < tags.arraySize; i++)
            {
                if (tags.GetArrayElementAtIndex(i).stringValue == tagName)
                {
                    return;
                }
            }

            tags.InsertArrayElementAtIndex(tags.arraySize);
            tags.GetArrayElementAtIndex(tags.arraySize - 1).stringValue = tagName;
            tagManager.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureBothInputHandlers()
        {
            SerializedObject projectSettings = new(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            SerializedProperty inputHandler = projectSettings.FindProperty("activeInputHandler");
            if (inputHandler != null)
            {
                inputHandler.intValue = 2;
                projectSettings.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Dictionary<string, Sprite> CreateSprites()
        {
            return new Dictionary<string, Sprite>
            {
                ["Player"] = CreateSprite("player_sigma", new Color(0.95f, 0.95f, 0.95f), 32, 32, true),
                ["Enemy1"] = CreateSprite("inimigo1_fallback", new Color(0.75f, 0.05f, 0.04f), 32, 32, true),
                ["Enemy2"] = CreateSprite("inimigo2_fallback", new Color(0.95f, 0.28f, 0.02f), 32, 32, true),
                ["Enemy3"] = CreateSprite("inimigo3_fallback", new Color(0.48f, 0.02f, 0.62f), 32, 32, true),
                ["Boss"] = CreateSprite("boss_fallback", new Color(0.22f, 0f, 0.02f), 64, 64, true),
                ["Hammer"] = CreateHammerSprite(),
                ["Crosshair"] = CreateSprite("crosshair", new Color(1f, 0.05f, 0.05f), 24, 24, false),
                ["SwingArc"] = CreateSwingArcSprite(),
                ["Ice"] = CreateIceShardSprite(),
                ["Gwasha"] = CreateGwashaVialSprite(),
                ["Coconut"] = CreateCoconutSprite(),
                ["Fog"] = CreateSprite("fog_black", new Color(0f, 0f, 0f, 0.92f), 32, 32, false),
                ["Floor"] = CreateHandDrawnWoodFloorSprite(),
                ["Wall"] = CreateHandDrawnWallSprite("tile_wall_drawn", new Color(0.23f, 0.20f, 0.16f), new Color(0.045f, 0.038f, 0.032f)),
                ["WallTop"] = CreateHandDrawnWallSprite("tile_wall_top_drawn", new Color(0.36f, 0.30f, 0.22f), new Color(0.07f, 0.055f, 0.04f)),
                ["Puddle"] = CreatePuddleSprite(),
                ["Pipe"] = CreatePipeSprite(),
                ["Bulb"] = CreateBulbSprite(),
                ["Crack"] = CreateCrackSprite(),
                ["Debris"] = CreateDebrisSprite(),
                ["Pillar"] = CreateConcreteTileSprite("concrete_pillar", new Color(0.13f, 0.13f, 0.13f), new Color(0.045f, 0.045f, 0.05f), 42, 42),
                ["Stain"] = CreateStainSprite(),
                ["EntranceMarker"] = CreateEntranceMarkerSprite(),
                ["SavePoint"] = CreateSavePointSprite(),
                ["StairsDown"] = CreateStairsSprite("map_stairs_down", false),
                ["StairsUp"] = CreateStairsSprite("map_stairs_up", true),
                ["Chest"] = CreateChestSprite(),
                ["Altar"] = CreateAltarSprite(),
                ["LockedDoorMarker"] = CreateDoorMarkerSprite("map_locked_door", new Color(0.78f, 0.57f, 0.12f)),
                ["UnlockedDoorMarker"] = CreateDoorMarkerSprite("map_unlocked_door", new Color(0.55f, 0.36f, 0.08f)),
                ["BlockedDoorMarker"] = CreateDoorMarkerSprite("map_blocked_door", new Color(0.65f, 0.12f, 0.08f)),
                ["SecretPassage"] = CreateSprite("map_secret_passage_dot", new Color(0.85f, 0.78f, 0.62f, 0.92f), 10, 10, true),
                ["Bookshelf"] = CreateBookshelfSprite(),
                ["TortureRack"] = CreateTortureRackSprite()
            };
        }

        private static Sprite CreateSprite(string name, Color color, int width, int height, bool circle)
        {
            string pngPath = $"{Sprites}/{name}.png";
            Texture2D texture = new(width, height, TextureFormat.RGBA32, false);
            Vector2 center = new(width * 0.5f, height * 0.5f);
            float radius = Mathf.Min(width, height) * 0.48f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    bool visible = !circle || Vector2.Distance(new Vector2(x, y), center) <= radius;
                    Color pixel = visible ? color : Color.clear;
                    if (visible && (x == 0 || y == 0 || x == width - 1 || y == height - 1))
                    {
                        pixel = Color.Lerp(pixel, Color.black, 0.25f);
                    }

                    texture.SetPixel(x, y, pixel);
                }
            }

            texture.Apply();
            File.WriteAllBytes(pngPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        }

        private static Sprite CreateCustomSprite(string name, int width, int height, System.Func<int, int, Color> pixelFactory)
        {
            string pngPath = $"{Sprites}/{name}.png";
            Texture2D texture = new(width, height, TextureFormat.RGBA32, false);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    texture.SetPixel(x, y, pixelFactory(x, y));
                }
            }

            texture.Apply();
            File.WriteAllBytes(pngPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 32f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(pngPath);
        }

        private static void EnsurePlayerAnimationSprites(string sourcePath)
        {
            Texture2D source = LoadTextureFromPng(sourcePath);
            if (source == null)
            {
                Debug.LogWarning($"Player animation source not found at {sourcePath}. Keeping existing player animation frames.");
                return;
            }

            if (source.width >= 1000 && source.height >= 1000)
            {
                CreatePlayerAnimationSpritesFromSheet(source);
                Object.DestroyImmediate(source);
                return;
            }

            RectInt bounds = FindOpaqueBounds(source);
            for (int frame = 0; frame < 6; frame++)
            {
                CreatePlayerAnimationSprite(source, bounds, "down", frame);
                CreatePlayerAnimationSprite(source, bounds, "up", frame);
                CreatePlayerAnimationSprite(source, bounds, "left", frame);
                CreatePlayerAnimationSprite(source, bounds, "right", frame);
                CreatePlayerAnimationSprite(source, bounds, "up_left", frame);
                CreatePlayerAnimationSprite(source, bounds, "up_right", frame);
                CreatePlayerAnimationSprite(source, bounds, "down_left", frame);
                CreatePlayerAnimationSprite(source, bounds, "down_right", frame);
            }

            Object.DestroyImmediate(source);
        }

        private static bool EnsureDirectionalPlayerAnimationSprites()
        {
            (string Direction, string Path, int FrameCount)[] sheets =
            {
                ("down", $"{SourcePlayerAnimation}/para_baixo.png", 7),
                ("up", $"{SourcePlayerAnimation}/para_cima.png", 2),
                ("left", $"{SourcePlayerAnimation}/para_esquerda.png", 7),
                ("right", $"{SourcePlayerAnimation}/Para_direita.png", 7)
            };

            for (int i = 0; i < sheets.Length; i++)
            {
                if (!File.Exists(sheets[i].Path))
                {
                    return false;
                }
            }

            for (int sheetIndex = 0; sheetIndex < sheets.Length; sheetIndex++)
            {
                Texture2D source = LoadTextureFromPng(sheets[sheetIndex].Path);
                if (source == null)
                {
                    return false;
                }

                for (int frame = 0; frame < 7; frame++)
                {
                    int sourceFrame = frame % sheets[sheetIndex].FrameCount;
                    Texture2D sprite = ExtractDirectionalFrame(source, sourceFrame, sheets[sheetIndex].FrameCount);
                    SavePlayerAnimationSprite(sprite, sheets[sheetIndex].Direction, frame);
                    Object.DestroyImmediate(sprite);
                }

                Object.DestroyImmediate(source);
            }

            return true;
        }

        private static Texture2D ExtractDirectionalFrame(Texture2D source, int frame, int frameCount)
        {
            int cellX = Mathf.RoundToInt(source.width * (frame / (float)frameCount));
            int nextCellX = Mathf.RoundToInt(source.width * ((frame + 1) / (float)frameCount));
            RectInt cell = new(cellX, 0, Mathf.Max(1, nextCellX - cellX), source.height);

            int minX = cell.width;
            int minY = cell.height;
            int maxX = 0;
            int maxY = 0;
            bool found = false;
            Color[] pixels = new Color[cell.width * cell.height];

            for (int y = 0; y < cell.height; y++)
            {
                for (int x = 0; x < cell.width; x++)
                {
                    Color pixel = source.GetPixel(cell.x + x, y);
                    int index = y * cell.width + x;
                    if (pixel.a <= 0.08f)
                    {
                        pixels[index] = Color.clear;
                        continue;
                    }

                    pixels[index] = pixel;
                    found = true;
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            if (!found)
            {
                return new Texture2D(48, 48, TextureFormat.RGBA32, false);
            }

            const int padding = 2;
            minX = Mathf.Max(0, minX - padding);
            minY = Mathf.Max(0, minY - padding);
            maxX = Mathf.Min(cell.width - 1, maxX + padding);
            maxY = Mathf.Min(cell.height - 1, maxY + padding);
            int cropWidth = maxX - minX + 1;
            int cropHeight = maxY - minY + 1;
            float scale = Mathf.Min(42f / cropWidth, 44f / cropHeight);
            int drawWidth = Mathf.Max(1, Mathf.RoundToInt(cropWidth * scale));
            int drawHeight = Mathf.Max(1, Mathf.RoundToInt(cropHeight * scale));
            Texture2D target = new(48, 48, TextureFormat.RGBA32, false);

            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 48; x++)
                {
                    target.SetPixel(x, y, Color.clear);
                }
            }

            int offsetX = (48 - drawWidth) / 2;
            int offsetY = 48 - drawHeight - 2;
            for (int y = 0; y < drawHeight; y++)
            {
                for (int x = 0; x < drawWidth; x++)
                {
                    int sourceX = minX + Mathf.Clamp(Mathf.RoundToInt(x / (float)Mathf.Max(1, drawWidth - 1) * (cropWidth - 1)), 0, cropWidth - 1);
                    int sourceY = minY + Mathf.Clamp(Mathf.RoundToInt(y / (float)Mathf.Max(1, drawHeight - 1) * (cropHeight - 1)), 0, cropHeight - 1);
                    target.SetPixel(offsetX + x, offsetY + y, pixels[sourceY * cell.width + sourceX]);
                }
            }

            target.Apply();
            return target;
        }

        private static void CreatePlayerAnimationSpritesFromSheet(Texture2D source)
        {
            string[] directions =
            {
                "up",
                "down",
                "left",
                "right",
                "up_left",
                "up_right",
                "down_left",
                "down_right"
            };
            int[] rowY = { 238, 361, 484, 606, 729, 852, 975, 1098 };
            int[] columnX = { 174, 306, 448, 590, 733, 876, 1018 };
            const int cellWidth = 128;
            const int cellHeight = 112;

            for (int directionIndex = 0; directionIndex < directions.Length; directionIndex++)
            {
                for (int frame = 0; frame < columnX.Length; frame++)
                {
                    Texture2D sprite = ExtractSheetFrame(source, new RectInt(columnX[frame], rowY[directionIndex], cellWidth, cellHeight));
                    SavePlayerAnimationSprite(sprite, directions[directionIndex], frame);
                    Object.DestroyImmediate(sprite);
                }
            }
        }

        private static Texture2D ExtractSheetFrame(Texture2D source, RectInt cell)
        {
            int minX = cell.width;
            int minY = cell.height;
            int maxX = 0;
            int maxY = 0;
            bool found = false;
            Color[] cleanPixels = new Color[cell.width * cell.height];

            for (int y = 0; y < cell.height; y++)
            {
                for (int x = 0; x < cell.width; x++)
                {
                    int sourceY = source.height - (cell.y + y) - 1;
                    Color pixel = source.GetPixel(cell.x + x, sourceY);
                    float value = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
                    bool edge = x < 10 || y < 10 || x >= cell.width - 10 || y >= cell.height - 10;
                    bool yellowBorder = edge && pixel.r > 0.58f && pixel.g > 0.42f && pixel.b < 0.32f;
                    bool grayBorder = edge && Mathf.Abs(pixel.r - pixel.g) < 0.05f && Mathf.Abs(pixel.g - pixel.b) < 0.05f && value >= 0.14f && value <= 0.38f;
                    bool background = value < 0.14f;
                    int index = y * cell.width + x;

                    if (pixel.a <= 0.06f || background || yellowBorder || grayBorder)
                    {
                        cleanPixels[index] = Color.clear;
                        continue;
                    }

                    cleanPixels[index] = pixel;
                    found = true;
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            if (!found)
            {
                return new Texture2D(48, 48, TextureFormat.RGBA32, false);
            }

            const int padding = 2;
            minX = Mathf.Max(0, minX - padding);
            minY = Mathf.Max(0, minY - padding);
            maxX = Mathf.Min(cell.width - 1, maxX + padding);
            maxY = Mathf.Min(cell.height - 1, maxY + padding);
            int cropWidth = maxX - minX + 1;
            int cropHeight = maxY - minY + 1;
            float scale = Mathf.Min(42f / cropWidth, 44f / cropHeight);
            int drawWidth = Mathf.Max(1, Mathf.RoundToInt(cropWidth * scale));
            int drawHeight = Mathf.Max(1, Mathf.RoundToInt(cropHeight * scale));
            Texture2D target = new(48, 48, TextureFormat.RGBA32, false);

            for (int y = 0; y < 48; y++)
            {
                for (int x = 0; x < 48; x++)
                {
                    target.SetPixel(x, y, Color.clear);
                }
            }

            int offsetX = (48 - drawWidth) / 2;
            int offsetYFromTop = 47 - drawHeight;
            for (int y = 0; y < drawHeight; y++)
            {
                for (int x = 0; x < drawWidth; x++)
                {
                    int sourceX = minX + Mathf.Clamp(Mathf.RoundToInt(x / (float)Mathf.Max(1, drawWidth - 1) * (cropWidth - 1)), 0, cropWidth - 1);
                    int sourceY = minY + Mathf.Clamp(Mathf.RoundToInt(y / (float)Mathf.Max(1, drawHeight - 1) * (cropHeight - 1)), 0, cropHeight - 1);
                    int targetY = 47 - (offsetYFromTop + y);
                    target.SetPixel(offsetX + x, targetY, cleanPixels[sourceY * cell.width + sourceX]);
                }
            }

            target.Apply();
            return target;
        }

        private static void SavePlayerAnimationSprite(Texture2D texture, string direction, int frame)
        {
            string pngPath = $"{PlayerAnimationSprites}/player_{direction}_{frame}.png";
            File.WriteAllBytes(pngPath, texture.EncodeToPNG());
            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 48f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static Texture2D LoadTextureFromPng(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            Texture2D texture = new(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                Object.DestroyImmediate(texture);
                return null;
            }

            texture.filterMode = FilterMode.Point;
            return texture;
        }

        private static RectInt FindOpaqueBounds(Texture2D texture)
        {
            int minX = texture.width;
            int minY = texture.height;
            int maxX = 0;
            int maxY = 0;
            bool found = false;
            int edgeInset = Mathf.RoundToInt(Mathf.Min(texture.width, texture.height) * 0.16f);

            for (int y = edgeInset; y < texture.height - edgeInset; y++)
            {
                for (int x = edgeInset; x < texture.width - edgeInset; x++)
                {
                    Color pixel = texture.GetPixel(x, y);
                    float value = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
                    if (pixel.a <= 0.08f || value <= 0.16f)
                    {
                        continue;
                    }

                    found = true;
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            if (!found)
            {
                return new RectInt(0, 0, texture.width, texture.height);
            }

            const int padding = 4;
            minX = Mathf.Max(0, minX - padding);
            minY = Mathf.Max(0, minY - padding);
            maxX = Mathf.Min(texture.width - 1, maxX + padding);
            maxY = Mathf.Min(texture.height - 1, maxY + padding);
            return new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1);
        }

        private static void CreatePlayerAnimationSprite(Texture2D source, RectInt bounds, string direction, int frame)
        {
            const int size = 48;
            string pngPath = $"{PlayerAnimationSprites}/player_{direction}_{frame}.png";
            Texture2D texture = new(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    texture.SetPixel(x, y, Color.clear);
                }
            }

            DrawPlayerFrameFromSource(source, bounds, texture, direction, frame);
            texture.Apply();
            File.WriteAllBytes(pngPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(pngPath, ImportAssetOptions.ForceUpdate);

            TextureImporter importer = (TextureImporter)AssetImporter.GetAtPath(pngPath);
            importer.textureType = TextureImporterType.Sprite;
            importer.spritePixelsPerUnit = 48f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static void DrawPlayerFrameFromSource(Texture2D source, RectInt bounds, Texture2D target, string direction, int frame)
        {
            int bob = frame is 2 or 3 ? 1 : 0;
            int stride = frame switch
            {
                1 => -1,
                2 => -2,
                4 => 2,
                5 => 1,
                _ => 0
            };

            float scaleX = direction == "side" ? 0.82f : 1f;
            float scaleY = direction == "up" ? 0.96f : 1f;
            int drawWidth = Mathf.Max(1, Mathf.RoundToInt(36f * scaleX));
            int drawHeight = Mathf.Max(1, Mathf.RoundToInt(44f * scaleY));
            int offsetX = (48 - drawWidth) / 2 + Mathf.RoundToInt(stride * 0.45f);
            int offsetY = 2 + bob;

            for (int y = 0; y < drawHeight; y++)
            {
                for (int x = 0; x < drawWidth; x++)
                {
                    float u = drawWidth <= 1 ? 0f : x / (float)(drawWidth - 1);
                    float v = drawHeight <= 1 ? 0f : y / (float)(drawHeight - 1);
                    int sourceX = bounds.xMin + Mathf.Clamp(Mathf.RoundToInt(u * (bounds.width - 1)), 0, bounds.width - 1);
                    int sourceY = bounds.yMin + Mathf.Clamp(Mathf.RoundToInt(v * (bounds.height - 1)), 0, bounds.height - 1);
                    Color pixel = source.GetPixel(sourceX, sourceY);
                    float value = Mathf.Max(pixel.r, Mathf.Max(pixel.g, pixel.b));
                    if (pixel.a <= 0.08f || value <= 0.08f)
                    {
                        continue;
                    }

                    if (direction == "up")
                    {
                        pixel = Color.Lerp(pixel, new Color(0.05f, 0.035f, 0.03f, pixel.a), 0.22f);
                    }

                    int targetX = offsetX + x;
                    int targetY = offsetY + y;
                    if (targetX >= 0 && targetX < target.width && targetY >= 0 && targetY < target.height)
                    {
                        target.SetPixel(targetX, targetY, pixel);
                    }
                }
            }
        }

        private static Sprite CreateConcreteTileSprite(string name, Color baseColor, Color crackColor, int width = 32, int height = 32)
        {
            return CreateCustomSprite(name, width, height, (x, y) =>
            {
                float edge = x == 0 || y == 0 || x == width - 1 || y == height - 1 ? 0.25f : 0f;
                float noise = Mathf.PerlinNoise(x * 0.21f, y * 0.21f) * 0.12f;
                bool crack = (x + y * 2) % 19 == 0 || (x * 3 - y) % 37 == 0;
                Color color = crack ? crackColor : Color.Lerp(baseColor, Color.white, noise);
                return Color.Lerp(color, Color.black, edge);
            });
        }

        private static Sprite CreateHandDrawnWoodFloorSprite()
        {
            return CreateCustomSprite("tile_wood_floor_drawn", 32, 32, (x, y) =>
            {
                int tileX = x / 16;
                int tileY = y / 16;
                int localX = x % 16;
                int localY = y % 16;
                float noise = Mathf.PerlinNoise(x * 0.23f, y * 0.23f) * 0.20f;
                Color baseStone = (tileX + tileY) % 2 == 0
                    ? new Color(0.31f, 0.29f, 0.24f)
                    : new Color(0.25f, 0.23f, 0.19f);
                Color color = Color.Lerp(baseStone, new Color(0.50f, 0.43f, 0.32f), noise);
                bool grout = localX == 0 || localY == 0 || localX == 15 || localY == 15;
                bool crack = Mathf.Abs(localY - 4 - Mathf.Sin(localX * 0.55f + tileY) * 2f) < 0.8f && localX > 3 && localX < 14;
                bool oldStain = Vector2.Distance(new Vector2(localX, localY), new Vector2(11f, 5f)) < 3.4f && (x + y) % 3 != 0;

                if (grout || crack)
                {
                    color = new Color(0.035f, 0.032f, 0.030f);
                }

                if (oldStain)
                {
                    color = Color.Lerp(color, new Color(0.18f, 0.035f, 0.028f), 0.55f);
                }

                if ((x * 5 + y * 11) % 43 == 0)
                {
                    color = Color.Lerp(color, Color.black, 0.42f);
                }

                return color;
            });
        }

        private static Sprite CreateHandDrawnWallSprite(string name, Color baseColor, Color inkColor)
        {
            return CreateCustomSprite(name, 32, 32, (x, y) =>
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
                    color = Color.Lerp(color, new Color(0.62f, 0.52f, 0.38f), 0.25f);
                }

                if (outline || blockSeam || verticalCrack || speck)
                {
                    color = inkColor;
                }

                return color;
            });
        }

        private static Sprite CreateSwingArcSprite()
        {
            return CreateCustomSprite("hammer_swing_arc", 72, 72, (x, y) =>
            {
                Vector2 center = new(12f, 36f);
                Vector2 p = new(x, y);
                Vector2 dir = p - center;
                float distance = dir.magnitude;
                if (distance < 22f || distance > 34f)
                {
                    return Color.clear;
                }

                float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                if (angle < -58f || angle > 58f)
                {
                    return Color.clear;
                }

                float alpha = Mathf.InverseLerp(34f, 22f, distance) * 0.65f + 0.2f;
                return new Color(1f, 0.82f, 0.22f, alpha);
            });
        }

        private static Sprite CreateHammerSprite()
        {
            return CreateCustomSprite("hammer", 32, 16, (x, y) =>
            {
                Color outline = new(0.035f, 0.025f, 0.02f, 1f);
                Color metalDark = new(0.42f, 0.42f, 0.4f, 1f);
                Color metal = new(0.78f, 0.76f, 0.68f, 1f);
                Color metalLight = new(0.95f, 0.92f, 0.78f, 1f);
                Color handle = new(0.56f, 0.28f, 0.1f, 1f);
                Color handleLight = new(0.78f, 0.43f, 0.16f, 1f);
                Color grip = new(0.13f, 0.07f, 0.035f, 1f);

                bool handleOutline = x >= 6 && x <= 25 && y >= 6 && y <= 9;
                bool handleCore = x >= 7 && x <= 24 && y >= 7 && y <= 8;
                bool pommel = x >= 4 && x <= 6 && y >= 5 && y <= 10;
                bool headOutline = x >= 22 && x <= 30 && y >= 3 && y <= 12;
                bool head = x >= 23 && x <= 29 && y >= 4 && y <= 11;
                bool clawTop = x >= 27 && x <= 31 && y >= 11 && y <= 14;
                bool clawBottom = x >= 27 && x <= 31 && y >= 1 && y <= 4;

                if (clawTop || clawBottom)
                {
                    return x >= 30 ? outline : metalDark;
                }

                if (headOutline)
                {
                    if (!head)
                    {
                        return outline;
                    }

                    return y >= 9 || x <= 24 ? metalLight : metal;
                }

                if (pommel)
                {
                    return x == 4 || y == 5 || y == 10 ? outline : grip;
                }

                if (handleOutline)
                {
                    if (!handleCore)
                    {
                        return outline;
                    }

                    bool band = x == 10 || x == 15 || x == 20;
                    return band ? grip : y == 8 ? handleLight : handle;
                }

                return Color.clear;
            });
        }

        private static Sprite CreatePuddleSprite()
        {
            return CreateCustomSprite("tile_puddle", 32, 32, (x, y) =>
            {
                Vector2 center = new(16f, 16f);
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float ripple = Mathf.Abs(Mathf.Sin((x + y) * 0.35f)) * 0.08f;
                if (distance > 15f - ripple * 20f)
                {
                    return Color.clear;
                }

                return new Color(0.025f + ripple, 0.10f + ripple, 0.16f + ripple, 0.78f);
            });
        }

        private static Sprite CreateIceShardSprite()
        {
            return CreateCustomSprite("item_pedaco_de_gelo", 32, 32, (x, y) =>
            {
                Vector2 p = new(x, y);
                Vector2 a = new(16f, 2f);
                Vector2 b = new(6f, 27f);
                Vector2 c = new(25f, 24f);
                float area = Edge(a, b, c);
                float w0 = Edge(b, c, p) / area;
                float w1 = Edge(c, a, p) / area;
                float w2 = Edge(a, b, p) / area;
                bool inside = w0 >= 0f && w1 >= 0f && w2 >= 0f;
                if (!inside)
                {
                    return Color.clear;
                }

                float highlight = x < 15 ? 0.22f : 0.05f;
                bool edge = w0 < 0.08f || w1 < 0.08f || w2 < 0.08f;
                Color color = new(0.24f + highlight, 0.78f + highlight, 1f, 0.95f);
                return edge ? Color.white : color;
            });
        }

        private static Sprite CreateGwashaVialSprite()
        {
            return CreateCustomSprite("item_gwasha_vial", 32, 32, (x, y) =>
            {
                bool neck = x >= 12 && x <= 19 && y >= 21 && y <= 29;
                bool body = x >= 8 && x <= 23 && y >= 5 && y <= 22;
                if (!neck && !body)
                {
                    return Color.clear;
                }

                bool glassEdge = x == 8 || x == 23 || y == 5 || y == 22 || x == 12 || x == 19 || y == 29;
                if (glassEdge)
                {
                    return new Color(0.02f, 0.025f, 0.025f, 1f);
                }

                bool liquid = body && y <= 16;
                if (liquid)
                {
                    float shimmer = Mathf.PerlinNoise(x * 0.55f, y * 0.55f) * 0.25f;
                    return new Color(0.02f, 0.45f + shimmer, 0.12f, 0.96f);
                }

                return new Color(0.02f, 0.08f, 0.055f, 0.78f);
            });
        }

        private static Sprite CreateCoconutSprite()
        {
            return CreateCustomSprite("item_agua_de_coco", 32, 32, (x, y) =>
            {
                Vector2 center = new(16f, 15f);
                float distance = Vector2.Distance(new Vector2(x, y), center);
                if (distance > 12f)
                {
                    return Color.clear;
                }

                bool cutTop = y > 21 && x > 11 && x < 21;
                if (cutTop)
                {
                    return new Color(0.92f, 0.78f, 0.48f, 1f);
                }

                float grain = Mathf.PerlinNoise(x * 0.35f, y * 0.35f) * 0.18f;
                bool edge = distance > 10.5f;
                Color shell = Color.Lerp(new Color(0.36f, 0.18f, 0.055f), new Color(0.62f, 0.36f, 0.12f), grain);
                return edge ? Color.Lerp(shell, Color.black, 0.35f) : shell;
            });
        }

        private static float Edge(Vector2 a, Vector2 b, Vector2 c)
        {
            return (c.x - a.x) * (b.y - a.y) - (c.y - a.y) * (b.x - a.x);
        }

        private static Sprite CreatePipeSprite()
        {
            return CreateCustomSprite("exposed_pipe", 72, 14, (x, y) =>
            {
                if (y < 3 || y > 10)
                {
                    return Color.clear;
                }

                bool joint = x % 24 < 3;
                Color baseColor = joint ? new Color(0.33f, 0.32f, 0.30f) : new Color(0.22f, 0.23f, 0.22f);
                if (y == 3 || y == 10)
                {
                    baseColor = Color.Lerp(baseColor, Color.black, 0.35f);
                }

                return baseColor;
            });
        }

        private static Sprite CreateBulbSprite()
        {
            return CreateCustomSprite("bare_bulb", 24, 32, (x, y) =>
            {
                if (x is >= 10 and <= 13 && y > 18)
                {
                    return new Color(0.12f, 0.12f, 0.12f, 1f);
                }

                Vector2 bulbCenter = new(12f, 13f);
                float distance = Vector2.Distance(new Vector2(x, y), bulbCenter);
                if (distance <= 8f)
                {
                    float glow = 1f - distance / 8f;
                    return new Color(1f, 0.82f, 0.35f, 0.65f + glow * 0.35f);
                }

                return Color.clear;
            });
        }

        private static Sprite CreateCrackSprite()
        {
            return CreateCustomSprite("floor_crack", 48, 24, (x, y) =>
            {
                int centerLine = 12 + Mathf.RoundToInt(Mathf.Sin(x * 0.32f) * 4f);
                bool main = Mathf.Abs(y - centerLine) <= 1;
                bool branch = x > 12 && x < 32 && Mathf.Abs(y - (centerLine + x / 5 - 5)) <= 1;
                return main || branch ? new Color(0.015f, 0.015f, 0.018f, 0.92f) : Color.clear;
            });
        }

        private static Sprite CreateDebrisSprite()
        {
            return CreateCustomSprite("debris_pile", 32, 26, (x, y) =>
            {
                float n = Mathf.PerlinNoise(x * 0.4f, y * 0.4f);
                bool visible = n > 0.52f && y < 20;
                if (!visible)
                {
                    return Color.clear;
                }

                return Color.Lerp(new Color(0.07f, 0.065f, 0.06f), new Color(0.22f, 0.20f, 0.18f), n);
            });
        }

        private static Sprite CreateStainSprite()
        {
            return CreateCustomSprite("wall_stain", 38, 44, (x, y) =>
            {
                Vector2 center = new(19f, 24f);
                float distance = Vector2.Distance(new Vector2(x, y), center);
                float noise = Mathf.PerlinNoise(x * 0.17f, y * 0.17f);
                if (distance > 18f + noise * 5f)
                {
                    return Color.clear;
                }

                float alpha = Mathf.Clamp01(0.6f - distance / 36f + noise * 0.25f);
                return new Color(0.01f, 0.018f, 0.012f, alpha);
            });
        }

        private static Sprite CreateEntranceMarkerSprite()
        {
            return CreateCustomSprite("map_entrance_marker", 32, 32, (x, y) =>
            {
                bool triangle = y > 5 && y < 28 && Mathf.Abs(x - 16) < (y - 4) * 0.45f;
                bool edge = triangle && (Mathf.Abs(x - 16) > (y - 4) * 0.45f - 1.5f || y > 25);
                return triangle ? (edge ? Color.white : new Color(0.78f, 0.78f, 0.76f, 1f)) : Color.clear;
            });
        }

        private static Sprite CreateSavePointSprite()
        {
            return CreateCustomSprite("map_save_point", 32, 32, (x, y) =>
            {
                Vector2 center = new(16f, 15f);
                float distance = Vector2.Distance(new Vector2(x, y), center);
                bool bowl = distance < 10f && y < 18;
                bool flame = Mathf.Abs(x - 16) < 4f - Mathf.Abs(y - 21) * 0.35f && y >= 15 && y <= 27;
                if (flame)
                {
                    return new Color(0.1f, 0.65f, 1f, 0.95f);
                }

                return bowl ? new Color(0.08f, 0.16f, 0.20f, 0.95f) : Color.clear;
            });
        }

        private static Sprite CreateStairsSprite(string name, bool up)
        {
            return CreateCustomSprite(name, 34, 34, (x, y) =>
            {
                bool rail = x is >= 7 and <= 9 || x is >= 25 and <= 27;
                bool step = y % 6 <= 1 && y > 5 && y < 29;
                bool arrow = up
                    ? y > 23 && Mathf.Abs(x - 17) < (34 - y) * 0.6f
                    : y < 11 && Mathf.Abs(x - 17) < y * 0.55f;
                if (arrow)
                {
                    return new Color(0.72f, 0.55f, 0.25f, 1f);
                }

                return rail || step ? new Color(0.42f, 0.33f, 0.22f, 1f) : Color.clear;
            });
        }

        private static Sprite CreateChestSprite()
        {
            return CreateCustomSprite("map_chest", 38, 28, (x, y) =>
            {
                bool body = x >= 4 && x <= 33 && y >= 5 && y <= 22;
                if (!body)
                {
                    return Color.clear;
                }

                bool trim = x <= 6 || x >= 31 || y <= 7 || y >= 20 || x is >= 17 and <= 20;
                return trim ? new Color(0.78f, 0.58f, 0.15f, 1f) : new Color(0.22f, 0.11f, 0.035f, 1f);
            });
        }

        private static Sprite CreateAltarSprite()
        {
            return CreateCustomSprite("map_altar", 48, 48, (x, y) =>
            {
                Vector2 center = new(24f, 24f);
                float distance = Vector2.Distance(new Vector2(x, y), center);
                bool ring = distance > 14f && distance < 17f;
                bool spokes = Mathf.Abs(x - 24) <= 1 || Mathf.Abs(y - 24) <= 1 || Mathf.Abs(x - y) <= 1 || Mathf.Abs((47 - x) - y) <= 1;
                bool core = distance < 5f;
                if (ring || core || (spokes && distance < 18f))
                {
                    return new Color(0.62f, 0.08f, 0.035f, 1f);
                }

                return Color.clear;
            });
        }

        private static Sprite CreateDoorMarkerSprite(string name, Color color)
        {
            return CreateCustomSprite(name, 24, 36, (x, y) =>
            {
                bool frame = x is >= 5 and <= 18 && y is >= 4 and <= 30;
                if (!frame)
                {
                    return Color.clear;
                }

                bool border = x <= 7 || x >= 16 || y <= 6 || y >= 28;
                bool lockDot = x is >= 11 and <= 13 && y is >= 15 and <= 17;
                return border || lockDot ? color : new Color(0.04f, 0.025f, 0.015f, 0.95f);
            });
        }

        private static Sprite CreateBookshelfSprite()
        {
            return CreateCustomSprite("map_bookshelf", 54, 28, (x, y) =>
            {
                bool body = x >= 2 && x <= 51 && y >= 4 && y <= 24;
                if (!body)
                {
                    return Color.clear;
                }

                bool frame = x <= 4 || x >= 49 || y <= 6 || y >= 22 || y is >= 14 and <= 15;
                bool book = x % 7 <= 2 && !frame;
                if (frame)
                {
                    return new Color(0.18f, 0.09f, 0.035f, 1f);
                }

                return book ? new Color(0.28f, 0.17f, 0.08f, 1f) : new Color(0.06f, 0.035f, 0.018f, 1f);
            });
        }

        private static Sprite CreateTortureRackSprite()
        {
            return CreateCustomSprite("map_torture_rack", 56, 30, (x, y) =>
            {
                bool plank = y is >= 11 and <= 18 && x >= 4 && x <= 51;
                bool legs = (x is >= 8 and <= 10 || x is >= 45 and <= 47) && y >= 3 && y <= 26;
                bool straps = (x is >= 20 and <= 22 || x is >= 34 and <= 36) && y >= 8 && y <= 22;
                if (straps)
                {
                    return new Color(0.02f, 0.015f, 0.012f, 1f);
                }

                return plank || legs ? new Color(0.20f, 0.11f, 0.055f, 1f) : Color.clear;
            });
        }

        private static Dictionary<string, TileBase> CreateTiles(IReadOnlyDictionary<string, Sprite> sprites)
        {
            return new Dictionary<string, TileBase>
            {
                ["Floor"] = CreateTile("FloorTile", sprites["Floor"]),
                ["Wall"] = CreateTile("WallTile", sprites["Wall"]),
                ["WallTop"] = CreateTile("WallTopTile", sprites["WallTop"]),
                ["Puddle"] = CreateTile("PuddleTile", sprites["Puddle"])
            };
        }

        private static TileBase CreateTile(string name, Sprite sprite)
        {
            string path = $"{Tiles}/{name}.asset";
            Tile tile = ScriptableObject.CreateInstance<Tile>();
            tile.sprite = sprite;
            tile.color = Color.white;
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(tile, path);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            return AssetDatabase.LoadAssetAtPath<TileBase>(path);
        }

        private static GameObject CreatePlayerPrefab(Sprite playerSprite, Sprite aimSprite, Sprite swingArcSprite, GameObject hammerPrefab)
        {
            GameObject root = new("Player");
            root.tag = "Player";
            SpriteRenderer bodyRenderer = root.AddComponent<SpriteRenderer>();
            bodyRenderer.sprite = playerSprite;
            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.38f;
            AudioSource footstepSource = root.AddComponent<AudioSource>();
            PlayerController controller = root.AddComponent<PlayerController>();
            PlayerHealth health = root.AddComponent<PlayerHealth>();
            HammerThrow thrower = root.AddComponent<HammerThrow>();

            GameObject crosshair = new("AimIndicator");
            crosshair.transform.SetParent(root.transform);
            crosshair.transform.localPosition = Vector3.right * 0.75f;
            SpriteRenderer aimRenderer = crosshair.AddComponent<SpriteRenderer>();
            aimRenderer.sprite = aimSprite;
            aimRenderer.size = new Vector2(1f, 0.5f);
            aimRenderer.sortingOrder = 24;

            GameObject swingArc = new("HammerSwingArc");
            swingArc.transform.SetParent(root.transform);
            swingArc.transform.localPosition = Vector3.right * 0.75f;
            SpriteRenderer swingRenderer = swingArc.AddComponent<SpriteRenderer>();
            swingRenderer.sprite = swingArcSprite;
            swingRenderer.sortingOrder = 15;
            swingRenderer.enabled = false;

            GameObject playerLightObject = new("PlayerLight");
            playerLightObject.transform.SetParent(root.transform);
            playerLightObject.transform.localPosition = Vector3.zero;
            Light2D playerLight = playerLightObject.AddComponent<Light2D>();
            playerLight.lightType = Light2D.LightType.Point;
            playerLight.color = new Color(1f, 0.78f, 0.42f);
            playerLight.intensity = 1.75f;
            playerLight.pointLightOuterRadius = 8.2f;
            playerLight.pointLightInnerRadius = 2.1f;

            SetObject(controller, "aimIndicator", crosshair.transform);
            SetObject(controller, "footstepSource", footstepSource);
            SetObject(controller, "bodyRenderer", bodyRenderer);
            SetObject(thrower, "controller", controller);
            SetObject(thrower, "swingRenderer", swingRenderer);
            SetObject(thrower, "hammerProjectilePrefab", hammerPrefab.GetComponent<HammerProjectile>());
            SetFloat(thrower, "projectileSpeed", 10f);
            SetFloat(thrower, "passiveRefillSeconds", 0.6f);
            SetFloat(thrower, "fireCooldownSeconds", 0.18f);
            SetFloat(thrower, "spawnForwardOffset", 0.85f);
            SetFloat(thrower, "swingRange", 1.45f);
            SetFloat(thrower, "swingArcDegrees", 115f);
            SetFloat(thrower, "swingCooldownSeconds", 0.42f);
            SetInt(thrower, "swingDamage", 1);
            SetInt(thrower, "maxAmmo", 12);
            SetInt(thrower, "poolSize", 18);
            _ = health;

            return SavePrefab(root, $"{Prefabs}/Player.prefab");
        }

        private static GameObject CreateHammerPrefab(Sprite sprite)
        {
            GameObject root = new("HammerProjectile");
            root.AddComponent<SpriteRenderer>().sprite = sprite;
            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            CapsuleCollider2D collider = root.AddComponent<CapsuleCollider2D>();
            collider.direction = CapsuleDirection2D.Horizontal;
            collider.isTrigger = true;
            HammerProjectile hammer = root.AddComponent<HammerProjectile>();
            SetLayerMask(hammer, "wallLayer", LayerMask.GetMask("Wall"));
            return SavePrefab(root, $"{Prefabs}/HammerProjectile.prefab");
        }

        private static GameObject CreateEnemyPrefab<T>(string name, Sprite sprite, int maxHealth, float moveSpeed, int damage) where T : EnemyBase
        {
            GameObject root = new(name);
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 20;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.42f;

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            T behavior = root.AddComponent<T>();
            EntityLabyrinthLimiter limiter = root.AddComponent<EntityLabyrinthLimiter>();

            SetInt(health, "maxHealth", maxHealth);
            SetFloat(behavior, "moveSpeed", moveSpeed);
            SetInt(behavior, "contactDamage", damage);
            SetFloat(behavior, "detectionRange", 18f);
            SetFloat(behavior, "stopDistance", 1.05f);
            SetFloat(behavior, "attackRange", 1.15f);
            SetFloat(behavior, "attackCooldown", 0.85f);
            SetLayer(root, "Entity");
            root.tag = "Enemy";
            _ = limiter;
            return SavePrefab(root, $"{Prefabs}/{name}.prefab");
        }

        private static GameObject CreateBossPrefab(Sprite sprite)
        {
            GameObject root = new("Boss");
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 20;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.radius = 0.42f;

            BossHealth health = root.AddComponent<BossHealth>();
            BossController controller = root.AddComponent<BossController>();
            EntityLabyrinthLimiter limiter = root.AddComponent<EntityLabyrinthLimiter>();

            root.transform.localScale = new Vector3(2f, 2f, 1f);
            SetLayer(root, "Entity");
            root.tag = "Boss";

            SetInt(health, "maxHealth", 45);
            SetFloat(health, "deathEffectLifetime", 3f);
            SetFloat(controller, "moveSpeed", 1.25f);
            SetFloat(controller, "phaseTwoSpeedMultiplier", 1.45f);
            SetFloat(controller, "stopDistance", 1.35f);
            SetInt(controller, "meleeDamage", 10);
            SetFloat(controller, "meleeCooldown", 1f);
            SetFloat(controller, "chargeTriggerMinDistance", 3.2f);
            SetFloat(controller, "chargeTriggerMaxDistance", 8f);
            SetFloat(controller, "chargeWindupSeconds", 1.1f);
            SetFloat(controller, "chargeSpeed", 9f);
            SetFloat(controller, "chargeDuration", 0.32f);
            SetFloat(controller, "chargeCooldown", 4.2f);
            SetInt(controller, "chargeDamage", 22);
            SetFloat(controller, "screamRadius", 4.4f);
            SetFloat(controller, "screamCooldown", 5.5f);
            SetInt(controller, "screamDamage", 9);
            SetFloat(controller, "screamSlowSeconds", 1.7f);
            SetFloat(controller, "shadowCooldown", 3.8f);
            SetFloat(controller, "shadowDelay", 0.8f);
            SetFloat(controller, "shadowRadius", 2.3f);
            SetInt(controller, "shadowDamage", 16);
            _ = limiter;

            return SavePrefab(root, $"{Prefabs}/Boss.prefab");
        }

        private static GameObject CreateItemPrefab(string name, Sprite sprite, ItemType type, Color lightColor)
        {
            GameObject root = new(name);
            root.AddComponent<SpriteRenderer>().sprite = sprite;
            CircleCollider2D collider = root.AddComponent<CircleCollider2D>();
            collider.isTrigger = true;
            ItemPickup pickup = root.AddComponent<ItemPickup>();
            GameObject lightObject = new("Aura");
            lightObject.transform.SetParent(root.transform);
            lightObject.transform.localPosition = Vector3.zero;
            Light2D light = lightObject.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = lightColor;
            light.intensity = 0.8f;
            light.pointLightOuterRadius = 2.2f;
            SetEnum(pickup, "itemType", (int)type);
            SetObject(pickup, "auraLight", light);
            return SavePrefab(root, $"{Prefabs}/{name}.prefab");
        }

        private static GameObject CreateFogPrefab(Sprite sprite)
        {
            GameObject root = new("FogOfWar");
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 50;
            return SavePrefab(root, $"{Prefabs}/FogOfWar.prefab");
        }

        private static GameObject CreateDecorationPrefab(string name, Sprite sprite, int sortingOrder)
        {
            GameObject root = new(name);
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = sortingOrder;
            return SavePrefab(root, $"{Prefabs}/{name}.prefab");
        }

        private static GameObject CreateMapLightPrefab(string name, Sprite sprite, Color lightColor, float radius)
        {
            GameObject root = new(name);
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 12;
            Light2D light = root.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = lightColor;
            light.intensity = 0.85f;
            light.pointLightInnerRadius = 0.2f;
            light.pointLightOuterRadius = radius;
            return SavePrefab(root, $"{Prefabs}/{name}.prefab");
        }

        private static GameObject CreateHangingBulbPrefab(Sprite sprite)
        {
            GameObject root = new("HangingBareBulb");
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 7;

            Light2D light = root.AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Point;
            light.color = new Color(1f, 0.72f, 0.32f);
            light.intensity = 0.85f;
            light.pointLightInnerRadius = 0.45f;
            light.pointLightOuterRadius = 3.6f;
            root.AddComponent<DungeonLightFlicker>();
            return SavePrefab(root, $"{Prefabs}/HangingBareBulb.prefab");
        }

        private static GameObject CreateConcretePillarPrefab(Sprite sprite)
        {
            GameObject root = new("ConcretePillar");
            SpriteRenderer renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = 8;
            BoxCollider2D collider = root.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.85f, 0.85f);
            root.layer = LayerMask.NameToLayer("Wall") >= 0 ? LayerMask.NameToLayer("Wall") : 0;
            return SavePrefab(root, $"{Prefabs}/ConcretePillar.prefab");
        }

        private static Sprite CreateTitleBackgroundSprite()
        {
            return CreateCustomSprite("title_screen_background", 320, 180, (x, y) =>
            {
                float nx = x / 319f;
                float ny = y / 179f;
                float center = Mathf.Abs(nx - 0.5f);
                float corridor = Mathf.Clamp01(1f - center * 2.7f);
                float floorGlow = Mathf.Clamp01(1f - Mathf.Abs(ny - 0.22f) * 4.2f) * corridor;
                float ceilingGlow = Mathf.Clamp01(1f - Mathf.Abs(ny - 0.68f) * 5f) * corridor * 0.38f;
                float noise = Mathf.PerlinNoise(x * 0.065f, y * 0.075f) * 0.10f;
                Color baseColor = Color.Lerp(new Color(0.008f, 0.008f, 0.007f), new Color(0.10f, 0.095f, 0.080f), floorGlow + ceilingGlow + noise);

                bool wallLine = Mathf.Abs(center - (0.18f + ny * 0.22f)) < 0.006f && ny > 0.12f && ny < 0.88f;
                bool tileLine = ny < 0.36f && (x + Mathf.RoundToInt(y * 1.8f)) % 24 == 0;
                bool doorGap = (x == 96 || x == 224) && y > 42 && y < 128;
                bool ceilingLamp = Mathf.Abs(nx - 0.5f) < 0.018f && y > 108 && y < 116;

                if (wallLine || doorGap)
                {
                    baseColor = Color.Lerp(baseColor, new Color(0.42f, 0.40f, 0.34f), 0.55f);
                }

                if (tileLine)
                {
                    baseColor = Color.Lerp(baseColor, new Color(0.30f, 0.29f, 0.25f), 0.35f);
                }

                if (ceilingLamp)
                {
                    baseColor = new Color(1f, 0.66f, 0.22f);
                }

                float vignette = Mathf.Clamp01(center * 1.65f + Mathf.Abs(ny - 0.5f) * 0.72f);
                return Color.Lerp(baseColor, Color.black, vignette);
            });
        }

        private static Sprite CreateUiGradientSprite(string name, Color left, Color right)
        {
            return CreateCustomSprite(name, 32, 8, (x, _) => Color.Lerp(left, right, x / 31f));
        }

        private static void StyleTitleButton(Button button, Color background, Color labelColor)
        {
            Image image = button.GetComponent<Image>();
            if (image != null)
            {
                image.color = background;
                image.sprite = CreateUiGradientSprite(button.name + "_Gradient", background, Color.Lerp(background, Color.red, 0.22f));
            }

            Text label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontSize = 30;
                label.color = labelColor;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 22;
                label.resizeTextMaxSize = 30;
            }
        }

        private static void CreateTitleScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "TitleScene";
            CreateEventSystem();
            CreateRuntimeManagers();

            Canvas canvas = CreateCanvas("TitleCanvas");
            GameObject background = CreatePanel("TitleBackground", canvas.transform, new Color(0.012f, 0.010f, 0.009f, 1f), Vector2.zero, new Vector2(1920f, 1080f));
            Image backgroundImage = background.GetComponent<Image>();
            backgroundImage.sprite = CreateTitleBackgroundSprite();

            CreatePanel("TitleVignetteTop", canvas.transform, new Color(0f, 0f, 0f, 0.62f), new Vector2(0f, 430f), new Vector2(1920f, 300f));
            CreatePanel("TitleVignetteBottom", canvas.transform, new Color(0f, 0f, 0f, 0.74f), new Vector2(0f, -438f), new Vector2(1920f, 320f));
            CreatePanel("TitleLeftShadow", canvas.transform, new Color(0f, 0f, 0f, 0.35f), new Vector2(-760f, 0f), new Vector2(420f, 1080f));
            CreatePanel("TitleRightShadow", canvas.transform, new Color(0f, 0f, 0f, 0.35f), new Vector2(760f, 0f), new Vector2(420f, 1080f));

            Text title = CreateText("SUB5 HELL", canvas.transform, "SUB5 HELL", 160, Color.red, new Vector2(0f, 190f), new Vector2(1200f, 210f), TextAnchor.MiddleCenter);
            CanvasGroup titleGroup = title.gameObject.AddComponent<CanvasGroup>();
            Text red = CreateText("TitleRedGlitch", canvas.transform, "SUB5 HELL", 160, new Color(1f, 0f, 0f, 0.5f), new Vector2(5f, 190f), new Vector2(1200f, 210f), TextAnchor.MiddleCenter);
            Text cyan = CreateText("TitleCyanGlitch", canvas.transform, "SUB5 HELL", 160, new Color(0f, 0.8f, 1f, 0.35f), new Vector2(-5f, 190f), new Vector2(1200f, 210f), TextAnchor.MiddleCenter);
            CreateText("Subtitle", canvas.transform, "ascend from sub5 basement", 30, new Color(0.88f, 0.84f, 0.74f, 1f), new Vector2(0f, 58f), new Vector2(900f, 70f), TextAnchor.MiddleCenter);

            GameObject menuPanel = CreatePanel("MainMenuPanel", canvas.transform, new Color(0.015f, 0.012f, 0.010f, 0.84f), new Vector2(0f, -150f), new Vector2(430f, 250f));
            Image panelImage = menuPanel.GetComponent<Image>();
            panelImage.sprite = CreateUiGradientSprite("TitleMenuPanelGradient", new Color(0.012f, 0.009f, 0.007f, 0.92f), new Color(0.12f, 0.035f, 0.025f, 0.92f));
            CreatePanel("MenuTopLine", menuPanel.transform, new Color(1f, 0.1f, 0.04f, 0.75f), new Vector2(0f, 98f), new Vector2(350f, 3f));
            CreatePanel("MenuBottomLine", menuPanel.transform, new Color(0.75f, 0.38f, 0.10f, 0.55f), new Vector2(0f, -98f), new Vector2(350f, 2f));

            Button startButton = CreateButton("StartButton", menuPanel.transform, "START", new Vector2(0f, 38f), new Vector2(270f, 70f));
            Button quitButton = CreateButton("QuitButton", menuPanel.transform, "QUIT", new Vector2(0f, -52f), new Vector2(270f, 70f));
            Image glow = CreatePanel("ButtonGlow", startButton.transform, new Color(1f, 0f, 0f, 0f), Vector2.zero, new Vector2(314f, 90f)).GetComponent<Image>();
            glow.transform.SetAsFirstSibling();
            StyleTitleButton(startButton, new Color(0.17f, 0.025f, 0.020f, 1f), new Color(1f, 0.68f, 0.20f, 1f));
            StyleTitleButton(quitButton, new Color(0.055f, 0.045f, 0.038f, 1f), new Color(0.86f, 0.78f, 0.66f, 1f));

            TitleScreen screen = canvas.gameObject.AddComponent<TitleScreen>();
            SetObject(screen, "titleGroup", titleGroup);
            SetObject(screen, "redGlitchText", red.rectTransform);
            SetObject(screen, "cyanGlitchText", cyan.rectTransform);
            SetObject(screen, "startButton", startButton);
            SetObject(screen, "quitButton", quitButton);
            SetObject(screen, "buttonGlow", glow);
            SetString(screen, "gameSceneName", "GameScene");
            EditorSceneManager.SaveScene(scene, $"{Scenes}/TitleScene.unity");
        }

        private static void CreateGameScene(
            GameObject playerPrefab,
            GameObject[] enemyPrefabs,
            GameObject bossPrefab,
            GameObject icePrefab,
            GameObject gwashaPrefab,
            GameObject coconutPrefab,
            GameObject fogPrefab,
            GameObject pipePrefab,
            GameObject bulbPrefab,
            GameObject crackPrefab,
            GameObject debrisPrefab,
            GameObject pillarPrefab,
            GameObject stainPrefab,
            GameObject entranceMarkerPrefab,
            GameObject savePointPrefab,
            GameObject stairsDownPrefab,
            GameObject stairsUpPrefab,
            GameObject chestPrefab,
            GameObject altarPrefab,
            GameObject lockedDoorMarkerPrefab,
            GameObject unlockedDoorMarkerPrefab,
            GameObject blockedDoorMarkerPrefab,
            GameObject secretPassagePrefab,
            GameObject bookshelfPrefab,
            GameObject tortureRackPrefab,
            IReadOnlyDictionary<string, TileBase> tiles)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            scene.name = "GameScene";
            CreateEventSystem();
            CreateRuntimeManagers();

            Camera camera = CreateCamera();
            GameObject player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.name = "Player";
            SetObject(player.GetComponent<PlayerController>(), "gameplayCamera", camera);

            Grid grid = new GameObject("Grid").AddComponent<Grid>();
            Tilemap floor = CreateTilemap(grid.transform, "Floor");
            Tilemap puddles = CreateTilemap(grid.transform, "Puddle");
            Tilemap walls = CreateTilemap(grid.transform, "Wall");
            walls.gameObject.layer = LayerMask.NameToLayer("Wall") >= 0 ? LayerMask.NameToLayer("Wall") : 0;
            Rigidbody2D wallBody = walls.gameObject.AddComponent<Rigidbody2D>();
            wallBody.bodyType = RigidbodyType2D.Static;
            wallBody.simulated = true;
            TilemapCollider2D wallCollider = walls.gameObject.AddComponent<TilemapCollider2D>();
            wallCollider.isTrigger = false;
            CompositeCollider2D compositeCollider = walls.gameObject.AddComponent<CompositeCollider2D>();
            compositeCollider.isTrigger = false;
            compositeCollider.geometryType = CompositeCollider2D.GeometryType.Polygons;
            wallCollider.usedByComposite = true;

            Light2D globalLight = new GameObject("GlobalLight2D").AddComponent<Light2D>();
            globalLight.lightType = Light2D.LightType.Global;
            globalLight.intensity = 0.55f;

            GameObject dungeonObject = new("DungeonGenerator");
            DungeonGenerator generator = dungeonObject.AddComponent<DungeonGenerator>();
            SetObject(generator, "floorTilemap", floor);
            SetObject(generator, "wallTilemap", walls);
            SetObject(generator, "puddleTilemap", puddles);
            SetObject(generator, "floorTile", tiles["Floor"]);
            SetObject(generator, "wallTile", tiles["Wall"]);
            SetObject(generator, "wallTopTile", tiles["WallTop"]);
            SetObject(generator, "puddleTile", tiles["Puddle"]);
            SetObject(generator, "player", player.transform);
            SetArray(generator, "enemyPrefabs", enemyPrefabs);
            SetObject(generator, "bossPrefab", bossPrefab);
            SetObject(generator, "icePickupPrefab", icePrefab.GetComponent<ItemPickup>());
            SetObject(generator, "gwashaPickupPrefab", gwashaPrefab.GetComponent<ItemPickup>());
            SetObject(generator, "coconutPickupPrefab", coconutPrefab.GetComponent<ItemPickup>());
            SetObject(generator, "fogOverlayPrefab", fogPrefab);
            SetObject(generator, "pipePrefab", pipePrefab);
            SetObject(generator, "hangingBulbPrefab", bulbPrefab);
            SetObject(generator, "floorCrackPrefab", crackPrefab);
            SetObject(generator, "debrisPrefab", debrisPrefab);
            SetObject(generator, "concretePillarPrefab", pillarPrefab);
            SetObject(generator, "wallStainPrefab", stainPrefab);
            SetObject(generator, "entranceMarkerPrefab", entranceMarkerPrefab);
            SetObject(generator, "savePointPrefab", savePointPrefab);
            SetObject(generator, "stairsDownPrefab", stairsDownPrefab);
            SetObject(generator, "stairsUpPrefab", stairsUpPrefab);
            SetObject(generator, "chestPrefab", chestPrefab);
            SetObject(generator, "altarPrefab", altarPrefab);
            SetObject(generator, "lockedDoorMarkerPrefab", lockedDoorMarkerPrefab);
            SetObject(generator, "unlockedDoorMarkerPrefab", unlockedDoorMarkerPrefab);
            SetObject(generator, "blockedDoorMarkerPrefab", blockedDoorMarkerPrefab);
            SetObject(generator, "secretPassagePrefab", secretPassagePrefab);
            SetObject(generator, "bookshelfPrefab", bookshelfPrefab);
            SetObject(generator, "tortureRackPrefab", tortureRackPrefab);
            SetObject(generator, "globalLight", globalLight);
            SetInt(generator, "mapWidth", 112);
            SetInt(generator, "mapHeight", 82);
            SetInt(generator, "minRooms", 8);
            SetInt(generator, "maxRooms", 10);
            SetInt(generator, "corridorWidth", 5);
            SetBool(generator, "useMapArtBackdrop", false);
            SetFloat(generator, "mapArtScaleMultiplier", 1.18f);
            SetFloat(generator, "mapBoundaryPadding", 1.2f);
            SetFloat(generator, "roomLightRadiusMin", 7.2f);
            SetFloat(generator, "roomLightRadiusMax", 9.2f);
            SetInt(generator, "maxEnemiesPerSpawner", 7);
            SetFloat(generator, "enemySpawnInterval", 3.5f);
            SetBool(generator, "spawnScenarioDecorations", true);
            SetInt(generator, "cracksPerRoomMin", 0);
            SetInt(generator, "cracksPerRoomMax", 0);
            SetInt(generator, "debrisPerRoomMin", 1);
            SetInt(generator, "debrisPerRoomMax", 3);
            SetInt(generator, "pipesPerRoomMin", 0);
            SetInt(generator, "pipesPerRoomMax", 0);
            SetBool(generator, "usePlayerFog", true);
            SetFloat(generator, "playerFogRevealRadius", 3.2f);
            SetFloat(generator, "playerFogFeatherRadius", 2.4f);

            CreateItemTracker();
            CreateHud(player, camera, generator);
            EditorSceneManager.SaveScene(scene, $"{Scenes}/GameScene.unity");
        }

        private static void CreateRuntimeManagers()
        {
            if (Object.FindAnyObjectByType<GameManager>() == null)
            {
                new GameObject("GameManager").AddComponent<GameManager>();
            }

            if (Object.FindAnyObjectByType<AudioManager>() == null)
            {
                new GameObject("AudioManager").AddComponent<AudioManager>();
            }
        }

        private static Camera CreateCamera()
        {
            GameObject cameraObject = new("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            cameraObject.transform.rotation = Quaternion.Euler(15f, 0f, 0f);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 5.5f;
            camera.backgroundColor = Color.black;
            UniversalAdditionalCameraData data = cameraObject.AddComponent<UniversalAdditionalCameraData>();
            data.renderType = CameraRenderType.Base;
            cameraObject.AddComponent<CameraFollow2D>();
            return camera;
        }

        private static void CreateItemTracker()
        {
            new GameObject("ItemCollectionTracker").AddComponent<ItemCollectionTracker>();
        }

        private static void CreateHud(GameObject player, Camera camera, DungeonGenerator generator)
        {
            Canvas canvas = CreateCanvas("HUDCanvas");
            GameObject overlayRoot = CreatePanel("OverlayRoot", canvas.transform, Color.clear, Vector2.zero, new Vector2(1920f, 1080f));
            _ = overlayRoot;

            Text hpText = CreateText("SigmaPoints", canvas.transform, "HP 100/100", 22, Color.white, new Vector2(-720f, 480f), new Vector2(330f, 40f), TextAnchor.MiddleLeft);
            Image hpBg = CreatePanel("HealthBarBg", canvas.transform, new Color(0.18f, 0f, 0f, 1f), new Vector2(-705f, 440f), new Vector2(300f, 16f)).GetComponent<Image>();
            Image hpFill = CreatePanel("HealthBarFill", hpBg.transform, new Color(1f, 0.05f, 0.05f, 1f), Vector2.zero, new Vector2(300f, 16f)).GetComponent<Image>();
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;

            Image iceSlot = CreateCircle("ItemSlotIce", canvas.transform, new Vector2(680f, 470f), 32f, new Color(0.25f, 0.25f, 0.25f, 0.8f));
            Image gwashaSlot = CreateCircle("ItemSlotGwasha", canvas.transform, new Vector2(724f, 470f), 32f, new Color(0.25f, 0.25f, 0.25f, 0.8f));
            Image coconutSlot = CreateCircle("ItemSlotCoconut", canvas.transform, new Vector2(768f, 470f), 32f, new Color(0.25f, 0.25f, 0.25f, 0.8f));
            Text itemChecklist = CreateText("ItemChecklist", canvas.transform, "REQUIRED ITEMS\n[ ] ICE SHARD\n[ ] GWASHA\n[ ] COCONUT WATER", 16, Color.white, new Vector2(620f, 360f), new Vector2(280f, 120f), TextAnchor.UpperLeft);

            Image[] ammoDots = new Image[12];
            for (int i = 0; i < ammoDots.Length; i++)
            {
                ammoDots[i] = CreateCircle($"HammerAmmo_{i}", canvas.transform, new Vector2(-143f + i * 20f, -470f), 14f, Color.white);
            }

            Text message = CreateText("HudMessage", canvas.transform, string.Empty, 24, new Color(1f, 0.05f, 0.05f), new Vector2(0f, 350f), new Vector2(680f, 52f), TextAnchor.MiddleCenter);
            CanvasGroup messageGroup = message.gameObject.AddComponent<CanvasGroup>();

            GameObject minimapRoot = CreatePanel("Minimap", canvas.transform, new Color(0f, 0f, 0f, 0.45f), new Vector2(-735f, -385f), new Vector2(172f, 132f));
            RectTransform roomContainer = new GameObject("Rooms", typeof(RectTransform)).GetComponent<RectTransform>();
            roomContainer.SetParent(minimapRoot.transform, false);
            Image roomPrefab = CreatePanel("RoomImagePrefab", canvas.transform, Color.clear, Vector2.zero, new Vector2(20f, 20f)).GetComponent<Image>();
            roomPrefab.gameObject.SetActive(false);
            Image playerDot = CreateCircle("PlayerDot", minimapRoot.transform, Vector2.zero, 9f, Color.red);
            MinimapController minimap = minimapRoot.AddComponent<MinimapController>();
            SetObject(minimap, "generator", generator);
            SetObject(minimap, "roomContainer", roomContainer);
            SetObject(minimap, "roomImagePrefab", roomPrefab);
            SetObject(minimap, "playerDot", playerDot);
            SetObject(minimap, "player", player.transform);

            Image whiteFlash = CreatePanel("WhiteFlash", canvas.transform, Color.clear, Vector2.zero, new Vector2(1920f, 1080f)).GetComponent<Image>();
            Image pickupOverlay = CreatePanel("PickupOverlay", canvas.transform, Color.clear, Vector2.zero, new Vector2(1920f, 1080f)).GetComponent<Image>();
            whiteFlash.raycastTarget = false;
            pickupOverlay.raycastTarget = false;

            HUDController hud = canvas.gameObject.AddComponent<HUDController>();
            SetObject(hud, "playerHealth", player.GetComponent<PlayerHealth>());
            SetObject(hud, "sigmaPointsLabel", hpText);
            SetObject(hud, "healthFill", hpFill);
            SetObject(hud, "healthBarRoot", hpBg.rectTransform);
            SetObject(hud, "iceSlot", iceSlot);
            SetObject(hud, "gwashaSlot", gwashaSlot);
            SetObject(hud, "coconutSlot", coconutSlot);
            SetObject(hud, "itemChecklistLabel", itemChecklist);
            SetObject(hud, "hammerThrow", player.GetComponent<HammerThrow>());
            SetArray(hud, "hammerAmmoDots", ammoDots);
            SetObject(hud, "messageLabel", message);
            SetObject(hud, "messageGroup", messageGroup);
            SetFloat(hud, "messageSeconds", 5.5f);
            SetString(hud, "startMessage", "COLLECT THE 3 RELICS TO ASCEND TO GANDY'S HEAVEN.");

            DeathScreen death = CreateScreen<DeathScreen>(canvas.transform, "DeathScreen", "MOGGED", "the basement mogged you.", "TRY AGAIN");
            WinScreen win = CreateScreen<WinScreen>(canvas.transform, "WinScreen", "ASCENDED TO GANDY'S HEAVEN", "ASCENSION COMPLETE.", "TITLE");
            SetString(win, "completionPrefix", "ASCENSION COMPLETE.");
            _ = death;
            _ = win;

            _ = pickupOverlay;
            _ = whiteFlash;
        }

        private static T CreateScreen<T>(Transform parent, string name, string header, string subtext, string buttonText) where T : Component
        {
            GameObject root = CreatePanel(name, parent, new Color(0f, 0f, 0f, 0.82f), Vector2.zero, new Vector2(1920f, 1080f));
            CanvasGroup group = root.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;
            int headerSize = header.Length > 20 ? 70 : 96;
            Text headerText = CreateText(name + "Header", root.transform, header, headerSize, Color.red, new Vector2(0f, 120f), new Vector2(1540f, 180f), TextAnchor.MiddleCenter);
            headerText.resizeTextForBestFit = true;
            headerText.resizeTextMinSize = 42;
            headerText.resizeTextMaxSize = headerSize;
            Text body = CreateText(name + "Body", root.transform, subtext, 34, Color.white, new Vector2(0f, -5f), new Vector2(1100f, 120f), TextAnchor.MiddleCenter);
            Button button = CreateButton(name + "Button", root.transform, buttonText, new Vector2(0f, -155f), new Vector2(280f, 70f));
            T screen = root.AddComponent<T>();
            SetObject(screen, "root", group);
            SetObject(screen, "completionTimeLabel", body);
            SetObject(screen, "bestTimeLabel", body);
            SetObject(screen, "retryButton", button);
            SetObject(screen, "titleButton", button);
            return screen;
        }

        private static Canvas CreateCanvas(string name)
        {
            GameObject canvasObject = new(name);
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static void CreateEventSystem()
        {
            if (Object.FindAnyObjectByType<EventSystem>() != null)
            {
                return;
            }

            GameObject eventSystem = new("EventSystem");
            eventSystem.AddComponent<EventSystem>();
            eventSystem.AddComponent<StandaloneInputModule>();
        }

        private static Tilemap CreateTilemap(Transform parent, string name)
        {
            GameObject obj = new(name);
            obj.transform.SetParent(parent);
            Tilemap tilemap = obj.AddComponent<Tilemap>();
            obj.AddComponent<TilemapRenderer>();
            return tilemap;
        }

        private static Text CreateText(string name, Transform parent, string value, int size, Color color, Vector2 position, Vector2 sizeDelta, TextAnchor alignment)
        {
            GameObject obj = new(name);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = sizeDelta;
            Text text = obj.AddComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.color = color;
            text.alignment = alignment;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        private static Button CreateButton(string name, Transform parent, string label, Vector2 position, Vector2 size)
        {
            GameObject obj = CreatePanel(name, parent, new Color(0.05f, 0.05f, 0.05f, 1f), position, size);
            Button button = obj.AddComponent<Button>();
            CreateText(name + "Label", obj.transform, label, 28, Color.white, Vector2.zero, size, TextAnchor.MiddleCenter);
            return button;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color, Vector2 position, Vector2 size)
        {
            GameObject obj = new(name);
            obj.transform.SetParent(parent, false);
            RectTransform rect = obj.AddComponent<RectTransform>();
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            Image image = obj.AddComponent<Image>();
            image.color = color;
            return obj;
        }

        private static Image CreateCircle(string name, Transform parent, Vector2 position, float size, Color color)
        {
            Image image = CreatePanel(name, parent, color, position, new Vector2(size, size)).GetComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Sprites}/crosshair.png") ?? image.sprite;
            return image;
        }

        private static GameObject SavePrefab(GameObject instance, string path)
        {
            AssetDatabase.DeleteAsset(path);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(instance, path);
            Object.DestroyImmediate(instance);
            return prefab;
        }

        private static void ConfigureBuildSettings()
        {
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene($"{Scenes}/MainMenu.unity", true),
                new EditorBuildSettingsScene($"{Scenes}/TitleScene.unity", true),
                new EditorBuildSettingsScene($"{Scenes}/GameScene.unity", true)
            };
        }

        private static void SetObject(Object target, string propertyName, Object value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.objectReferenceValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetLayer(GameObject target, string layerName)
        {
            if (target == null)
            {
                return;
            }

            int layer = LayerMask.NameToLayer(layerName);
            if (layer >= 0)
            {
                target.layer = layer;
            }
        }

        private static void SetFloat(Object target, string propertyName, float value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.floatValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetInt(Object target, string propertyName, int value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.intValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetBool(Object target, string propertyName, bool value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.boolValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetColor(Object target, string propertyName, Color value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.colorValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetEnum(Object target, string propertyName, int value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.enumValueIndex = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetLayerMask(Object target, string propertyName, LayerMask value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.intValue = value.value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void SetArray(Object target, string propertyName, Object[] values)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property == null || !property.isArray)
            {
                return;
            }

            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(Object target, string propertyName, string value)
        {
            SerializedObject serialized = new(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property != null)
            {
                property.stringValue = value;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }
    }
}
