using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// A hurtbox shaped by animation (D24; the user, 2026-12-02: "give me different animation capsules ... we crouch yet
    /// we still have full hitbox, we run and capsule is way behind"): one shape per clip, where the body is in that clip,
    /// measured from its frames by tools/art/hurtboxes.py into <c>&lt;Name&gt;.hurtboxes.json</c>. It takes the clip of
    /// the sprite on screen (frames are named "&lt;clip&gt;_&lt;n&gt;") and sets the hurtbox (a capsule or a box) to that
    /// clip's shape, mirrored to the way the sprite faces. The same shape for all of a clip's frames, so it never
    /// flickers. A clip the file doesn't have puts the hurtbox back as it was built.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ClipHurtbox : MonoBehaviour
    {
        [Tooltip("<Name>.hurtboxes.json: a shape per clip (tools/art/hurtboxes.py).")]
        [SerializeField] TextAsset shapes;
        [Tooltip("The sprite whose clip picks the shape.")]
        [SerializeField] SpriteRenderer sprite;
        [Tooltip("The hurtbox it shapes: a CapsuleCollider2D or a BoxCollider2D.")]
        [SerializeField] Collider2D hurtbox;

        /// <summary>The clip whose shape the hurtbox has now, or null (it's as built).</summary>
        public string CurrentClip { get; private set; }

        public bool HasShape => CurrentClip != null;

        Dictionary<string, ClipShape> byClip;
        Vector2 builtSize, builtOffset;
        bool remembered;
        Sprite shownSprite;
        float shownFacing;

        /// <summary>Set up from code (builders, tests).</summary>
        public void Configure(TextAsset file, SpriteRenderer renderer, Collider2D shaped)
        {
            shapes = file;
            sprite = renderer;
            hurtbox = shaped;
            byClip = null;
            remembered = false;
            shownSprite = null;
        }

        void FixedUpdate() => Refresh();

        /// <summary>Shapes the hurtbox for the sprite on screen now (each physics step does it; tests call it directly).</summary>
        public void Refresh()
        {
            if (hurtbox == null) return;
            Remember();
            Sprite now = sprite != null ? sprite.sprite : null;
            // the sprite's facing over the hurtbox's: 1 when they face the same way (a hurtbox under the same mirrored visual)
            float facing = Mathf.Sign(sprite != null ? sprite.transform.lossyScale.x : 1f) * Mathf.Sign(hurtbox.transform.lossyScale.x);
            if (now == shownSprite && facing == shownFacing) return;
            shownSprite = now;
            shownFacing = facing;

            string clip = ClipOf(now);
            if (clip == null || !Shapes().TryGetValue(clip, out ClipShape s))
            {
                CurrentClip = null;
                Set(builtSize, builtOffset);
                return;
            }
            CurrentClip = clip;
            Set(new Vector2(s.w, s.h), new Vector2(s.x * facing, s.y + s.h * 0.5f));
        }

        /// <summary>The clip a frame belongs to: its name without the trailing "_&lt;n&gt;"; null for none.</summary>
        public static string ClipOf(Sprite frame)
        {
            if (frame == null) return null;
            string name = frame.name;
            int cut = name.LastIndexOf('_');
            if (cut <= 0 || cut == name.Length - 1) return null;
            for (int i = cut + 1; i < name.Length; i++)
                if (!char.IsDigit(name[i])) return null;
            return name.Substring(0, cut);
        }

        void Remember()
        {
            if (remembered) return;
            remembered = true;
            switch (hurtbox)
            {
                case CapsuleCollider2D capsule:
                    builtSize = capsule.size;
                    builtOffset = capsule.offset;
                    break;
                case BoxCollider2D box:
                    builtSize = box.size;
                    builtOffset = box.offset;
                    break;
            }
        }

        void Set(Vector2 size, Vector2 offset)
        {
            switch (hurtbox)
            {
                case CapsuleCollider2D capsule:
                    capsule.size = size;
                    capsule.offset = offset;
                    capsule.direction = size.y >= size.x ? CapsuleDirection2D.Vertical : CapsuleDirection2D.Horizontal;
                    break;
                case BoxCollider2D box:
                    box.size = size;
                    box.offset = offset;
                    break;
            }
        }

        Dictionary<string, ClipShape> Shapes()
        {
            if (byClip != null) return byClip;
            byClip = new Dictionary<string, ClipShape>();
            if (shapes == null) return byClip;
            ShapeFile file = JsonUtility.FromJson<ShapeFile>(shapes.text);
            foreach (ClipShape s in file?.clips ?? Array.Empty<ClipShape>())
                if (s != null && !string.IsNullOrEmpty(s.clip)) byClip[s.clip] = s;
            return byClip;
        }

        [Serializable]
        sealed class ShapeFile
        {
            public ClipShape[] clips = Array.Empty<ClipShape>();
        }

        /// <summary>A clip's shape: centred at x, from y up, w wide and h tall (units from the feet, as drawn).</summary>
        [Serializable]
        sealed class ClipShape
        {
            public string clip;
            public float x, y, w, h;
        }
    }
}
