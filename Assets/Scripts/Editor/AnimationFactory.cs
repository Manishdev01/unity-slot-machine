using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

namespace SlotGame.EditorTools
{
    /// <summary>
    /// Generates the AnimationClips and AnimatorControllers in Assets/Animations:
    /// lever pull (sprite swap), win banner (pop-in + looping pulse) and popup open.
    /// Reel motion is procedural (see Reel.cs) because it must land on a symbol chosen at runtime.
    /// </summary>
    internal static class AnimationFactory
    {
        public const string Folder = "Assets/Animations";

        public static AnimatorController CreateLeverController(Sprite up, Sprite down)
        {
            AnimationClip idle = SaveClip(SpriteClip("Lever_Idle", (0f, up)), loop: false);
            AnimationClip pull = SaveClip(SpriteClip("Lever_Pull", (0f, up), (0.05f, down), (0.42f, up)), loop: false);

            AnimatorController controller = NewController("Lever", "Pull");
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = AddState(sm, "Idle", idle);
            AnimatorState pullState = AddState(sm, "Pull", pull);
            sm.defaultState = idleState;
            AnyStateOnTrigger(sm, pullState, "Pull", canRestart: true);
            ExitTo(pullState, idleState);
            return controller;
        }

        public static AnimatorController CreateWinBannerController()
        {
            AnimationClip hidden = NewClip("WinBanner_Hidden");
            SetCurve(hidden, typeof(CanvasGroup), "m_Alpha", Key(0f, 0f));
            SetScale(hidden, Key(0f, 1f));
            SaveClip(hidden, loop: false);

            AnimationClip show = NewClip("WinBanner_Show");
            SetCurve(show, typeof(CanvasGroup), "m_Alpha", Key(0f, 0f), Key(0.12f, 1f));
            SetScale(show, Key(0f, 0.3f), Key(0.2f, 1.15f), Key(0.34f, 1f));
            SaveClip(show, loop: false);

            AnimationClip pulse = NewClip("WinBanner_Pulse");
            SetCurve(pulse, typeof(CanvasGroup), "m_Alpha", Key(0f, 1f), Key(0.8f, 1f));
            SetScale(pulse, Key(0f, 1f), Key(0.4f, 1.06f), Key(0.8f, 1f));
            SaveClip(pulse, loop: true);

            AnimatorController controller = NewController("WinBanner", "Show", "Hide");
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState hiddenState = AddState(sm, "Hidden", hidden);
            AnimatorState showState = AddState(sm, "Show", show);
            AnimatorState pulseState = AddState(sm, "Pulse", pulse);
            sm.defaultState = hiddenState;
            AnyStateOnTrigger(sm, showState, "Show", canRestart: true);
            AnyStateOnTrigger(sm, hiddenState, "Hide", canRestart: false);
            ExitTo(showState, pulseState);
            return controller;
        }

        public static AnimatorController CreatePopupController()
        {
            AnimationClip idle = NewClip("Popup_Idle");
            SetScale(idle, Key(0f, 1f));
            SaveClip(idle, loop: false);

            AnimationClip open = NewClip("Popup_Open");
            SetScale(open, Key(0f, 0.6f), Key(0.16f, 1.06f), Key(0.26f, 1f));
            SaveClip(open, loop: false);

            AnimatorController controller = NewController("Popup", "Open");
            AnimatorStateMachine sm = controller.layers[0].stateMachine;
            AnimatorState idleState = AddState(sm, "Idle", idle);
            AnimatorState openState = AddState(sm, "Open", open);
            sm.defaultState = idleState;
            AnyStateOnTrigger(sm, openState, "Open", canRestart: true);
            ExitTo(openState, idleState);
            return controller;
        }

        // ------------------------------------------------------------------ clips

        private static AnimationClip NewClip(string name) => new AnimationClip { name = name, frameRate = 60f };

        private static Keyframe Key(float time, float value) => new Keyframe(time, value);

        private static void SetCurve(AnimationClip clip, System.Type type, string property, params Keyframe[] keys)
        {
            var curve = new AnimationCurve(keys);
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }
            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(string.Empty, type, property), curve);
        }

        private static void SetScale(AnimationClip clip, params Keyframe[] keys)
        {
            SetCurve(clip, typeof(RectTransform), "m_LocalScale.x", keys);
            SetCurve(clip, typeof(RectTransform), "m_LocalScale.y", keys);
            SetCurve(clip, typeof(RectTransform), "m_LocalScale.z", Key(0f, 1f));
        }

        private static AnimationClip SpriteClip(string name, params (float time, Sprite sprite)[] frames)
        {
            AnimationClip clip = NewClip(name);
            var keys = new ObjectReferenceKeyframe[frames.Length];
            for (int i = 0; i < frames.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = frames[i].time, value = frames[i].sprite };
            EditorCurveBinding binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(Image), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            return clip;
        }

        private static AnimationClip SaveClip(AnimationClip clip, bool loop)
        {
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            string path = $"{Folder}/{clip.name}.anim";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(clip, path);
            return clip;
        }

        // ------------------------------------------------------------------ controllers

        private static AnimatorController NewController(string name, params string[] triggers)
        {
            string path = $"{Folder}/{name}.controller";
            AssetDatabase.DeleteAsset(path);
            AnimatorController controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            foreach (string trigger in triggers) controller.AddParameter(trigger, AnimatorControllerParameterType.Trigger);
            return controller;
        }

        private static AnimatorState AddState(AnimatorStateMachine sm, string name, Motion motion)
        {
            AnimatorState state = sm.AddState(name);
            state.motion = motion;
            state.writeDefaultValues = true;
            return state;
        }

        private static void AnyStateOnTrigger(AnimatorStateMachine sm, AnimatorState target, string trigger, bool canRestart)
        {
            AnimatorStateTransition t = sm.AddAnyStateTransition(target);
            t.AddCondition(AnimatorConditionMode.If, 0f, trigger);
            t.hasExitTime = false;
            t.hasFixedDuration = true;
            t.duration = 0f;
            t.canTransitionToSelf = canRestart;
        }

        private static void ExitTo(AnimatorState from, AnimatorState to)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = true;
            t.exitTime = 1f;
            t.hasFixedDuration = true;
            t.duration = 0f;
        }
    }
}
