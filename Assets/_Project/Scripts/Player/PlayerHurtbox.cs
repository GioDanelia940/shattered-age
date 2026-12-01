using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Her hurtbox (D22): a narrow capsule child on the Player layer, from her chest to her back and from her feet to her
    /// head (the user, 2026-12-02: the body capsule took in her cape and the air in front of her). Every query on the
    /// Player layer finds it and only it: damage, enemies' senses, exits, pickups. Her movement capsule, on PlayerBody, is
    /// what meets the world. Each animation gives it its own shape (<see cref="ClipHurtbox"/>, D24: lower when she
    /// crouches, forward when she runs); for a clip without one, it's as built, dropping with her body while it's low
    /// (sliding, <see cref="PlayerController2D.LowBody"/>).
    /// </summary>
    [RequireComponent(typeof(PlayerController2D), typeof(CapsuleCollider2D))]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(10)] // after ClipHurtbox, so it knows whether the clip shaped the hurtbox
    public sealed class PlayerHurtbox : MonoBehaviour
    {
        [Tooltip("The hurtbox: a capsule on a child on the Player layer.")]
        [SerializeField] CapsuleCollider2D hurtbox;

        public CapsuleCollider2D Collider => hurtbox;

        PlayerController2D controller;
        CapsuleCollider2D bodyCollider;
        ClipHurtbox clips;
        Vector2 standingSize, standingOffset;
        float bodyStandingHeight;
        bool? applied; // whether it last set the low shape (true) or the standing one (false); null: a clip shaped it

        /// <summary>Set up from code (builders, tests).</summary>
        public void Configure(CapsuleCollider2D capsule)
        {
            hurtbox = capsule;
            Remember();
        }

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            bodyCollider = GetComponent<CapsuleCollider2D>();
            TryGetComponent(out clips);
            Remember();
        }

        void Remember()
        {
            if (hurtbox == null) return;
            standingSize = hurtbox.size;
            standingOffset = hurtbox.offset;
            if (bodyCollider != null && (controller == null || !controller.LowBody)) bodyStandingHeight = bodyCollider.size.y;
        }

        void FixedUpdate()
        {
            if (hurtbox == null) return;
            if (clips == null) TryGetComponent(out clips); // one added after Awake (tests)
            if (clips != null && clips.HasShape)
            {
                applied = null;
                return;
            }
            bool low = controller.LowBody;
            if (applied == low) return;
            applied = low;
            if (!low)
            {
                hurtbox.size = standingSize;
                hurtbox.offset = standingOffset;
                return;
            }
            // as much lower as her body is, feet where they were
            float share = bodyStandingHeight > 0f ? bodyCollider.size.y / bodyStandingHeight : 0.5f;
            float h = Mathf.Max(standingSize.y * share, standingSize.x);
            float bottom = standingOffset.y - standingSize.y * 0.5f;
            hurtbox.size = new Vector2(standingSize.x, h);
            hurtbox.offset = new Vector2(standingOffset.x, bottom + h * 0.5f);
        }
    }
}
