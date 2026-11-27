using System.Collections.Generic;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Remembers the last place the player stood safely: grounded, with ground right under the centre (not hanging
    /// over an edge) that won't move or vanish (no <see cref="IUnstableGround"/>), and touching no hazard. Hazards send the player back here, and dropped currency lands here.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D), typeof(CapsuleCollider2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerSafeGround : MonoBehaviour
    {
        [Tooltip("Layers that hurt and send the player back (normally Hazard).")]
        [SerializeField] LayerMask hazardLayers;
        [Tooltip("How far below the feet the centre probe looks for ground, in units.")]
        [SerializeField, Min(0f)] float probeDistance = 0.2f;

        public LayerMask HazardLayers
        {
            get => hazardLayers;
            set => hazardLayers = value;
        }

        /// <summary>Feet position of the last safe spot.</summary>
        public Vector2 LastSafePosition { get; private set; }

        PlayerController2D controller;
        Rigidbody2D body;
        Collider2D bodyCollider;
        readonly List<Collider2D> hazardHits = new List<Collider2D>(2);

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CapsuleCollider2D>();
            LastSafePosition = transform.position;
        }

        void FixedUpdate()
        {
            if (!controller.IsGrounded || controller.Settings == null) return;

            Vector2 feet = body.position;
            const float start = 0.1f;
            RaycastHit2D ground = Physics2D.Raycast(feet + Vector2.up * start, Vector2.down, start + probeDistance, controller.Settings.groundLayers);
            if (ground.collider == null || ground.collider.GetComponentInParent<IUnstableGround>() != null) return;

            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(hazardLayers);
            if (bodyCollider.Overlap(filter, hazardHits) > 0) return;

            LastSafePosition = feet;
        }
    }
}
