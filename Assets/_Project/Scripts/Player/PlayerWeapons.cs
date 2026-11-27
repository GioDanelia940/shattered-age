using System.Collections.Generic;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// The player's weapons (D13): the catalog of every <see cref="WeaponDefinition"/> in the game, and which one is in
    /// <see cref="PlayerCombat"/>'s hands. With a <see cref="GameSession"/>, the session decides what's owned and
    /// equipped (the rest menu changes it through a channel), and this applies it each physics step. Without one
    /// (the sandbox, tests), every catalog weapon can be equipped with <see cref="Equip"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerCombat))]
    [DisallowMultipleComponent]
    public sealed class PlayerWeapons : MonoBehaviour
    {
        [Tooltip("Every weapon in the game, in menu order.")]
        [SerializeField] List<WeaponDefinition> catalog = new List<WeaponDefinition>();
        [Tooltip("Equipped when there's no game session (the sandbox).")]
        [SerializeField] WeaponId withoutSession = WeaponId.SwordAndShield;

        public IReadOnlyList<WeaponDefinition> Catalog => catalog;

        /// <summary>The weapon in hand.</summary>
        public WeaponDefinition Equipped => combat != null ? combat.Weapon : null;

        PlayerCombat combat;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(IEnumerable<WeaponDefinition> weapons, WeaponId equippedWithoutSession = WeaponId.SwordAndShield)
        {
            catalog = new List<WeaponDefinition>(weapons);
            withoutSession = equippedWithoutSession;
            Apply();
        }

        public WeaponDefinition Find(WeaponId id)
        {
            foreach (WeaponDefinition weapon in catalog)
                if (weapon != null && weapon.id == id) return weapon;
            return null;
        }

        /// <summary>Owned weapons in catalog order: the session's, or every catalog weapon without a session.</summary>
        public List<WeaponDefinition> Owned()
        {
            var owned = new List<WeaponDefinition>();
            GameSession session = GameSession.Current;
            foreach (WeaponDefinition weapon in catalog)
                if (weapon != null && (session == null || session.HasWeapon(weapon.id))) owned.Add(weapon);
            return owned;
        }

        /// <summary>
        /// Equips a weapon now. With a session it must be owned (the session keeps the choice); without one, any
        /// catalog weapon. Returns whether it's in hand. The rest menu goes through the session's channel instead (D14).
        /// </summary>
        public bool Equip(WeaponId id)
        {
            GameSession session = GameSession.Current;
            if (session != null && !session.EquipWeapon(id)) return false;
            if (session == null) withoutSession = id;
            Apply();
            return Equipped != null && Equipped.id == id;
        }

        void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            Apply();
        }

        void FixedUpdate() => Apply();

        void Apply()
        {
            if (combat == null) combat = GetComponent<PlayerCombat>();
            GameSession session = GameSession.Current;
            WeaponId wanted = session != null ? session.EquippedWeapon : withoutSession;
            if (combat.Weapon != null && combat.Weapon.id == wanted && catalog.Contains(combat.Weapon)) return;
            WeaponDefinition weapon = Find(wanted);
            if (weapon != null) combat.Weapon = weapon;
        }
    }
}
