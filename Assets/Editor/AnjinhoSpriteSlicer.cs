using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

namespace Sub5Hell.EditorTools
{
    public static class AnjinhoSpriteSlicer
    {
        private const string SpritesheetName = "Anjinho_spritesheet";
        private const int Columns = 7;
        private const int Rows = 8;

        private static readonly string[] Directions =
        {
            "up",
            "down",
            "left",
            "right",
            "diag_left_up",
            "diag_right_up",
            "diag_left_down",
            "diag_right_down"
        };

        [MenuItem("Tools/Slice Anjinho Spritesheet")]
        public static void Slice()
        {
            string path = ResolveSpritesheetPath();
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError($"Spritesheet not found. Select {SpritesheetName}.png in Project or place it under Assets/.");
                return;
            }

            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                Debug.LogError($"Asset is not a texture: {path}");
                return;
            }

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                Debug.LogError($"Unable to load texture: {path}");
                return;
            }

            int spriteWidth = texture.width / Columns;
            int spriteHeight = texture.height / Rows;
            if (spriteWidth <= 0 || spriteHeight <= 0)
            {
                Debug.LogError($"Invalid spritesheet size: {texture.width}x{texture.height}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.spritePixelsPerUnit = spriteHeight;

            SpriteRect[] spriteRects = new SpriteRect[Rows * Columns];
            int index = 0;
            for (int row = 0; row < Rows; row++)
            {
                string direction = Directions[row];
                for (int column = 0; column < Columns; column++)
                {
                    string frameName = column == 0 ? "idle" : (column - 1).ToString();
                    spriteRects[index++] = new SpriteRect
                    {
                        name = $"anjinho_{direction}_{frameName}",
                        rect = new Rect(column * spriteWidth, texture.height - ((row + 1) * spriteHeight), spriteWidth, spriteHeight),
                        alignment = SpriteAlignment.BottomCenter,
                        pivot = new Vector2(0.5f, 0f),
                        spriteID = GUID.Generate()
                    };
                }
            }

            SpriteDataProviderFactories factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();
            dataProvider.SetSpriteRects(spriteRects);

            ISpriteNameFileIdDataProvider nameFileIdProvider = dataProvider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            nameFileIdProvider.SetNameFileIdPairs(spriteRects.Select(sprite => new SpriteNameFileIdPair(sprite.name, sprite.spriteID)).ToList());

            dataProvider.Apply();
            importer.SaveAndReimport();
            AssetDatabase.Refresh();

            Debug.Log($"Sliced {path}: {Rows}x{Columns}, sprite size {spriteWidth}x{spriteHeight}, pivot bottom-center.");
        }

        private static string ResolveSpritesheetPath()
        {
            Object selected = Selection.activeObject;
            string selectedPath = selected != null ? AssetDatabase.GetAssetPath(selected) : null;
            if (!string.IsNullOrEmpty(selectedPath) && Path.GetFileNameWithoutExtension(selectedPath) == SpritesheetName)
            {
                return selectedPath;
            }

            string[] guids = AssetDatabase.FindAssets($"{SpritesheetName} t:Texture2D", new[] { "Assets" });
            return guids.Length > 0 ? AssetDatabase.GUIDToAssetPath(guids[0]) : null;
        }
    }
}
