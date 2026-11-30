using System.Collections.Generic;
using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>Currency the player lost on death, waiting to be picked up (docs/design/core-loop.md).</summary>
    public readonly struct DroppedCurrency
    {
        public readonly string Room;
        public readonly Vector2 Position;
        public readonly int Amount;

        public DroppedCurrency(string room, Vector2 position, int amount)
        {
            Room = room;
            Position = position;
            Amount = amount;
        }

        public bool Exists => Amount > 0;
    }

    /// <summary>
    /// The running game's progress, held in the Core scene. <see cref="Current"/> is the only global accessor
    /// in runtime code (D9). It covers the current room, the respawn, carried and dropped currency, defeated
    /// enemies, unlocked abilities, and owned and equipped weapons. Progress is in memory for now; saving to disk
    /// comes with D8.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameSession : MonoBehaviour
    {
        [Tooltip("Where the player respawns until they rest somewhere.")]
        [SerializeField] RoomTransitionRequest defaultRespawn;
        [Tooltip("Raised when the player rests (dying counts as resting). The player refills health and heal charges.")]
        [SerializeField] EventChannel rested;
        [Tooltip("Weapon choices (the rest menu). The session equips the chosen weapon if the player owns it.")]
        [SerializeField] WeaponChannel weaponChosen;
        [Tooltip("Development: start with every ability unlocked, for testing. Turn it off for the real game, where " +
                 "abilities are found in the world. The debug menu can still switch single abilities off.")]
        [SerializeField] bool startWithAllAbilities;

        /// <summary>Development: whether a new session starts with every ability unlocked.</summary>
        public bool StartWithAllAbilities
        {
            get => startWithAllAbilities;
            set => startWithAllAbilities = value;
        }

        public static GameSession Current { get; private set; }

        /// <summary>Scene name of the room the player is in, or empty before the first room.</summary>
        public string CurrentRoom { get; private set; } = string.Empty;

        /// <summary>Where the player comes back after dying: the last rest point.</summary>
        public RoomTransitionRequest Respawn { get; private set; }

        /// <summary>Currency the player carries. It's also their exp.</summary>
        public int Currency { get; private set; }

        public DroppedCurrency Dropped { get; private set; }

        readonly HashSet<string> defeatedUntilRest = new HashSet<string>();
        readonly HashSet<string> defeatedForever = new HashSet<string>();
        readonly HashSet<AbilityId> abilities = new HashSet<AbilityId>();
        readonly HashSet<WeaponId> weapons = new HashSet<WeaponId> { StartingWeapon };

        /// <summary>The weapon every game starts with (docs/design/weapons.md).</summary>
        public const WeaponId StartingWeapon = WeaponId.Sword;

        /// <summary>The weapon in the player's hands. Always one they own.</summary>
        public WeaponId EquippedWeapon { get; private set; } = StartingWeapon;

        public bool HasWeapon(WeaponId weapon) => weapons.Contains(weapon);

        public void UnlockWeapon(WeaponId weapon) => weapons.Add(weapon);

        /// <summary>Debug menu and tests only. The starting weapon stays; taking the equipped one re-equips the starting weapon.</summary>
        public void RemoveWeapon(WeaponId weapon)
        {
            if (weapon == StartingWeapon) return;
            weapons.Remove(weapon);
            if (EquippedWeapon == weapon) EquippedWeapon = StartingWeapon;
        }

        /// <summary>Equips <paramref name="weapon"/> if the player owns it. Returns whether it's now equipped.</summary>
        public bool EquipWeapon(WeaponId weapon)
        {
            if (!weapons.Contains(weapon)) return false;
            EquippedWeapon = weapon;
            return true;
        }

        public bool HasAbility(AbilityId ability) => abilities.Contains(ability);

        public void UnlockAbility(AbilityId ability) => abilities.Add(ability);

        /// <summary>Debug menu and tests only: the game never takes abilities away.</summary>
        public void RemoveAbility(AbilityId ability) => abilities.Remove(ability);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        /// <summary>Set up from code (tests).</summary>
        public void Configure(RoomTransitionRequest respawn, EventChannel restedChannel = null, WeaponChannel weaponChannel = null)
        {
            defaultRespawn = respawn;
            Respawn = respawn;
            rested = restedChannel;
            if (isActiveAndEnabled && weaponChosen != null) weaponChosen.Raised -= OnWeaponChosen;
            weaponChosen = weaponChannel;
            if (isActiveAndEnabled && weaponChosen != null) weaponChosen.Raised += OnWeaponChosen;
        }

        void OnEnable()
        {
            if (weaponChosen != null) weaponChosen.Raised += OnWeaponChosen;
        }

        void OnDisable()
        {
            if (weaponChosen != null) weaponChosen.Raised -= OnWeaponChosen;
        }

        void OnWeaponChosen(WeaponId weapon) => EquipWeapon(weapon);

        /// <summary>Called by the RoomLoader once the player stands in a new room.</summary>
        public void NotifyRoomEntered(string room) => CurrentRoom = room ?? string.Empty;

        public void AddCurrency(int amount)
        {
            if (amount > 0) Currency += amount;
        }

        /// <summary>Gives back the dropped currency (the player touched its marker).</summary>
        public void RecoverDroppedCurrency()
        {
            if (!Dropped.Exists) return;
            Currency += Dropped.Amount;
            Dropped = default;
        }

        public bool IsDefeated(string id) => defeatedUntilRest.Contains(id) || defeatedForever.Contains(id);

        /// <summary>Remembers a defeated enemy: until the next rest, or for good (bosses).</summary>
        public void MarkDefeated(string id, bool forever)
        {
            if (string.IsNullOrEmpty(id)) return;
            (forever ? defeatedForever : defeatedUntilRest).Add(id);
        }

        /// <summary>
        /// Rest: <paramref name="at"/> becomes the respawn, defeated regular enemies come back (when their room
        /// next loads), and listeners on the rested channel refill the player.
        /// </summary>
        public void Rest(RoomTransitionRequest at)
        {
            Respawn = at;
            defeatedUntilRest.Clear();
            if (rested != null) rested.Raise();
        }

        /// <summary>
        /// The player died: everything carried drops at <paramref name="dropAt"/> in the current room, replacing an
        /// earlier drop (which is lost for good). Dying counts as resting at the current respawn.
        /// Returns where to send the player: the respawn room, reloaded so it starts fresh.
        /// </summary>
        public RoomTransitionRequest HandlePlayerDeath(Vector2 dropAt)
        {
            Dropped = Currency > 0 ? new DroppedCurrency(CurrentRoom, dropAt, Currency) : default;
            Currency = 0;
            Rest(Respawn);
            return Respawn.WithReload();
        }

        void Awake()
        {
            if (Current != null && Current != this)
                Debug.LogWarning($"{name}: a second GameSession replaced the one on {Current.name}.", this);
            Current = this;
            Respawn = defaultRespawn;
            if (startWithAllAbilities)
                foreach (AbilityId ability in System.Enum.GetValues(typeof(AbilityId))) abilities.Add(ability);
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
