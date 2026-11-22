---
name: playmode-test
description: Write reliable PlayMode tests for Shattered Age gameplay (movement, combat, enemies, abilities, any physics). Covers building the world in code, driving it through the intent API, waiting on physics steps, and asserting against settings with tolerances. Use when adding or changing gameplay code, writing or fixing a test, chasing a flaky or failing test, or when another skill (new-enemy, new-ability) says to add tests.
---

# PlayMode tests

Tests live in `Assets/_Project/Tests/PlayMode/` (assembly `ShatteredAge.Tests.PlayMode`, namespace `ShatteredAge.Tests`). The convention is decision D11. Copy the existing examples:
- `PlayerMovementTests.cs`: one controller, physics results.
- `CombatTests.cs`: health, attacks, enemies, respawn. It also holds the most complete helpers.

## What to test

- **Outcomes, one behaviour per test:** "a held jump reaches the configured height", "a swing hits each target once", "the walker turns at ledges".
- **Negative and edge cases:** a target behind the player is untouched; dead things take no damage; a jump after the coyote window does nothing.
- **Events:** count them through subscribed lambdas (`player.Jumped += () => jumped = true`).
- **Not** feel, looks or the tuned assets' values. The live check in the `verify` skill covers those.

## Rules

1. **Build the world in code.** Never load scenes, prefabs or settings assets. Settings come from `ScriptableObject.CreateInstance` with their default values, so tuning the game never breaks tests.
2. **Configure before `Awake`:** create the GameObject inactive, add components, assign settings and masks, then `SetActive(true)`. See `CreatePlayer` in `CombatTests`.
3. **Use the real shapes.**
   - Player: `CapsuleCollider2D` 0.8 × 1.9, offset (0, 0.95), feet at the pivot.
   - Ground: top at y = 0.
   - Spawn the player with feet at y = 0.02, then wait until grounded before acting.
4. **Layers:** look them up by name (`LayerMask.NameToLayer`) and assert in `SetUp` that they exist. Build masks from them (`1 << groundLayer`). The project's collision matrix applies here too: the player and enemies pass through each other.
5. **Track and clean up:** add every GameObject and every created ScriptableObject to a `spawned` list, and destroy them all in `TearDown`.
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
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShatteredAge.Tests
{
    /// <summary>What this covers. Built in code with default settings, so tuning the game never breaks these.</summary>
    public class SomethingTests
    {
        readonly List<Object> spawned = new List<Object>();
        int groundLayer, playerLayer, enemyLayer;

        [SetUp]
        public void SetUp()
        {
            groundLayer = LayerMask.NameToLayer("Ground");
            playerLayer = LayerMask.NameToLayer("Player");
            enemyLayer = LayerMask.NameToLayer("Enemy");
            Assert.That(groundLayer >= 0 && playerLayer >= 0 && enemyLayer >= 0, "Ground/Player/Enemy layers missing.");
            // settings = Track(ScriptableObject.CreateInstance<...Settings>()); set its masks here
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

        [UnityTest]
        public IEnumerator Situation_ExpectedResult()
        {
            // Arrange: ground, actors (inactive -> configure -> active), wait until grounded.
            // Act: set intent, then wait N physics steps or until a condition (guarded).
            // Assert: against settings, with tolerance and a message.
            yield return null;
        }

        T Track<T>(T obj) where T : Object { spawned.Add(obj); return obj; }
        static int Steps(float seconds) => Mathf.CeilToInt(seconds / Time.fixedDeltaTime);
    }
}
```

## Shared helpers: extract before the third copy

`PlayerMovementTests` and `CombatTests` each carry their own copies of `CreateGround`, the player spawner, `WaitSeconds`, `Steps` and `Track`. Before writing the next test class that needs them:
1. Move them into `Tests/PlayMode/TestWorld.cs`. It should be a small class that owns the `spawned` list and offers `CreateGround`, `CreateBlock`, `CreatePlayer`, `CreateTarget` and `CreateWalker`, plus static `Steps`, `WaitSeconds` and `WaitUntilGrounded`.
2. Switch both existing classes to it and run the full suite.
3. Then write the new tests on top of it.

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
