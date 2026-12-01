using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// Hit areas cut from a character's attack frames (D23; tools/art/hit_shapes.py writes them as
    /// <c>&lt;Name&gt;.hitshapes.json</c>). For each attack clip, for each 1/fps tick of it (holds included, as the clip
    /// plays), the boxes covering what that frame draws of the attack, in units from the feet, x toward where the
    /// character faces. An attack hits with the boxes of the tick on screen, so it never reaches past its drawing, and a
    /// tick that draws none of it hits nothing.
    /// </summary>
    [Serializable]
    public sealed class HitShapeSet
    {
        public HitShapeClip[] clips = Array.Empty<HitShapeClip>();

        Dictionary<string, HitShapeClip> byName;

        public static HitShapeSet Parse(TextAsset json) =>
            json == null ? null : JsonUtility.FromJson<HitShapeSet>(json.text);

        /// <summary>The clip named <paramref name="name"/>, or null.</summary>
        public HitShapeClip Find(string name)
        {
            if (byName == null)
            {
                byName = new Dictionary<string, HitShapeClip>();
                foreach (HitShapeClip c in clips ?? Array.Empty<HitShapeClip>())
                    if (c != null && !string.IsNullOrEmpty(c.name)) byName[c.name] = c;
            }
            return name != null && byName.TryGetValue(name, out HitShapeClip clip) ? clip : null;
        }
    }

    [Serializable]
    public sealed class HitShapeClip
    {
        public string name;
        public float fps;
        public HitShapeTick[] ticks = Array.Empty<HitShapeTick>();

        /// <summary>
        /// Adds the boxes on screen <paramref name="seconds"/> into the clip to <paramref name="into"/>, in world space:
        /// from <paramref name="feet"/>, mirrored when <paramref name="mirror"/> (the character faces left and the clip
        /// isn't drawn facing the camera). Past the clip's end, its last tick.
        /// </summary>
        public void AddRects(float seconds, Vector2 feet, bool mirror, List<Rect> into)
        {
            if (ticks == null || ticks.Length == 0 || fps <= 0f) return;
            int tick = Mathf.Clamp(Mathf.FloorToInt(seconds * fps + 1e-4f), 0, ticks.Length - 1);
            HitShapeRect[] rects = ticks[tick]?.rects;
            if (rects == null) return;
            foreach (HitShapeRect r in rects)
            {
                float x = mirror ? -(r.x + r.w) : r.x;
                into.Add(new Rect(feet.x + x, feet.y + r.y, r.w, r.h));
            }
        }
    }

    [Serializable]
    public sealed class HitShapeTick
    {
        public HitShapeRect[] rects = Array.Empty<HitShapeRect>();
    }

    /// <summary>One box: its bottom-left corner (x, y) and size (w, h), units from the feet.</summary>
    [Serializable]
    public struct HitShapeRect
    {
        public float x, y, w, h;
    }
}
