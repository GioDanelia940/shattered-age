using System.Collections;
using NUnit.Framework;
using ShatteredAge.Core;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The jump-family abilities in PlayerController2D (docs/design/abilities.md): double jump, wall slide and
    /// wall jump with the two-walls rule. Built in code with default settings (D11).
    /// </summary>
    public class JumpAbilityTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null;
        }

        // ---------- Double jump ----------

        [UnityTest]
        public IEnumerator DoubleJump_AtTheApex_RisesAboutAsHighAgain()
        {
            world.PlayerAbilities.Add(AbilityId.DoubleJump);
            world.CreateGround(-10f, 10f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitForApex(player);
            float firstApex = player.Feet.y;

            player.Controller.PressJump();
            yield return new WaitForFixedUpdate();
            yield return WaitForApex(player);
            float secondRise = player.Feet.y - firstApex;

            Assert.That(secondRise, Is.EqualTo(firstApex).Within(0.35f), "a full-height double jump rises about as much as a jump");
            Assert.That(player.Controller.AirJumpsLeft, Is.EqualTo(0), "the air jump should be spent");
        }

        [UnityTest]
        public IEnumerator DoubleJump_OnlyOncePerAirTime_AndRefillsOnLanding()
        {
            world.PlayerAbilities.Add(AbilityId.DoubleJump);
            world.CreateGround(-10f, 10f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitForApex(player);
            player.Controller.PressJump();
            yield return new WaitForFixedUpdate();
            yield return WaitForApex(player);

            player.Controller.PressJump(); // a third jump
            yield return WaitSeconds(0.1f);
            Assert.That(player.Controller.Velocity.y, Is.LessThan(0f), "no third jump before landing");

            player.Controller.JumpHeld = false;
            yield return WaitUntilGrounded(player.Controller);
            Assert.That(player.Controller.AirJumpsLeft, Is.EqualTo(world.Movement.airJumps), "landing refills the air jump");
        }

        [UnityTest]
        public IEnumerator DoubleJump_NeedsTheAbility()
        {
            world.CreateGround(-10f, 10f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitForApex(player);
            player.Controller.PressJump();
            yield return WaitSeconds(0.1f);

            Assert.That(player.Controller.Velocity.y, Is.LessThan(0f), "without the ability a press in the air does nothing");
        }

        // ---------- Wall stick, slide and wall jump ----------

        [UnityTest]
        public IEnumerator JumpingOntoAWall_Sticks_HangsBriefly_ThenSlidesWithoutHoldingTowardIt()
        {
            world.PlayerAbilities.Add(AbilityId.WallJump);
            BuildWall(2f, 20f); // a wall whose left face is at x = 2
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Controller.MoveInput = Vector2.right;
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => player.Controller.IsOnWall, 2f, "never stuck to the wall");
            player.Controller.MoveInput = Vector2.zero; // let go of the stick: the player should stay on the wall
            float stuckAt = player.Feet.y;

            yield return WaitSeconds(world.Movement.wallStickTime * 0.5f);
            Assert.That(player.Feet.y, Is.EqualTo(stuckAt).Within(0.1f), "sticking stops the player (even mid-rise)");

            float fastestFall = 0f;
            for (int i = 0; i < Steps(0.5f); i++)
            {
                yield return new WaitForFixedUpdate();
                fastestFall = Mathf.Min(fastestFall, player.Controller.Velocity.y);
            }
            Assert.That(player.Controller.IsOnWall || player.Controller.IsGrounded, Is.True, "should stay on the wall without holding toward it");
            Assert.That(player.Feet.y, Is.LessThan(stuckAt - 0.2f), "after the hang it slides down");
            Assert.That(fastestFall, Is.GreaterThan(-(world.Movement.wallSlideMaxSpeed + 2f)), "sliding caps the fall speed");
            Assert.That(player.Controller.FacingDirection, Is.EqualTo(-1), "faces away from the wall");
        }

        [UnityTest]
        public IEnumerator PressingAwayFromAWall_LetsGoOfIt()
        {
            world.PlayerAbilities.Add(AbilityId.WallJump);
            BuildWall(2f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            player.Controller.MoveInput = Vector2.right;
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => player.Controller.IsOnWall, 2f, "never stuck to the wall");

            player.Controller.MoveInput = Vector2.left;
            yield return WaitSeconds(world.Movement.wallDetachTime + 0.15f);

            Assert.That(player.Controller.IsOnWall, Is.False, "pressing away should let go");
            Assert.That(player.Feet.x, Is.LessThan(1.4f), "and move away from the wall");
        }

        [UnityTest]
        public IEnumerator WallJump_KicksAwayFromTheWall_AndUp()
        {
            world.PlayerAbilities.Add(AbilityId.WallJump);
            BuildWall(2f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            int wallJumps = 0;
            player.Controller.WallJumped += () => wallJumps++;

            player.Controller.MoveInput = Vector2.right;
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => player.Controller.IsOnWall, 2f, "never stuck to the wall");
            float wallX = player.Feet.x;

            player.Controller.PressJump();
            yield return WaitSeconds(0.1f);

            Assert.That(wallJumps, Is.EqualTo(1), "should wall jump");
            Assert.That(player.Controller.Velocity.x, Is.LessThan(-1f), "kicks away from the wall during the steering lock");
            Assert.That(player.Controller.Velocity.y, Is.GreaterThan(0f), "and up");
            Assert.That(player.Controller.FacingDirection, Is.EqualTo(-1), "faces away from the wall");
            Assert.That(player.Feet.x, Is.LessThan(wallX - 0.5f), "should have left the wall");
        }

        [UnityTest]
        public IEnumerator ASingleWallCanBeClimbed_ButZigzaggingBetweenTwoIsFaster()
        {
            world.PlayerAbilities.Add(AbilityId.WallJump);
            // One wall at x = 2..3. Far away, a shaft with faces at x = 98.5 and 101.5 (3 units apart).
            BuildWall(2f, 40f);
            world.CreateGround(90f, 110f);
            world.CreateBlock(new Vector2(98f, 20f), new Vector2(1f, 40f));
            world.CreateBlock(new Vector2(102f, 20f), new Vector2(1f, 40f));
            TestPlayer single = null, zigzag = null;
            yield return world.CreatePlayerOnGround(0f, p => single = p);
            yield return world.CreatePlayerOnGround(100f, p => zigzag = p);

            // Single wall: always steer toward it and kick whenever stuck. Zigzag: steer to the other wall after each kick.
            single.Controller.MoveInput = Vector2.right;
            zigzag.Controller.MoveInput = Vector2.right;
            foreach (TestPlayer p in new[] { single, zigzag })
            {
                p.Controller.JumpHeld = true;
                p.Controller.PressJump();
            }
            float singleHighest = 0f, zigzagHighest = 0f;
            for (int i = 0; i < Steps(4f); i++)
            {
                yield return new WaitForFixedUpdate();
                if (single.Controller.IsOnWall) single.Controller.PressJump();
                if (zigzag.Controller.IsOnWall)
                {
                    zigzag.Controller.MoveInput = new Vector2(-zigzag.Controller.WallSide, 0f);
                    zigzag.Controller.PressJump();
                }
                singleHighest = Mathf.Max(singleHighest, single.Feet.y);
                zigzagHighest = Mathf.Max(zigzagHighest, zigzag.Feet.y);
            }

            Assert.That(singleHighest, Is.GreaterThan(7f), $"a single wall should be climbable by steering back (reached {singleHighest:0.0})");
            Assert.That(zigzagHighest, Is.GreaterThan(singleHighest * 1.5f),
                $"zigzagging should climb clearly faster (two walls {zigzagHighest:0.0} vs one wall {singleHighest:0.0} in 4 s)");
        }

        [UnityTest]
        public IEnumerator WallJump_NeedsTheAbility()
        {
            BuildWall(2f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            int wallJumps = 0;
            player.Controller.WallJumped += () => wallJumps++;

            player.Controller.MoveInput = Vector2.right;
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            for (int i = 0; i < Steps(1f); i++)
            {
                yield return new WaitForFixedUpdate();
                if (!player.Controller.IsGrounded) player.Controller.PressJump();
            }

            Assert.That(wallJumps, Is.EqualTo(0), "no wall jump without the ability");
            Assert.That(player.Controller.WallSide, Is.EqualTo(0), "walls aren't 'usable' without the ability");
        }

        [UnityTest]
        public IEnumerator TouchingAUsableWall_RefillsTheAirDashAndTheAirJump()
        {
            world.PlayerAbilities.AddRange(new[] { AbilityId.WallJump, AbilityId.DoubleJump, AbilityId.Dash });
            BuildWall(4f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitSeconds(0.15f);
            player.Controller.PressJump(); // spend the air jump
            player.Controller.MoveInput = Vector2.right;
            player.Dash.PressDash();       // and the air dash, toward the wall
            yield return WaitUntil(() => player.Dash.IsDashing, 0.3f, "the air dash never started");
            yield return WaitUntil(() => player.Controller.WallSide != 0, 1f, "never reached the wall");
            yield return new WaitForFixedUpdate();

            Assert.That(player.Dash.AirDashesLeft, Is.EqualTo(world.Dash.airDashes), "a usable wall refills the air dash");
            Assert.That(player.Controller.AirJumpsLeft, Is.EqualTo(world.Movement.airJumps), "and the air jump");
        }

        // ---------- Helpers ----------

        /// <summary>Ground from -10 to the wall, and a wall from x = <paramref name="face"/> to face + 1, this tall.</summary>
        void BuildWall(float face, float height)
        {
            world.CreateGround(-10f, face + 6f);
            world.CreateBlock(new Vector2(face + 0.5f, height * 0.5f), new Vector2(1f, height));
        }

        /// <summary>One step for a fresh jump to take off, then until the rise ends.</summary>
        static IEnumerator WaitForApex(TestPlayer player)
        {
            yield return new WaitForFixedUpdate();
            yield return WaitUntil(() => player.Controller.Velocity.y <= 0f, 2f, "never reached the top of the jump");
        }
    }
}
