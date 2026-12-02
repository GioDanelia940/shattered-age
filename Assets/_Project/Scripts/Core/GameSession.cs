using System;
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
    /// enemies, unlocked abilities, and owned and equipped weapons.
    ///
    /// Saving (D8, D25): <see cref="Begin"/> plays a save slot, one whole campaign, and from then on the session keeps
    /// that slot up to date by itself. Resting (and dying), unlocks, weapons and beaten bosses are written at once;
    /// small changes (currency) within <c>saveInterval</c>; and quitting writes the rest. There is no manual save or
    /// load. A load puts her at her last rest point. A session that never began a slot (Play pressed in a room scene,
    /// tests) is never saved.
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
        [Tooltip("Seconds between writes of small changes (currency). Resting, dying, unlocks and quitting write at once.")]
        [SerializeField, Min(0f)] float saveInterval = 2f;

        /// <summary>Development: whether a new session starts with every ability unlocked.</summary>
        public bool StartWithAllAbilities
        {
            get => startWithAllAbilities;
            set => startWithAllAbilities = value;
        }

        public static GameSession Current { get; private set; }

        /// <summary>The save slots. The game's own folder unless set (tests use a folder of their own).</summary>
        public SaveStore Store
        {
            get => store ??= new SaveStore(SaveStore.DefaultDirectory);
            set => store = value;
        }

        /// <summary>The slot this campaign saves to, or -1: a session that saves nothing (development, tests).</summary>
        public int ActiveSlot { get; private set; } = -1;

        /// <summary>Seconds played in this campaign (game time: menus and pauses don't count).</summary>
        public double PlaySeconds { get; private set; }

        SaveStore store;
        bool dirty;
        float nextSave;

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

        public void UnlockWeapon(WeaponId weapon)
        {
            if (weapons.Add(weapon)) SaveNow();
        }

        /// <summary>Debug menu and tests only. The starting weapon stays; taking the equipped one re-equips the starting weapon.</summary>
        public void RemoveWeapon(WeaponId weapon)
        {
            if (weapon == StartingWeapon) return;
            weapons.Remove(weapon);
            if (EquippedWeapon == weapon) EquippedWeapon = StartingWeapon;
            dirty = true;
        }

        /// <summary>Equips <paramref name="weapon"/> if the player owns it. Returns whether it's now equipped.</summary>
        public bool EquipWeapon(WeaponId weapon)
        {
            if (!weapons.Contains(weapon)) return false;
            if (EquippedWeapon != weapon)
            {
                EquippedWeapon = weapon;
                SaveNow();
            }
            return true;
        }

        public bool HasAbility(AbilityId ability) => abilities.Contains(ability);

        public void UnlockAbility(AbilityId ability)
        {
            if (abilities.Add(ability)) SaveNow();
        }

        /// <summary>Debug menu and tests only: the game never takes abilities away.</summary>
        public void RemoveAbility(AbilityId ability)
        {
            if (abilities.Remove(ability)) dirty = true;
        }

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
            if (amount <= 0) return;
            Currency += amount;
            dirty = true;
        }

        /// <summary>Gives back the dropped currency (the player touched its marker).</summary>
        public void RecoverDroppedCurrency()
        {
            if (!Dropped.Exists) return;
            Currency += Dropped.Amount;
            Dropped = default;
            dirty = true;
        }

        public bool IsDefeated(string id) => defeatedUntilRest.Contains(id) || defeatedForever.Contains(id);

        /// <summary>Remembers a defeated enemy: until the next rest, or for good (bosses).</summary>
        public void MarkDefeated(string id, bool forever)
        {
            if (string.IsNullOrEmpty(id)) return;
            if (!forever)
                defeatedUntilRest.Add(id); // not saved: a load is a rest, which brings them back anyway
            else if (defeatedForever.Add(id))
                SaveNow();
        }

        /// <summary>
        /// Rest: <paramref name="at"/> becomes the respawn, defeated regular enemies come back (when their room
        /// next loads), and listeners on the rested channel refill the player.
        /// </summary>
        public void Rest(RoomTransitionRequest at)
        {
            Respawn = at;
            defeatedUntilRest.Clear();
            SaveNow();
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

        /// <summary>
        /// Plays the campaign in <paramref name="slot"/> (D25): its saved progress, or a new campaign if it's empty or
        /// can't be read. She'll be at her last rest point (the start, for a new one), refilled as after a rest, with
        /// regular enemies back. A new campaign is written at once, so its slot shows as used. The caller takes her to
        /// <see cref="Respawn"/>.
        /// </summary>
        public void Begin(int slot)
        {
            if (!SaveStore.IsSlot(slot)) return;
            SaveData data = Store.Load(slot);
            ResetProgress();
            if (data != null) Apply(data);
            if (startWithAllAbilities) UnlockAllAbilities(); // testing (the user, 2026-11-30)
            ActiveSlot = slot;
            if (data == null) SaveNow();
            if (rested != null) rested.Raise();
        }

        /// <summary>Saves and stops saving (back to the title). The progress stays in memory until the next <see cref="Begin"/>.</summary>
        public void End()
        {
            SaveNow();
            ActiveSlot = -1;
        }

        /// <summary>Writes the campaign to its slot now, if it has one. A failed write is logged; the game goes on.</summary>
        public void SaveNow()
        {
            if (ActiveSlot < 0) return;
            try
            {
                Store.Save(ActiveSlot, ToSaveData());
                dirty = false;
                nextSave = Time.unscaledTime + saveInterval;
            }
            catch (Exception e)
            {
                Debug.LogError($"{name}: couldn't write save slot {ActiveSlot + 1}: {e.Message}", this);
            }
        }

        /// <summary>The campaign as it's saved.</summary>
        public SaveData ToSaveData()
        {
            var data = new SaveData
            {
                savedAt = DateTime.UtcNow.ToString("o"),
                playSeconds = PlaySeconds,
                respawnRoom = Respawn.Room ?? string.Empty,
                respawnSpawn = Respawn.Spawn ?? string.Empty,
                currency = Currency,
                equippedWeapon = EquippedWeapon.ToString(),
            };
            if (Dropped.Exists)
            {
                data.droppedRoom = Dropped.Room;
                data.droppedX = Dropped.Position.x;
                data.droppedY = Dropped.Position.y;
                data.droppedAmount = Dropped.Amount;
            }
            foreach (AbilityId ability in abilities) data.abilities.Add(ability.ToString());
            foreach (WeaponId weapon in weapons) data.weapons.Add(weapon.ToString());
            data.defeatedForever.AddRange(defeatedForever);
            data.abilities.Sort();
            data.weapons.Sort();
            data.defeatedForever.Sort();
            return data;
        }

        /// <summary>A fresh campaign: the start as respawn, nothing carried, nothing unlocked but the starting weapon.</summary>
        void ResetProgress()
        {
            CurrentRoom = string.Empty;
            Respawn = defaultRespawn;
            Currency = 0;
            Dropped = default;
            defeatedUntilRest.Clear();
            defeatedForever.Clear();
            abilities.Clear();
            weapons.Clear();
            weapons.Add(StartingWeapon);
            EquippedWeapon = StartingWeapon;
            PlaySeconds = 0;
            dirty = false;
        }

        void Apply(SaveData data)
        {
            if (!string.IsNullOrEmpty(data.respawnRoom)) Respawn = new RoomTransitionRequest(data.respawnRoom, data.respawnSpawn);
            Currency = Mathf.Max(0, data.currency);
            if (data.droppedAmount > 0)
                Dropped = new DroppedCurrency(data.droppedRoom, new Vector2(data.droppedX, data.droppedY), data.droppedAmount);
            foreach (string saved in data.abilities)
                if (Enum.TryParse(saved, out AbilityId ability)) abilities.Add(ability);
            foreach (string saved in data.weapons)
                if (Enum.TryParse(saved, out WeaponId weapon)) weapons.Add(weapon);
            if (Enum.TryParse(data.equippedWeapon, out WeaponId equipped) && weapons.Contains(equipped)) EquippedWeapon = equipped;
            foreach (string id in data.defeatedForever)
                if (!string.IsNullOrEmpty(id)) defeatedForever.Add(id);
            PlaySeconds = Math.Max(0, data.playSeconds);
        }

        void UnlockAllAbilities()
        {
            foreach (AbilityId ability in Enum.GetValues(typeof(AbilityId))) abilities.Add(ability);
        }

        void Awake()
        {
            if (Current != null && Current != this)
                Debug.LogWarning($"{name}: a second GameSession replaced the one on {Current.name}.", this);
            Current = this;
            Respawn = defaultRespawn;
            if (startWithAllAbilities) UnlockAllAbilities();
        }

        void Update()
        {
            if (ActiveSlot < 0) return;
            PlaySeconds += Time.deltaTime; // stops while a menu stops time
            if (dirty && Time.unscaledTime >= nextSave) SaveNow();
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) SaveNow();
        }

        void OnApplicationQuit() => SaveNow();

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
