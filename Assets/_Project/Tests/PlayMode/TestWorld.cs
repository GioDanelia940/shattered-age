using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.Enemies;
using ShatteredAge.Player;
using ShatteredAge.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShatteredAge.Tests
{
    /// <summary>The parts of a test player, built by <see cref="TestWorld.CreatePlayer"/>.</summary>
    public sealed class TestPlayer
    {
        public GameObject GameObject;
        public PlayerController2D Controller;
        public PlayerCombat Combat;
        public PlayerDamageResponse DamageResponse;
        public PlayerInteractor Interactor;
        public PlayerHealing Healing;
        public PlayerSafeGround SafeGround;
        public PlayerAbilities Abilities;
        public PlayerDash Dash;
        public PlayerSprint Sprint;
        public PlayerLook Look;
        public PlayerSlide Slide;
        public PlayerDownSlam Slam;
        public PlayerGuard Guard;
        public PlayerWeapons Weapons;
        public Health Health;
        public Rigidbody2D Body;

        /// <summary>Feet position (the pivot).</summary>
        public Vector2 Feet => Body.position;
    }

    /// <summary>
    /// Builds test worlds in code with default settings (D11) and destroys everything it made.
    /// Create one in [SetUp] and call <see cref="Cleanup"/> in [TearDown].
    /// </summary>
    public sealed class TestWorld
    {
        public readonly int GroundLayer;
        public readonly int PlayerLayer;
        /// <summary>The player's movement capsule's layer (D22); <see cref="PlayerLayer"/> is her hurtbox's.</summary>
        public readonly int PlayerBodyLayer;
        public readonly int EnemyLayer;
        public readonly int InteractableLayer;
        public readonly int HazardLayer;
        public readonly int EnemyHitboxLayer;
        public readonly int OneWayLayer;
        public readonly PlayerMovementSettings Movement;
        public readonly WeaponDefinition Attack;
        public readonly PlayerHealingSettings Healing;
        public readonly PlayerDashSettings Dash;
        public readonly PlayerSprintSettings Sprint;
        public readonly PlayerSlideSettings Slide;
        public readonly PlayerDownSlamSettings Slam;
        public readonly PlayerGuardSettings Guard;

        /// <summary>
        /// Each weapon's preset (docs/design/weapons.md), with the test layers. Players' catalogs use these, except
        /// that the sword-and-shield slot is <see cref="Attack"/>, the plain sword without the shield trait, so the
        /// base combat tests are unaffected. Tests of the shield use this dictionary's sword and shield.
        /// </summary>
        public readonly Dictionary<WeaponId, WeaponDefinition> Weapons = new Dictionary<WeaponId, WeaponDefinition>();

        /// <summary>Abilities the next created players have (no GameSession). Empty by default: plain movement.</summary>
        public readonly List<AbilityId> PlayerAbilities = new List<AbilityId>();

        readonly List<Object> spawned = new List<Object>();

        public TestWorld()
        {
            GroundLayer = LayerMask.NameToLayer("Ground");
            PlayerLayer = LayerMask.NameToLayer("Player");
            PlayerBodyLayer = LayerMask.NameToLayer("PlayerBody");
            EnemyLayer = LayerMask.NameToLayer("Enemy");
            InteractableLayer = LayerMask.NameToLayer("Interactable");
            HazardLayer = LayerMask.NameToLayer("Hazard");
            EnemyHitboxLayer = LayerMask.NameToLayer("EnemyHitbox");
            OneWayLayer = LayerMask.NameToLayer("OneWayPlatform");
            Assert.That(GroundLayer >= 0 && PlayerLayer >= 0 && EnemyLayer >= 0 && InteractableLayer >= 0 && HazardLayer >= 0,
                "Ground/Player/Enemy/Interactable/Hazard layers missing from Tags and Layers.");

            Movement = Track(ScriptableObject.CreateInstance<PlayerMovementSettings>());
            Movement.groundLayers = (1 << GroundLayer) | (1 << OneWayLayer);
            Movement.oneWayLayers = 1 << OneWayLayer;
            Attack = Track(ScriptableObject.CreateInstance<WeaponDefinition>());
            Attack.targetLayers = (1 << EnemyLayer) | (1 << EnemyHitboxLayer); // enemies and their shots
            Healing = Track(ScriptableObject.CreateInstance<PlayerHealingSettings>());
            Dash = Track(ScriptableObject.CreateInstance<PlayerDashSettings>());
            Sprint = Track(ScriptableObject.CreateInstance<PlayerSprintSettings>());
            Slide = Track(ScriptableObject.CreateInstance<PlayerSlideSettings>());
            Slam = Track(ScriptableObject.CreateInstance<PlayerDownSlamSettings>());
            Slam.targetLayers = (1 << EnemyLayer) | (1 << GroundLayer);
            Guard = Track(ScriptableObject.CreateInstance<PlayerGuardSettings>());
            Guard.perfectBlock = true; // off in the game for now (docs/todo.md); the parry tests keep it covered
            LayerMask bounceOff = (1 << EnemyLayer) | (1 << EnemyHitboxLayer) | (1 << HazardLayer);
            foreach (WeaponId id in Enum.GetValues(typeof(WeaponId)))
                Weapons[id] = Track(WeaponPresets.Create(id, Attack.targetLayers, bounceOff));
        }

        /// <summary>A running GameSession (respawn <paramref name="respawn"/>), listening to <paramref name="weaponChosen"/> if given.</summary>
        public GameSession CreateSession(RoomTransitionRequest respawn, EventChannel rested = null, WeaponChannel weaponChosen = null)
        {
            var go = Track(new GameObject("TestSession"));
            go.SetActive(false);
            var session = go.AddComponent<GameSession>();
            session.Configure(respawn, rested, weaponChosen);
            go.SetActive(true);
            return session;
        }

        /// <summary>Destroys every object and asset this world created.</summary>
        public void Cleanup()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

        /// <summary>Registers an object to be destroyed in <see cref="Cleanup"/>.</summary>
        public T Track<T>(T obj) where T : Object
        {
            spawned.Add(obj);
            return obj;
        }

        // ---------- Geometry ----------

        public GameObject CreateBlock(Vector2 center, Vector2 size)
        {
            var go = Track(new GameObject("TestBlock") { layer = GroundLayer });
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = size;
            return go;
        }

        /// <summary>A 1-unit-thick floor from <paramref name="left"/> to <paramref name="right"/> with its top at <paramref name="top"/>.</summary>
        public GameObject CreateGround(float left, float right, float top = 0f) =>
            CreateBlock(new Vector2((left + right) * 0.5f, top - 0.5f), new Vector2(right - left, 1f));

        /// <summary>
        /// A solid slope on the Ground layer whose surface runs straight from <paramref name="from"/> to
        /// <paramref name="to"/> (left to right), filled down to a unit below the lower end.
        /// </summary>
        public GameObject CreateSlope(Vector2 from, Vector2 to)
        {
            var go = Track(new GameObject("TestSlope") { layer = GroundLayer });
            float bottom = Mathf.Min(from.y, to.y) - 1f;
            go.AddComponent<PolygonCollider2D>().points = new[]
            {
                from, to, new Vector2(to.x, bottom), new Vector2(from.x, bottom),
            };
            return go;
        }

        /// <summary>
        /// Jump-through stairs (OneWayPlatform layer, as the builder makes them): a one-way edge from <paramref name="from"/>
        /// to <paramref name="to"/>. Walked past from a floor, jumped onto, walked up, dropped through.
        /// </summary>
        public GameObject CreateJumpThroughStairs(Vector2 from, Vector2 to)
        {
            var go = Track(new GameObject("TestStairs") { layer = OneWayLayer });
            var edge = go.AddComponent<EdgeCollider2D>();
            edge.points = new[] { from, to };
            edge.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            effector.useColliderMask = false;
            effector.useSideFriction = false;
            effector.useSideBounce = false;
            return go;
        }

        /// <summary>A slope rising at <paramref name="degrees"/> from <paramref name="startX"/> on y = 0 over <paramref name="run"/> units, with flat ground before and after it. Returns its height.</summary>
        public float CreateHill(float startX, float run, float degrees, float left = -20f, float right = 60f)
        {
            float height = run * Mathf.Tan(degrees * Mathf.Deg2Rad);
            CreateGround(left, startX);
            CreateSlope(new Vector2(startX, 0f), new Vector2(startX + run, height));
            CreateGround(startX + run, right, height);
            return height;
        }

        // ---------- Actors ----------

        /// <summary>
        /// A player with the real collider shape, movement, attack, health (5 HP, 1 s invulnerability), damage response,
        /// interactor, heal charges (refilled by <paramref name="rested"/> if given), safe-ground tracking, and dash.
        /// Without a GameSession it has the abilities in <see cref="PlayerAbilities"/>; with one, the session's unlocks count.
        /// </summary>
        public TestPlayer CreatePlayer(Vector2 feet, EventChannel rested = null)
        {
            var go = Track(new GameObject("TestPlayer") { layer = PlayerBodyLayer });
            go.SetActive(false); // so Awake runs after everything is assigned
            go.transform.position = feet;
            var collider = go.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(0.8f, 1.9f);
            collider.offset = new Vector2(0f, 0.95f);
            // her hurtbox (D22), as the Player prefab's: what the Player layer's queries find
            var hurtbox = new GameObject("Hurtbox") { layer = PlayerLayer }.AddComponent<CapsuleCollider2D>();
            hurtbox.transform.SetParent(go.transform, false);
            hurtbox.size = new Vector2(0.38f, 1.85f);
            hurtbox.offset = new Vector2(0f, 0.925f);
            var health = go.AddComponent<Health>();
            health.Configure(5, 1f);
            var controller = go.AddComponent<PlayerController2D>();
            controller.Settings = Movement;
            go.AddComponent<PlayerHurtbox>().Configure(hurtbox);
            var combat = go.AddComponent<PlayerCombat>();
            combat.Weapon = Attack;
            var damageResponse = go.AddComponent<PlayerDamageResponse>();
            var interactor = go.AddComponent<PlayerInteractor>();
            interactor.InteractableLayers = 1 << InteractableLayer;
            var healing = go.AddComponent<PlayerHealing>();
            healing.Settings = Healing;
            healing.Rested = rested;
            var safeGround = go.AddComponent<PlayerSafeGround>();
            safeGround.HazardLayers = 1 << HazardLayer;
            var abilities = go.AddComponent<PlayerAbilities>();
            foreach (AbilityId ability in PlayerAbilities) abilities.SetWithoutSession(ability, true);
            var dash = go.AddComponent<PlayerDash>();
            dash.Settings = Dash;
            go.AddComponent<PlayerNoise>();
            var sprint = go.AddComponent<PlayerSprint>();
            sprint.Settings = Sprint;
            var look = go.AddComponent<PlayerLook>();
            var slide = go.AddComponent<PlayerSlide>();
            slide.Settings = Slide;
            var slam = go.AddComponent<PlayerDownSlam>();
            slam.Settings = Slam;
            var guard = go.AddComponent<PlayerGuard>();
            guard.Settings = Guard;
            var weapons = go.AddComponent<PlayerWeapons>();
            weapons.Configure(new[] { Attack, Weapons[WeaponId.Greatsword], Weapons[WeaponId.TwinDaggers], Weapons[WeaponId.Spear] });
            go.SetActive(true);

            return new TestPlayer
            {
                GameObject = go,
                Controller = controller,
                Combat = combat,
                DamageResponse = damageResponse,
                Interactor = interactor,
                Healing = healing,
                SafeGround = safeGround,
                Abilities = abilities,
                Dash = dash,
                Sprint = sprint,
                Look = look,
                Slide = slide,
                Slam = slam,
                Guard = guard,
                Weapons = weapons,
                Health = health,
                Body = go.GetComponent<Rigidbody2D>(),
            };
        }

        /// <summary>Spawns a player with its feet just above y = 0 and waits until it stands on the ground.</summary>
        public IEnumerator CreatePlayerOnGround(float x, Action<TestPlayer> created, EventChannel rested = null)
        {
            TestPlayer player = CreatePlayer(new Vector2(x, 0.02f), rested);
            created(player);
            yield return WaitUntilGrounded(player.Controller);
        }

        /// <summary>Spikes: a trigger on the Hazard layer that hurts the player and sends them back to safe ground.</summary>
        public ContactDamage CreateHazard(float xMin, float xMax, float yMin, float yMax)
        {
            var go = Track(new GameObject("TestHazard") { layer = HazardLayer });
            go.SetActive(false);
            go.transform.position = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
            var area = go.AddComponent<BoxCollider2D>();
            area.isTrigger = true;
            area.size = new Vector2(xMax - xMin, yMax - yMin);
            var damage = go.AddComponent<ContactDamage>();
            damage.TargetLayers = 1 << PlayerLayer;
            damage.ReturnsToSafeGround = true;
            go.SetActive(true);
            return damage;
        }

        /// <summary>A 1×1 box on the Enemy layer with 10 HP and no invulnerability.</summary>
        public Health CreateTarget(Vector2 center)
        {
            var go = Track(new GameObject("TestTarget") { layer = EnemyLayer });
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            var health = go.AddComponent<Health>();
            health.Configure(10, 0f);
            return health;
        }

        /// <summary>A walker shaped like the Crawler: 3 HP, contact damage against the Player layer.</summary>
        public PatrolWalker CreateWalker(Vector2 feet)
        {
            var go = Track(new GameObject("TestWalker") { layer = EnemyLayer });
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<Rigidbody2D>().gravityScale = 4f;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.2f, 0.8f);
            box.offset = new Vector2(0f, 0.4f);
            go.AddComponent<Health>().Configure(3, 0f);
            var walker = go.AddComponent<PatrolWalker>();
            walker.GroundLayers = 1 << GroundLayer;
            go.AddComponent<ContactDamage>().TargetLayers = 1 << PlayerLayer;
            go.SetActive(true);
            return walker;
        }

        /// <summary>An Armoured walker (5 HP, slow, contact damage), facing right: front hits bounce off unless heavy or from above.</summary>
        public PatrolWalker CreateArmoured(Vector2 feet)
        {
            var go = Track(new GameObject("TestArmoured") { layer = EnemyLayer });
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<Rigidbody2D>().gravityScale = 4f;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.4f, 1.4f);
            box.offset = new Vector2(0f, 0.7f);
            go.AddComponent<Health>().Configure(5, 0f);
            var walker = go.AddComponent<PatrolWalker>();
            walker.GroundLayers = 1 << GroundLayer;
            walker.MoveSpeed = 0f; // stands still in tests, so its facing stays known
            go.AddComponent<ArmouredFront>();
            go.SetActive(true);
            return walker;
        }

        /// <summary>A Charger: a walker (4 HP, contact damage) with the lunge attack, facing right.</summary>
        public Lunger CreateCharger(Vector2 feet)
        {
            var go = Track(new GameObject("TestCharger") { layer = EnemyLayer });
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<Rigidbody2D>().gravityScale = 4f;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.4f, 1f);
            box.offset = new Vector2(0f, 0.5f);
            go.AddComponent<Health>().Configure(4, 0f);
            var walker = go.AddComponent<PatrolWalker>();
            walker.GroundLayers = 1 << GroundLayer;
            go.AddComponent<ContactDamage>().TargetLayers = 1 << PlayerLayer;
            var lunger = go.AddComponent<Lunger>();
            lunger.Configure(1 << PlayerLayer, 1 << GroundLayer);
            go.SetActive(true);
            return lunger;
        }

        /// <summary>An inactive shot template (1 HP, trigger on EnemyHitbox) for shooters to clone, or to launch by hand.</summary>
        public Projectile CreateProjectileTemplate()
        {
            var go = Track(new GameObject("TestShot") { layer = EnemyHitboxLayer });
            go.SetActive(false);
            go.AddComponent<Rigidbody2D>();
            var circle = go.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.25f;
            go.AddComponent<Health>().Configure(1, 0f);
            return go.AddComponent<Projectile>();
        }

        /// <summary>A Shooter (3 HP) that fires clones of <paramref name="shot"/>; every shot it fires is tracked for cleanup.</summary>
        public Shooter CreateShooter(Vector2 feet, Projectile shot)
        {
            var go = Track(new GameObject("TestShooter") { layer = EnemyLayer });
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<Rigidbody2D>().gravityScale = 4f;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1f, 1.6f);
            box.offset = new Vector2(0f, 0.8f);
            go.AddComponent<Health>().Configure(3, 0f);
            var shooter = go.AddComponent<Shooter>();
            shooter.Configure(1 << PlayerLayer, 1 << GroundLayer, shot);
            shooter.Fired += fired => Track(fired.gameObject);
            go.SetActive(true);
            return shooter;
        }

        /// <summary>A jump-through floor (OneWayPlatform layer, PlatformEffector2D) centred on <paramref name="centre"/>.</summary>
        public GameObject CreateOneWayPlatform(Vector2 centre, Vector2 size)
        {
            var go = Track(new GameObject("TestOneWayFloor") { layer = OneWayLayer });
            go.transform.position = centre;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;
            // The layer matrix decides who it holds up (D22): its own mask, if used, would hold up her hurtbox too, and that
            // would keep her on it after her body drops through.
            effector.useColliderMask = false;
            effector.useSideFriction = false;
            effector.useSideBounce = false;
            return go;
        }

        /// <summary>A solid moving platform (Ground layer) centred on <paramref name="centre"/>, shuttling by <paramref name="travel"/>.</summary>
        public MovingPlatform CreateMovingPlatform(Vector2 centre, Vector2 size, Vector2 travel, float speed = 3f, float pause = 0.5f)
        {
            var go = Track(new GameObject("TestMovingPlatform") { layer = GroundLayer });
            go.SetActive(false);
            go.transform.position = centre;
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<BoxCollider2D>().size = size;
            var platform = go.AddComponent<MovingPlatform>();
            platform.Configure(travel, speed, pause);
            go.SetActive(true);
            return platform;
        }

        /// <summary>A crumbling platform (Ground layer) centred on <paramref name="centre"/> that reacts to the Player layer.</summary>
        public CrumblingPlatform CreateCrumblingPlatform(Vector2 centre, Vector2 size)
        {
            var go = Track(new GameObject("TestCrumblingPlatform") { layer = GroundLayer });
            go.SetActive(false);
            go.transform.position = centre;
            go.AddComponent<BoxCollider2D>().size = size;
            var crumbling = go.AddComponent<CrumblingPlatform>();
            crumbling.Configure(1 << PlayerLayer);
            go.SetActive(true);
            return crumbling;
        }

        /// <summary>A Flyer (2 HP, contact damage, no gravity) centred on <paramref name="centre"/>, with a visual child to shake.</summary>
        public Diver CreateFlyer(Vector2 centre)
        {
            var go = Track(new GameObject("TestFlyer") { layer = EnemyLayer });
            go.SetActive(false);
            go.transform.position = centre;
            go.AddComponent<Rigidbody2D>().gravityScale = 0f;
            go.AddComponent<BoxCollider2D>().size = new Vector2(1.1f, 0.8f);
            go.AddComponent<Health>().Configure(2, 0f);
            go.AddComponent<ContactDamage>().TargetLayers = 1 << PlayerLayer;
            var visual = new GameObject("Visual").transform;
            visual.SetParent(go.transform, false);
            var telegraph = new GameObject("Telegraph");
            telegraph.transform.SetParent(go.transform, false);
            var diver = go.AddComponent<Diver>();
            diver.Configure(1 << PlayerLayer, 1 << GroundLayer, telegraph, visual);
            go.SetActive(true);
            return diver;
        }

        // ---------- Waiting (in physics steps) ----------

        /// <summary>Number of physics steps in <paramref name="seconds"/>.</summary>
        public static int Steps(float seconds) => Mathf.CeilToInt(seconds / Time.fixedDeltaTime);

        public static IEnumerator WaitSeconds(float seconds)
        {
            for (int i = 0; i < Steps(seconds); i++)
                yield return new WaitForFixedUpdate();
        }

        /// <summary>Waits physics steps until <paramref name="condition"/> holds, then asserts it did within <paramref name="maxSeconds"/>.</summary>
        public static IEnumerator WaitUntil(Func<bool> condition, float maxSeconds, string failMessage)
        {
            for (int guard = Steps(maxSeconds); guard > 0 && !condition(); guard--)
                yield return new WaitForFixedUpdate();
            Assert.That(condition(), Is.True, failMessage);
        }

        public static IEnumerator WaitUntilGrounded(PlayerController2D controller) =>
            WaitUntil(() => controller.IsGrounded, 1f, "player never touched the ground");
    }
}
