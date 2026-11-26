using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// The Armoured enemy's shield (docs/design/enemies.md), added to a <see cref="PatrolWalker"/>. Hits that come
    /// from the side it faces bounce off (blocked, no damage), unless they're heavy (the charged attack, the slam) or
    /// come from above (the down attack). Hits from behind land. Hooks into <see cref="Health.Guard"/>.
    /// </summary>
    [RequireComponent(typeof(PatrolWalker), typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class ArmouredFront : MonoBehaviour
    {
        PatrolWalker walker;
        Health health;

        void Awake()
        {
            walker = GetComponent<PatrolWalker>();
            health = GetComponent<Health>();
        }

        void OnEnable() => health.Guard = OnHit;

        void OnDisable()
        {
            if (health.Guard == OnHit) health.Guard = null;
        }

        GuardResult OnHit(DamageInfo hit)
        {
            if (hit.Has(HitTags.Heavy) || hit.Has(HitTags.FromAbove)) return GuardResult.None;
            float dx = hit.SourcePosition.x - transform.position.x;
            bool fromFront = Mathf.Abs(dx) < 0.05f || (dx > 0f ? 1 : -1) == walker.Direction;
            return fromFront ? GuardResult.Block(0) : GuardResult.None;
        }
    }
}
