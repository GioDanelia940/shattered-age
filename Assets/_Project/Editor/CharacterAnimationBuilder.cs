using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace ShatteredAge.EditorTools
{
    /// <summary>
    /// Builds a character's animation clips and Animator controller from the <c>&lt;Name&gt;.clips.json</c> manifest
    /// that <c>tools/art/build_character_frames.py</c> writes (D16). Each clip swaps the sprite of a SpriteRenderer on
    /// the Animator's own object, frame by frame; loops loop, one-off clips hold their last frame. The controller has
    /// one state per clip, named like the clip, and no transitions: a view component (e.g. PlayerAnimator) picks the
    /// state. Rerunning updates the clips in place.
    /// </summary>
    public static class CharacterAnimationBuilder
    {
        [Serializable]
        class ClipList
        {
            public ClipEntry[] clips;
        }

        [Serializable]
        class ClipEntry
        {
            public string name;
            public float fps;
            public bool loop;
            public string[] frames;
        }

        /// <summary>
        /// Builds <c>&lt;outFolder&gt;/&lt;controllerName&gt;.controller</c> and one <c>.anim</c> per clip.
        /// The first clip in the manifest is the default state. Returns null if the manifest is missing.
        /// </summary>
        public static AnimatorController Build(string manifestPath, string outFolder, string controllerName)
        {
            if (!File.Exists(manifestPath))
            {
                Debug.LogWarning($"[CharacterAnimationBuilder] No manifest at {manifestPath}; run tools/art/build_character_frames.py first.");
                return null;
            }
            var list = JsonUtility.FromJson<ClipList>(File.ReadAllText(manifestPath));
            SandboxBuilder.EnsureFolder(outFolder);

            string controllerPath = $"{outFolder}/{controllerName}.controller";
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath)
                ?? AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;

            AnimatorState first = null;
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (ClipEntry entry in list.clips)
            {
                AnimationClip clip = BuildClip(entry, $"{outFolder}/{entry.name}.anim");
                AnimatorState state = FindState(machine, entry.name) ?? machine.AddState(entry.name);
                state.motion = clip;
                state.writeDefaultValues = false;
                first ??= state;
                names.Add(entry.name);
            }
            if (first != null) machine.defaultState = first;

            // A clip taken out of the manifest (retired art) loses its state, so the view falls back instead of
            // showing the old frames. Its .anim stays on disk.
            foreach (ChildAnimatorState child in machine.states)
                if (!names.Contains(child.state.name)) machine.RemoveState(child.state);

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        static AnimationClip BuildClip(ClipEntry entry, string path)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, path);
            }
            clip.frameRate = entry.fps;

            // One key per frame, plus a closing key so the last frame shows for its full duration.
            var keys = new ObjectReferenceKeyframe[entry.frames.Length + 1];
            Sprite last = null;
            for (int i = 0; i < entry.frames.Length; i++)
            {
                last = AssetDatabase.LoadAssetAtPath<Sprite>(entry.frames[i]);
                if (last == null) Debug.LogError($"[CharacterAnimationBuilder] Missing sprite {entry.frames[i]}");
                keys[i] = new ObjectReferenceKeyframe { time = i / entry.fps, value = last };
            }
            keys[entry.frames.Length] = new ObjectReferenceKeyframe { time = entry.frames.Length / entry.fps, value = last };

            var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = entry.loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        static AnimatorState FindState(AnimatorStateMachine machine, string name)
        {
            foreach (ChildAnimatorState child in machine.states)
                if (child.state.name == name) return child.state;
            return null;
        }
    }
}
