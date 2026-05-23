using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Sub5Hell.EditorTools
{
    public static class AnjinhoAnimatorBuilder
    {
        private const string OutputFolder = "Assets/Animations/Anjinho";
        private const string ControllerPath = OutputFolder + "/AnjinhoController.controller";

        [MenuItem("Tools/Build Anjinho Animator Controller")]
        public static void Build()
        {
            EnsureFolder(OutputFolder);
            AssetDatabase.DeleteAsset(ControllerPath);

            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("moveX", AnimatorControllerParameterType.Float);
            controller.AddParameter("moveY", AnimatorControllerParameterType.Float);
            controller.AddParameter("isMoving", AnimatorControllerParameterType.Bool);

            AnimatorState idleState = controller.CreateBlendTreeInController("Idle", out BlendTree idleTree, 0);
            idleTree.blendType = BlendTreeType.FreeformDirectional2D;
            idleTree.blendParameter = "moveX";
            idleTree.blendParameterY = "moveY";
            AddChild(idleTree, "idle_up", Vector2.up);
            AddChild(idleTree, "idle_down", Vector2.down);
            AddChild(idleTree, "idle_left", Vector2.left);
            AddChild(idleTree, "idle_right", Vector2.right);

            AnimatorState walkState = controller.CreateBlendTreeInController("Walk", out BlendTree walkTree, 0);
            walkTree.blendType = BlendTreeType.FreeformDirectional2D;
            walkTree.blendParameter = "moveX";
            walkTree.blendParameterY = "moveY";
            AddChild(walkTree, "walk_up", Vector2.up);
            AddChild(walkTree, "walk_down", Vector2.down);
            AddChild(walkTree, "walk_left", Vector2.left);
            AddChild(walkTree, "walk_right", Vector2.right);
            AddChild(walkTree, "walk_diag_left_up", new Vector2(-1f, 1f).normalized);
            AddChild(walkTree, "walk_diag_right_up", new Vector2(1f, 1f).normalized);
            AddChild(walkTree, "walk_diag_left_down", new Vector2(-1f, -1f).normalized);
            AddChild(walkTree, "walk_diag_right_down", new Vector2(1f, -1f).normalized);

            AnimatorStateMachine stateMachine = controller.layers[0].stateMachine;
            stateMachine.defaultState = idleState;

            AnimatorStateTransition idleToWalk = idleState.AddTransition(walkState);
            ConfigureImmediateTransition(idleToWalk);
            idleToWalk.AddCondition(AnimatorConditionMode.If, 0.1f, "isMoving");

            AnimatorStateTransition walkToIdle = walkState.AddTransition(idleState);
            ConfigureImmediateTransition(walkToIdle);
            walkToIdle.AddCondition(AnimatorConditionMode.IfNot, 0.1f, "isMoving");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Anjinho animator controller generated at {ControllerPath}.");
        }

        private static void AddChild(BlendTree tree, string clipName, Vector2 position)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>($"{OutputFolder}/{clipName}.anim");
            if (clip == null)
            {
                Debug.LogError($"Missing clip: {OutputFolder}/{clipName}.anim. Run Tools > Build Anjinho Animations first.");
                return;
            }

            tree.AddChild(clip, position);
        }

        private static void ConfigureImmediateTransition(AnimatorStateTransition transition)
        {
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = 0f;
            transition.exitTime = 0f;
            transition.canTransitionToSelf = false;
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
    }
}
