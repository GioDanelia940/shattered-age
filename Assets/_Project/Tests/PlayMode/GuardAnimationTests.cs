using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// Her guard's animation states (PlayerAnimator over PlayerGuard): the raise into the held guard, the block, the
    /// perfect block and the guard break. Built in code without an Animator (D11): the choice of state is what's tested.
    /// </summary>
    public class GuardAnimationTests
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

        /// <summary>A player facing right (+x) on flat ground, with the animation view.</summary>
        IEnumerator PlayerWithView()
        {
            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            view = player.GameObject.AddComponent<PlayerAnimator>();
            yield return null;
            Assert.That(player.Controller.FacingDirection, Is.EqualTo(1), "setup: facing right");
        }

        DamageInfo HitFromTheFront(int amount = 1) => new DamageInfo(amount, player.Feet + new Vector2(1f, 1f), null);

        /// <summary>Holds Parry past the perfect-block window, so the next front hit is a plain block.</summary>
        IEnumerator HoldGuard()
        {
            player.Guard.ParryHeld = true;
            yield return WaitSeconds(world.Guard.parryWindow + 0.1f);
            Assert.That(player.Guard.IsBlocking, Is.True, "setup: blocking");
        }

        [UnityTest]
        public IEnumerator HoldingParry_RaisesTheGuard_ThenHoldsIt_AndLettingGoLowersIt()
        {
            yield return PlayerWithView();

            player.Guard.ParryHeld = true;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.GuardRaise, 0.2f, "holding Parry should raise the guard");
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Guard, 0.6f, "the raise should lead into the held guard");

            player.Guard.ParryHeld = false;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Idle, 0.3f, "letting go should lower the guard");
        }

        [UnityTest]
        public IEnumerator AHitOnHerGuard_ShowsTheBlock_NotTheHurtPose_ThenTheGuardAgain()
        {
            yield return PlayerWithView();
            yield return HoldGuard();

            HitOutcome outcome = player.Health.TakeHit(HitFromTheFront(amount: 3)); // chips through the block
            yield return null;

            Assert.That(outcome, Is.EqualTo(HitOutcome.Chipped), "setup: a blocked hit that chips through");
            Assert.That(view.Current, Is.EqualTo(PlayerAnimator.State.Block), "a hit on her guard shows the block");
            float until = Time.time + 0.25f;
            while (Time.time < until)
            {
                Assert.That(view.Current, Is.Not.EqualTo(PlayerAnimator.State.Hurt), "chip damage through a block isn't a hurt");
                yield return null;
            }
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Guard, 0.5f, "after the block she's back in guard, not raising it again");
        }

        [UnityTest]
        public IEnumerator APerfectBlock_ShowsTheParry()
        {
            yield return PlayerWithView();

            player.Guard.PressParry();
            HitOutcome outcome = player.Health.TakeHit(HitFromTheFront());
            yield return null;

            Assert.That(outcome, Is.EqualTo(HitOutcome.Parried), "setup: a perfect block");
            Assert.That(view.Current, Is.EqualTo(PlayerAnimator.State.Parry));
        }

        [UnityTest]
        public IEnumerator MovingInGuard_WalksForward_AndBackingAway_StepsBackStillFacingTheFront()
        {
            yield return PlayerWithView();
            yield return HoldGuard();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Guard, 0.6f, "setup: the guard is up");

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.GuardWalk, 0.5f, "moving toward where she faces walks forward in guard");

            float x = player.Feet.x;
            player.Controller.MoveInput = Vector2.left;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.GuardWalkBack, 0.5f, "moving away steps back in guard");
            yield return WaitSeconds(0.3f);
            Assert.That(player.Controller.FacingDirection, Is.EqualTo(1), "blocking keeps her facing the front");
            Assert.That(player.Feet.x, Is.LessThan(x), "she moves back");

            player.Controller.MoveInput = Vector2.zero;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Guard, 0.5f, "stopping holds the guard");
            player.Guard.ParryHeld = false;
            player.Controller.MoveInput = Vector2.left;
            yield return WaitUntil(() => player.Controller.FacingDirection == -1, 0.3f, "without the guard, moving away turns her again");
        }

        [UnityTest]
        public IEnumerator ABrokenGuard_ShowsTheGuardBreak_UntilItRecovers()
        {
            yield return PlayerWithView();
            yield return HoldGuard();

            // Each blocked hit fills her guard meter by its damage; full, it breaks.
            for (int i = 0; i < Mathf.CeilToInt(world.Guard.guardMax) && !player.Guard.IsGuardBroken; i++)
            {
                player.Health.TakeHit(HitFromTheFront());
                yield return WaitSeconds(world.Guard.guardInvulnerableSeconds + 0.05f);
            }

            Assert.That(player.Guard.IsGuardBroken, Is.True, "setup: her guard should break");
            Assert.That(view.Current, Is.EqualTo(PlayerAnimator.State.GuardBreak));
            yield return WaitUntil(() => !player.Guard.IsGuardBroken, world.Guard.guardBreakSeconds + 0.5f, "her guard should recover");
            yield return null;
            Assert.That(view.Current, Is.Not.EqualTo(PlayerAnimator.State.GuardBreak), "the stagger ends with the break");
        }
    }
}
