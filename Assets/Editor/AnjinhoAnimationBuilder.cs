using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Sub5Hell.EditorTools
{
    public static class AnjinhoAnimationBuilder
    {
        private const string OutputFolder = "Assets/Animations/Anjinho";
        private const string SpritesheetName = "Anjinho_spritesheet";
        private const float WalkFps = 10f;

        private static readonly DirectionData[] Directions =
        {
            new("up", "walk_up", "idle_up"),
            new("down", "walk_down", "idle_down"),
            new("left", "walk_left", "idle_left"),
            new("right", "walk_right", "idle_right"),
            new("diag_left_up", "walk_diag_left_up", null),
            new("diag_right_up", "walk_diag_right_up", null),
            new("diag_left_down", "walk_diag_left_down", null),
            new("diag_right_down", "walk_diag_right_down", null)
        };

        [MenuItem("Tools/Build Anjinho Animations")]
        public static void Build()
        {
            string path = ResolveSpritesheetPath();
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogError($"Spritesheet not found. Run Tools > Slice Anjinho Spritesheet first or place {SpritesheetName}.png under Assets/.");
                return;
            }

            EnsureFolder(OutputFolder);

            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (DirectionData direction in Directions)
            {
                Sprite[] walkFrames = Enumerable.Range(0, 6)
                    .Select(i => FindSprite(assets, $"anjinho_{direction.Name}_{i}"))
                    .ToArray();

                if (walkFrames.Any(sprite => sprite == null))
                {
                    Debug.LogError($"Missing walk sprites for direction {direction.Name}. Run slicer before building animations.");
                    return;
                }

                CreateSpriteClip($"{OutputFolder}/{direction.WalkClip}.anim", walkFrames, WalkFps);

                if (!string.IsNullOrEmpty(direction.IdleClip))
                {
                    Sprite idleSprite = FindSprite(assets, $"anjinho_{direction.Name}_idle");
                    if (idleSprite == null)
                    {
                        Debug.LogError($"Missing idle sprite for direction {direction.Name}.");
                        return;
                    }

                    CreateSpriteClip($"{OutputFolder}/{direction.IdleClip}.anim", new[] { idleSprite }, WalkFps);
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Anjinho animation clips generated at {OutputFolder}.");
        }

        private static void CreateSpriteClip(string path, Sprite[] sprites, float fps)
        {
            AssetDatabase.DeleteAsset(path);

            AnimationClip clip = new AnimationClip
            {
                frameRate = fps,
                name = Path.GetFileNameWithoutExtension(path)
            };

            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = string.Empty,
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = sprites[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, path);
        }

        private static Sprite FindSprite(Object[] assets, string spriteName)
        {
            return assets.OfType<Sprite>().FirstOrDefault(sprite => sprite.name == spriteName);
        }

        private static string ResolveSpritesheetPath()
        {
            string[] guids = AssetDatabase.FindAssets($"{SpritesheetName} t:Texture2D", new[] { "Assets" });
            return guids.Length > 0 ? AssetDatabase.GUIDToAssetPath(guids[0]) : null;
        }

        private static void EnsureFolder(string folder)
        {
            string[] parts = folder.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }

                current = next;
            }
        }

        private readonly struct DirectionData
        {
            public DirectionData(string name, string walkClip, string idleClip)
            {
                Name = name;
                WalkClip = walkClip;
                IdleClip = idleClip;
            }

            public string Name { get; }
            public string WalkClip { get; }
            public string IdleClip { get; }
        }
    }
}
