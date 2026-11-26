---
name: playmode-test
description: Write reliable PlayMode tests for Shattered Age gameplay (movement, combat, enemies, abilities, any physics). Covers building the world in code, driving it through the intent API, waiting on physics steps, and asserting against settings with tolerances. Use when adding or changing gameplay code, writing or fixing a test, chasing a flaky or failing test, or when another skill (new-enemy, new-ability) says to add tests.
---

# PlayMode tests

Tests live in `Assets/_Project/Tests/PlayMode/` (assembly `ShatteredAge.Tests.PlayMode`, namespace `ShatteredAge.Tests`). The convention is decision D11. Build on `TestWorld.cs` and copy the existing examples:
- `TestWorld.cs`: the shared builders (`CreateGround`, `CreateBlock`, `CreatePlayer`, `CreatePlayerOnGround`, `CreateTarget`, `CreateWalker`), cleanup (`Track`, `Cleanup`) and physics-step waits (`Steps`, `WaitSeconds`, `WaitUntil`, `WaitUntilGrounded`). Add a builder here when a second test class needs it.
- `PlayerMovementTests.cs`: one controller, physics results.
- `CombatTests.cs`: health, attacks, enemies, respawn.
- `RoomTransitionTests.cs`: systems that load scenes. Rooms are built as runtime scenes (`SceneManager.CreateScene`) behind a fake `IRoomSceneSource`, and unloaded in `[UnityTearDown]`.

## What to test

- **Outcomes, one behaviour per test:** "a held jump reaches the configured height", "a swing hits each target once", "the walker turns at ledges".
- **Negative and edge cases:** a target behind the player is untouched; dead things take no damage; a jump after the coyote window does nothing.
- **Events:** count them through subscribed lambdas (`player.Jumped += () => jumped = true`).
- **Not** feel, looks or the tuned assets' values. The live check in the `verify` skill covers those.

## Rules

1. **Build the world in code.** Never load scenes, prefabs or settings assets. Settings come from `ScriptableObject.CreateInstance` with their default values, so tuning the game never breaks tests.
2. **Configure before `Awake` and `OnEnable`:** create the GameObject inactive, add components, assign settings and masks, then `SetActive(true)`. See `TestWorld.CreatePlayer`.
3. **Use the real shapes.**
   - Player: `CapsuleCollider2D` 0.8 × 1.9, offset (0, 0.95), feet at the pivot.
   - Ground: top at y = 0.
   - Spawn the player with feet at y = 0.02, then wait until grounded before acting.
4. **Layers:** look them up by name (`LayerMask.NameToLayer`) and assert in `SetUp` that they exist. Build masks from them (`1 << groundLayer`). The project's collision matrix applies here too: the player and enemies pass through each other.
5. **Track and clean up:** pass every GameObject and created ScriptableObject through `world.Track(...)`, and call `world.Cleanup()` in `TearDown`. Unload any scenes you created in `[UnityTearDown]`.
6. **Count time in physics steps.**
   - Physics advances in `FixedUpdate` steps of `Time.fixedDeltaTime` (0.02 s). Wait with `yield return new WaitForFixedUpdate()` loops: `WaitSeconds(s)` runs `Steps(s)` fixed updates.
   - Use `WaitForSeconds` only for timers that are themselves coroutines, such as the respawn delay.
7. **Bound every wait-until loop** with a maximum step count, and follow it with an `Assert` that has a message. No unbounded loops.
8. **Sample every step** when looking for an extreme (apex height, furthest x, number of turns), instead of checking at one instant.
9. **Assert against the settings** (`settings.jumpHeight`, `attack.TotalDuration`, `health.Max - attack.damage`) with tolerances (`Is.EqualTo(x).Within(0.05f)`). Literal numbers are fine only for geometry the test built itself.
10. **Drive through the intent API** (`MoveInput`, `JumpHeld`, `PressJump()`, `PressAttack()`) or public methods (`TryTakeDamage`). Never simulate devices.
11. **Every assert gets a message** that says what should have happened.
12. **Names describe the situation and the expected result in plain words,** e.g. `JumpLongAfterLeavingLedge_DoesNothing`, `Walker_TurnsAroundAtWalls`.
13. **No statics in tests** (domain reload is off, D5), and no dependence on test order.

## Skeleton

```csharp
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>What this covers. Built in code with default settings, so tuning the game never breaks these.</summary>
    public class SomethingTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld(); // asserts the layers exist; world.Movement / world.Attack are default settings

        [TearDown]
        public void TearDown() => world.Cleanup();

        [UnityTest]
        public IEnumerator Situation_ExpectedResult()
        {
            // Arrange: ground, actors (inactive -> configure -> active), wait until grounded.
            world.CreateGround(-10f, 10f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, created => player = created);

            // Act: set intent, then wait N physics steps or until a condition (guarded).
            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Feet.x > 3f, 1f, "player never ran 3 units");

            // Assert: against settings, with tolerance and a message.
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(world.Movement.maxRunSpeed).Within(0.05f), "should run at max speed");
        }
    }
}
```

## Running

Use the `verify` skill.
- **While iterating:** run only your class, with `--filter <ClassName>` (live) or `tools/unity.sh test` (headless runs everything).
- **Before finishing:** run the full suite.

## A failing or flaky test

- **Read the failure first:** the assert message, and in live mode `unity command test status $C -- --detail failures`.
- **Flaky usually means timing.** Typical causes and fixes:
  - an instant check where you should sample every step;
  - acting before the player is grounded;
  - wall-clock waits (`WaitForSeconds`) around physics;
  - the wrong layer or mask.
- **To see it:** rebuild the same setup in the sandbox and use the play-mode loop in `verify` with screenshots.
- **Don't loosen tolerances or change expectations** until you understand the failure. A failing test may be the code's fault, so don't make the test match a bug.
