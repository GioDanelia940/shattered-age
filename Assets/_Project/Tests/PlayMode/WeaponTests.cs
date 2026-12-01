using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.Enemies;
using ShatteredAge.Player;
using ShatteredAge.World;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The four weapons and their traits (docs/design/weapons.md, D13). Built in code (D11).</summary>
    public class WeaponTests
    {
        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null; // let Destroy finish, so the next test's GameSession doesn't meet this one
        }

        IEnumerator PlayerWith(WeaponId weapon)
        {
            world.CreateGround(-20f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            Assert.That(player.Weapons.Equip(weapon), Is.True, "setup: equip " + weapon);
            Assert.That(player.Combat.Weapon.id, Is.EqualTo(weapon));
        }

        /// <summary>Press and keep holding through the normal swing and a full charge, then let go.</summary>
        IEnumerator ChargeAndRelease()
        {
            WeaponDefinition weapon = player.Combat.Weapon;
            player.Combat.AttackHeld = true;
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsCharging, weapon.TotalDuration + 0.2f, "holding after the swing should start charging");
            yield return WaitUntil(() => player.Combat.IsCharged, weapon.chargeSeconds + 0.2f, "the charge never filled");
            player.Combat.AttackHeld = false;
            yield return WaitUntil(() => player.Combat.IsAttacking && player.Combat.IsHeavy, 0.2f, "releasing should start the charged attack");
            yield return WaitUntil(() => !player.Combat.IsAttacking, weapon.HeavyDuration + 0.2f, "the charged attack never finished");
        }

        // ---------- Two-handed sword ----------

        [UnityTest]
        public IEnumerator Greatsword_HitsForTwo_AndANormalSwingBreaksArmour()
        {
            // A plain sword swing bounces off this front (ArmouredTests); the greatsword's doesn't.
            world.CreateGround(-20f, 30f);
            yield return world.CreatePlayerOnGround(1.9f, p => player = p);
            PatrolWalker armoured = world.CreateArmoured(new Vector2(0f, 0.02f)); // faces right, toward the player
            Health armour = armoured.GetComponent<Health>();

            Assert.That(player.Weapons.Equip(WeaponId.Greatsword), Is.True);
            WeaponDefinition greatsword = player.Combat.Weapon;
            Assert.That(greatsword.TotalDuration, Is.EqualTo(0.5f).Within(0.01f), "a slow swing");
            player.Controller.Face(-1);
            player.Combat.PressAttack();
            yield return WaitSeconds(greatsword.TotalDuration + 0.1f);
            Assert.That(armour.Current, Is.EqualTo(armour.Max - 2), "every greatsword hit is heavy, and deals 2");
        }

        [UnityTest]
        public IEnumerator Greatsword_RootsThePlayerWhileSwinging()
        {
            yield return PlayerWith(WeaponId.Greatsword);
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.4f);
            float runSpeed = player.Controller.Velocity.x;
            Assert.That(runSpeed, Is.EqualTo(world.Movement.maxRunSpeed).Within(0.2f), "setup: running at full speed");

            player.Combat.PressAttack();
            yield return WaitSeconds(0.2f);
            Assert.That(player.Combat.IsAttacking, Is.True);
            Assert.That(Mathf.Abs(player.Controller.Velocity.x), Is.LessThan(0.1f), "rooted while the swing is out (since 2026-11-29)");

            yield return WaitUntil(() => !player.Combat.IsAttacking, 0.5f, "the swing never ended");
            yield return WaitSeconds(0.3f);
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(runSpeed).Within(0.3f), "full speed again afterwards");
        }

        // ---------- Twin daggers ----------

        [UnityTest]
        public IEnumerator TwinDaggers_SwingFast_AndTheirHitsFillTheMeterTwiceAsFast()
        {
            yield return PlayerWith(WeaponId.TwinDaggers);
            Assert.That(player.Combat.Weapon.TotalDuration, Is.EqualTo(0.18f).Within(0.01f), "quick cuts");
            world.CreateTarget(new Vector2(1f, 1f));

            player.Combat.PressAttack();
            yield return WaitSeconds(player.Combat.Weapon.TotalDuration + 0.05f);

            Assert.That(player.Ranged.Meter, Is.EqualTo(2f * world.Ranged.meterPerHit).Within(0.001f), "one dagger hit fills twice the usual part");
        }

        [UnityTest]
        public IEnumerator TwinDaggers_DashStrike_CarriesThePlayer_AndHitsEverythingOnTheWay()
        {
            yield return PlayerWith(WeaponId.TwinDaggers);
            Health first = world.CreateTarget(new Vector2(2.5f, 1f)); // out of reach of a normal cut
            Health second = world.CreateTarget(new Vector2(4f, 1f));
            float startX = player.Feet.x;

            yield return ChargeAndRelease();

            WeaponDefinition daggers = player.Combat.Weapon;
            Assert.That(player.Feet.x - startX, Is.EqualTo(daggers.chargedTravel).Within(0.6f), "the dash-strike carries the player about 4 units");
            Assert.That(first.Current, Is.EqualTo(first.Max - daggers.heavyDamage), "hits the first target on the way");
            Assert.That(second.Current, Is.EqualTo(second.Max - daggers.heavyDamage), "and the second");
        }

        // ---------- Spear ----------

        [UnityTest]
        public IEnumerator Spear_ReachesFurtherThanTheSword()
        {
            world.CreateGround(-20f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            Health far = world.CreateTarget(new Vector2(2.6f, 1.1f));

            player.Combat.PressAttack();
            yield return WaitSeconds(world.Attack.TotalDuration + 0.1f);
            Assert.That(far.Current, Is.EqualTo(far.Max), "setup: the sword can't reach it");

            player.Weapons.Equip(WeaponId.Spear);
            player.Combat.PressAttack();
            yield return WaitSeconds(player.Combat.Weapon.TotalDuration + 0.1f);
            Assert.That(far.Current, Is.EqualTo(far.Max - 1), "the spear can");
        }

        /// <summary>A bounce counts as a fresh jump from the ground (the user, 2026-12-02).</summary>
        [UnityTest]
        public IEnumerator Sword_DownSlashBounce_GivesBackTheDoubleJump_TheAirDash_AndTheAirCombo()
        {
            world.PlayerAbilities.AddRange(new[] { AbilityId.DoubleJump, AbilityId.Dash });
            world.CreateGround(-20f, 30f);
            player = world.CreatePlayer(new Vector2(0f, 14f));
            WeaponDefinition sword = world.Weapons[WeaponId.Sword];
            player.Weapons.Configure(new[] { sword });
            yield return new WaitForFixedUpdate();

            // Use up every air move: the dash, the double jump and the air combo.
            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.AirDashesLeft == 0 && !player.Dash.IsDashing, 0.5f, "setup: the air dash");
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => player.Controller.AirJumpsLeft == 0, 0.2f, "setup: the double jump");
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.AirComboUsed, 0.2f, "setup: the air combo");
            yield return WaitUntil(() => !player.Combat.IsAttacking, sword.airCombo[0].Duration + 0.3f, "setup: its hit ends");
            yield return WaitSeconds(sword.comboGraceSeconds + 0.05f);

            // Then a timed down slash onto a target under her bounces her.
            world.CreateTarget(new Vector2(player.Feet.x, 1.5f)); // its top is at 2
            player.Controller.MoveInput = Vector2.down;
            float startup = sword.airDown.startup;
            yield return WaitUntil(() => player.Feet.y + player.Controller.Velocity.y * startup < 2.6f, 4f, "never fell close to the target");
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Controller.Velocity.y > 0f, 0.4f, "the slash should bounce her off the target");

            Assert.That(player.Controller.AirJumpsLeft, Is.EqualTo(world.Movement.airJumps), "the double jump is back");
            Assert.That(player.Dash.AirDashesLeft, Is.EqualTo(world.Dash.airDashes), "the air dash is back");
            Assert.That(player.Combat.AirComboUsed, Is.False, "the air combo is back");
        }

        [UnityTest]
        public IEnumerator Spear_DownThrustOnSpikes_BouncesThePlayerUp_Unhurt()
        {
            world.CreateGround(-20f, 30f);
            world.CreateHazard(-3f, 3f, 0f, 0.5f);
            player = world.CreatePlayer(new Vector2(0f, 4f)); // falling toward the spikes
            player.Weapons.Equip(WeaponId.Spear);
            int bounces = 0;
            player.Combat.Bounced += () => bounces++;

            yield return WaitUntil(() => player.Feet.y < 3f, 1f, "never fell toward the spikes"); // the thrust has a 0.07 s startup
            player.Controller.MoveInput = Vector2.down;
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Controller.Velocity.y > 0f, 0.3f, "the down thrust should bounce off the spikes");

            Assert.That(bounces, Is.EqualTo(1));
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "bouncing off spikes doesn't hurt");
            yield return WaitUntil(() => player.Controller.Velocity.y <= 0f, 1f, "never reached the top of the bounce");
            Assert.That(player.Feet.y, Is.GreaterThan(3f), "a bounce of about 2.5 units");
        }

        [UnityTest]
        public IEnumerator Sword_DownSlash_BouncesOffAnEnemyBelow_OnlyWhenItLands()
        {
            world.CreateGround(-20f, 30f);
            Health below = world.CreateTarget(new Vector2(0f, 1.5f)); // its top is at 2
            player = world.CreatePlayer(new Vector2(0f, 9f)); // falling toward the target
            player.Weapons.Configure(new[] { world.Weapons[WeaponId.Sword] }); // the sword's preset, not the plain base sword
            int bounces = 0;
            player.Combat.Bounced += () => bounces++;

            // Too early: the slash is over before she reaches the target, so nothing to bounce off.
            player.Controller.MoveInput = Vector2.down;
            player.Combat.PressAttack();
            yield return WaitUntil(() => !player.Combat.IsAttacking, 1f, "the early slash should end");
            Assert.That(bounces, Is.EqualTo(0), "a slash that hits nothing doesn't bounce");

            // In time: pressed so the hit comes out just above it (she falls fast), it lands, and she bounces up.
            float startup = player.Combat.Weapon.airDown.startup;
            yield return WaitUntil(() => player.Feet.y + player.Controller.Velocity.y * startup < 2.6f, 2f, "never fell close to the target");
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Controller.Velocity.y > 0f, 0.4f, "the slash should bounce her off the target");
            Assert.That(bounces, Is.EqualTo(1));
            Assert.That(below.Current, Is.LessThan(below.Max), "and hurt it");
        }

        [UnityTest]
        public IEnumerator Spear_Lunge_CarriesThePlayerForward_ForThree()
        {
            yield return PlayerWith(WeaponId.Spear);
            Health target = world.CreateTarget(new Vector2(5f, 1.1f));
            float startX = player.Feet.x;

            yield return ChargeAndRelease();

            WeaponDefinition spear = player.Combat.Weapon;
            Assert.That(player.Feet.x - startX, Is.EqualTo(spear.chargedTravel).Within(0.6f), "the lunge carries the player about 3 units");
            Assert.That(target.Current, Is.EqualTo(target.Max - spear.heavyDamage), "and the thrust lands for 3");
        }

        // ---------- Sword ----------

        [UnityTest]
        public IEnumerator Sword_BlocksLikeAnyWeapon_AndPerfectBlocksInAWiderWindow()
        {
            world.CreateGround(-20f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            player.Weapons.Configure(new[] { world.Weapons[WeaponId.Sword] });
            Assert.That(player.Combat.Weapon.blockStopsAllDamage, Is.False, "setup: no shield since 2026-11-29");

            player.Guard.ParryHeld = true;
            yield return WaitSeconds(0.3f); // holding, not a fresh press
            HitOutcome blocked = player.Health.TakeHit(new DamageInfo(3, player.Feet + new Vector2(1f, 1f)));
            Assert.That(blocked, Is.EqualTo(HitOutcome.Chipped));
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max - (3 - world.Guard.blockDamageReduction)),
                "a block softens a 3-damage hit, as with any weapon");

            player.Guard.ParryHeld = false;
            // The chipped damage made her briefly invulnerable; a hit then would be ignored, not perfectly blocked.
            yield return WaitUntil(() => !player.Health.IsInvulnerable, 2f, "her invulnerability after the chip should pass");
            player.Guard.PressParry();
            // Halfway into the sword's bonus: too late without it, and a full step clear of either edge
            // (a fixed +0.03 rounded up to the window's very end, where float error decided the result).
            yield return WaitSeconds(world.Guard.parryWindow + player.Combat.Weapon.parryWindowBonus * 0.5f);
            HitOutcome parried = player.Health.TakeHit(new DamageInfo(1, player.Feet + new Vector2(1f, 1f)));
            Assert.That(parried, Is.EqualTo(HitOutcome.Parried), "the sword widens the perfect-block window");
        }

        // ---------- Owning and equipping ----------

        [UnityTest]
        public IEnumerator WithASession_OnlyOwnedWeaponsEquip_AndAPickupAddsOne()
        {
            var chosen = world.Track(ScriptableObject.CreateInstance<WeaponChannel>());
            GameSession session = world.CreateSession(new RoomTransitionRequest("Room", "start"), weaponChosen: chosen);
            world.CreateGround(-20f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            Assert.That(player.Combat.Weapon.id, Is.EqualTo(GameSession.StartingWeapon), "every game starts with the sword");

            Assert.That(player.Weapons.Equip(WeaponId.Spear), Is.False, "not owned yet");
            chosen.Raise(WeaponId.Spear);
            Assert.That(session.EquippedWeapon, Is.EqualTo(GameSession.StartingWeapon), "a choice of an unowned weapon is ignored");

            var pickup = world.Track(new GameObject("TestWeaponPickup")).AddComponent<WeaponPickup>();
            pickup.transform.position = new Vector2(3f, 0f);
            pickup.Configure(WeaponId.Spear, null, 1 << world.PlayerLayer);
            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => session.HasWeapon(WeaponId.Spear), 1f, "walking into the pickup should add the spear");
            player.Controller.MoveInput = Vector2.zero;
            Assert.That(player.Combat.Weapon.id, Is.EqualTo(GameSession.StartingWeapon), "picking a weapon up doesn't equip it");

            chosen.Raise(WeaponId.Spear);
            yield return new WaitForFixedUpdate();
            Assert.That(session.EquippedWeapon, Is.EqualTo(WeaponId.Spear), "the session equips an owned choice");
            Assert.That(player.Combat.Weapon.id, Is.EqualTo(WeaponId.Spear), "and the player's hands follow");
        }
    }
}
