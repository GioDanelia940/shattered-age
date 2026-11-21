using UnityEngine;

namespace ShatteredAge.Combat
{
    public static class CombatQueries
    {
        /// <summary>The Health a collider belongs to (on its Rigidbody2D, else on a parent), or null.</summary>
        public static Health FindHealth(Collider2D collider)
        {
            Rigidbody2D body = collider.attachedRigidbody;
            if (body != null && body.TryGetComponent(out Health onBody)) return onBody;
            return collider.GetComponentInParent<Health>();
        }
    }
}
