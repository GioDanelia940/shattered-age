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
