using System.Collections.Generic;
using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// Something with an attack, telling the hitbox overlay (DebugTools) where it's checking for hits right now: it adds
    /// each box (world space, axis-aligned, as its <c>Physics2D.OverlapBox</c> queries are) to the list, and nothing
    /// while it isn't attacking. A check that lasts a single physics step (a slam's impact) may report its box for a
    /// moment after, so it can be seen. A view hook: gameplay never reads it.
    /// </summary>
    public interface IHitboxSource
    {
        void GetActiveHitboxes(List<Rect> boxes);
    }

    public static class Hitboxes
    {
        /// <summary>A box from its centre and size, as an OverlapBox query takes them.</summary>
        public static Rect Around(Vector2 centre, Vector2 size) => new Rect(centre - size * 0.5f, size);
    }
}
