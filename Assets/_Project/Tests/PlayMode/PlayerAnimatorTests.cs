using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The hero's animation view picks the right state from gameplay (D16). Built in code (D11), without an Animator:
    /// the choice of state is what's tested; the clips are checked live.
    /// </summary>
    public class PlayerAnimatorTests
    {
        TestWorld world;
        TestPlayer player;
        PlayerAnimator view;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null;
        }

        IEnumerator PlayerWithView()
        {
            world.CreateGround(-30f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            view = player.GameObject.AddComponent<PlayerAnimator>();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Sprinting_ShowsTheSprint_AndStoppingItShowsTheRunAgain()
        {
            world.PlayerAbilities.Add(ShatteredAge.Core.AbilityId.Sprint);
            world.CreateGround(30f, 120f);
            yield return PlayerWithView();
            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Sprint.IsSprinting, world.Sprint.secondsToSprint + 0.5f, "she should sprint");
            yield return null;
            Assert.That(view.Current, Is.EqualTo(PlayerAnimator.State.Sprint));

            player.Combat.PressAttack(); // ends the sprint
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "the swing should start");
            yield return WaitUntil(() => !player.Combat.IsAttacking, 2f, "the swing should end");
            // A rooted swing leaves her standing for a moment, so she eases back into the run (run start, then run).
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Run, 1f, "back to the run");
            Assert.That(player.Sprint.IsSprinting, Is.False, "the attack ended the sprint");
        }

        [UnityTest]
        public IEnumerator StandingStill_IsIdle_StartingToRun_EasesIntoTheRunLoop()
        {
            yield return PlayerWithView();
            Assert.That(view.Current, Is.EqualTo(PlayerAnimator.State.Idle));

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.RunStart, 0.3f, "starting to run should play the run start");
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Run, 1f, "the run start should lead into the run loop");

            player.Controller.MoveInput = Vector2.zero;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Idle, 1f, "stopping should go back to idle");
        }

        [UnityTest]
        public IEnumerator Jumping_Rises_ThenFalls_ThenLands()
        {
            yield return PlayerWithView();
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();

            yield return WaitUntil(() => view.Current == PlayerAnimator.State.JumpRise, 0.3f, "going up should show the rise");
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Fall, 1f, "coming down should show the fall");
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Land, 1f, "touching down should show the landing");
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Idle, 1f, "then idle");
        }

        [UnityTest]
        public IEnumerator TakingDamage_ShowsHurt_AndDying_ShowsDeath()
        {
            yield return PlayerWithView();
            player.Health.TakeHit(new DamageInfo(1, player.Feet + Vector2.right));
            yield return null;
            Assert.That(view.Current, Is.EqualTo(PlayerAnimator.State.Hurt), "a hit shows the hurt pose");
            yield return WaitUntil(() => view.Current != PlayerAnimator.State.Hurt, 1f, "the hurt pose is brief");

            yield return WaitUntil(() => player.Health.IsInvulnerable == false, 2f, "setup: invulnerability should run out");
            player.Health.TakeHit(new DamageInfo(99, player.Feet + Vector2.right));
            yield return null;
            Assert.That(view.Current, Is.EqualTo(PlayerAnimator.State.Death), "dead shows the death clip");
        }

        [UnityTest]
        public IEnumerator Attacking_ShowsTheSwingForItsDirection_ThenIdleAgain()
        {
            yield return PlayerWithView();
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.AttackForward, 0.2f, "a swing should show the forward attack");
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Idle, 1f, "after the swing, idle again");

            player.Controller.MoveInput = Vector2.up;
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.AttackUp, 0.2f, "aiming up should show the up attack");
            yield return WaitUntil(() => !player.Combat.IsAttacking, 1f, "the up attack should end");

            player.Controller.MoveInput = Vector2.down;
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitSeconds(0.1f);
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.AttackDown, 0.2f, "aiming down in the air should show the down attack");
        }

        [UnityTest]
        public IEnumerator TheSwordsComboHits_EachShowTheirOwnState()
        {
            yield return PlayerWithView();
            player.Weapons.Configure(new[] { world.Weapons[WeaponId.Sword] });
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Combo1, 0.3f, "hit 1 should show combo1");
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Combo2, 1.5f, "hit 2 should show combo2");
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Combo3, 1.5f, "hit 3 should show combo3");
        }

        [UnityTest]
        public IEnumerator ASwingRightAfterASwing_RestartsTheSwingClip()
        {
            yield return PlayerWithView();
            int swings = 0;
            player.Combat.AttackStarted += _ => swings++;
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.AttackForward, 0.2f, "the first swing should show");
            int plays = view.PlayCount;

            // Pressed near the swing's end, inside the attack buffer: the next swing starts as this one ends, so the
            // state never leaves AttackForward.
            yield return WaitSeconds(world.Attack.TotalDuration - world.Attack.attackBufferTime * 0.5f);
            player.Combat.PressAttack();
            yield return WaitUntil(() => swings == 2, 1f, "the second swing should start");
            yield return null; // the view updates
            Assert.That(view.Current, Is.EqualTo(PlayerAnimator.State.AttackForward));
            Assert.That(view.PlayCount, Is.GreaterThan(plays), "the clip starts again for the new swing");
        }

        [UnityTest]
        public IEnumerator HoldingAttack_ShowsTheCharge_AndReleasing_ShowsTheHeavySwing()
        {
            yield return PlayerWithView();
            player.Combat.AttackHeld = true;
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.ChargeRaise, world.Attack.TotalDuration + 0.3f,
                "holding after the swing should lift the sword");
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Charge, 0.6f, "then hold it while the charge builds");
            yield return WaitUntil(() => player.Combat.IsCharged, world.Attack.chargeSeconds + 0.2f, "it should charge fully");

            player.Combat.AttackHeld = false;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.AttackHeavy, 0.2f, "releasing should show the heavy swing");
        }

        [UnityTest]
        public IEnumerator Dashing_ShowsTheDash()
        {
            world.PlayerAbilities.Add(AbilityId.Dash);
            yield return PlayerWithView();
            player.Dash.PressDash();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Dash, 0.3f, "a dash should show the dash clip");
        }

        [UnityTest]
        public IEnumerator StandingOnAMovingPlatform_IsIdle_NotRunning()
        {
            world.CreateMovingPlatform(new Vector2(0f, 2f), new Vector2(4f, 0.5f), new Vector2(10f, 0f), pause: 0f);
            player = world.CreatePlayer(new Vector2(0f, 2.27f));
            yield return WaitUntilGrounded(player.Controller);
            view = player.GameObject.AddComponent<PlayerAnimator>();

            for (int i = 0; i < Steps(0.6f); i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(view.Current, Is.EqualTo(PlayerAnimator.State.Idle), "riding isn't running: only her own speed counts");
            }
        }
    }
}
