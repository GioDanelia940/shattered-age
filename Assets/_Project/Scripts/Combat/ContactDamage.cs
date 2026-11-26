using System.Collections.Generic;
using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// Hurts targets that overlap this collider (enemy bodies, spikes). It tries every physics step;
    /// the target's invulnerability window keeps it from being hit every frame.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ContactDamage : MonoBehaviour
    {
        [Tooltip("Collider whose overlap hurts. Defaults to this object's collider.")]
        [SerializeField] Collider2D area;
        [Tooltip("Layers this can hurt (usually Player).")]
        [SerializeField] LayerMask targetLayers;
        [SerializeField, Min(1)] int damage = 1;
        [Tooltip("Hazards (spikes, pits): a hit sends the player back to the last safe ground instead of knocking them back.")]
        [SerializeField] bool returnsToSafeGround;

        public LayerMask TargetLayers
        {
            get => targetLayers;
            set => targetLayers = value;
        }

        public bool ReturnsToSafeGround
        {
            get => returnsToSafeGround;
            set => returnsToSafeGround = value;
        }

        readonly List<Collider2D> overlaps = new List<Collider2D>(4);
        Health ownHealth;

        void Awake()
        {
            if (area == null) area = GetComponent<Collider2D>();
            TryGetComponent(out ownHealth);
        }

        void FixedUpdate()
        {
            if (area == null || (ownHealth != null && ownHealth.IsDead)) return;

            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(targetLayers);
            int count = area.Overlap(filter, overlaps);
            for (int i = 0; i < count; i++)
            {
                Health target = CombatQueries.FindHealth(overlaps[i]);
                if (target == null || target == ownHealth) continue;
                target.TryTakeDamage(new DamageInfo(damage, area.bounds.center, gameObject, returnsToSafeGround));
            }
        }
    }
}
