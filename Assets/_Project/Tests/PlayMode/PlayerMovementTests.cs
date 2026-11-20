using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// Drives PlayerController2D directly (no devices) and checks the physics results.
    /// Uses default PlayerMovementSettings values, not the tuned asset, so tuning the game never breaks these.
    /// </summary>
    public class PlayerMovementTests
    {
        readonly List<Object> spawned = new List<Object>();
        PlayerMovementSettings settings;
        PlayerController2D player;
        Rigidbody2D playerBody;

        Vector2 Feet => playerBody.position;

        [SetUp]
        public void SetUp()
        {
            int groundLayer = LayerMask.NameToLayer("Ground");
            Assert.That(groundLayer, Is.GreaterThanOrEqualTo(0), "'Ground' layer is missing from Tags and Layers.");

            settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
            settings.groundLayers = 1 << groundLayer;
            spawned.Add(settings);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

        [UnityTest]
        public IEnumerator HoldingRight_RunsAtMaxSpeed()
        {
            CreateGround(-20f, 40f);
            yield return SpawnPlayerOnGround(0f);

            float startX = Feet.x;
            player.MoveInput = Vector2.right;
            yield return WaitSeconds(0.5f);

            Assert.That(player.Velocity.x, Is.EqualTo(settings.maxRunSpeed).Within(0.05f));
            Assert.That(Feet.x - startX, Is.GreaterThan(3f));
            Assert.That(player.FacingDirection, Is.EqualTo(1));

            player.MoveInput = Vector2.left;
            yield return WaitSeconds(0.5f);
            Assert.That(player.Velocity.x, Is.EqualTo(-settings.maxRunSpeed).Within(0.05f));
            Assert.That(player.FacingDirection, Is.EqualTo(-1));
        }

        [UnityTest]
        public IEnumerator HeldJump_ReachesConfiguredHeight_AndLands()
        {
            CreateGround(-20f, 20f);
            yield return SpawnPlayerOnGround(0f);

            float startY = Feet.y;
            float apex = startY;
            bool jumpedEvent = false, landedEvent = false;
            player.Jumped += () => jumpedEvent = true;
            player.Landed += () => landedEvent = true;

            player.JumpHeld = true;
            player.PressJump();
            for (int i = 0; i < Steps(1.2f); i++)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, Feet.y);
            }

            Assert.That(apex - startY, Is.EqualTo(settings.jumpHeight).Within(0.3f), "full jump height");
            Assert.That(player.IsGrounded, Is.True, "should have landed");
            Assert.That(jumpedEvent && landedEvent, Is.True, "Jumped and Landed events should fire");
        }

        [UnityTest]
        public IEnumerator ReleasingJumpEarly_GivesShortHop()
        {
            CreateGround(-20f, 20f);
            yield return SpawnPlayerOnGround(0f);

            float startY = Feet.y;
            float apex = startY;
            player.JumpHeld = true;
            player.PressJump();
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            player.JumpHeld = false;

            for (int i = 0; i < Steps(1f); i++)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, Feet.y);
            }

            float height = apex - startY;
            Assert.That(height, Is.GreaterThan(0.3f));
            Assert.That(height, Is.LessThan(settings.jumpHeight * 0.6f));
        }

        [UnityTest]
        public IEnumerator JumpJustAfterLeavingLedge_StillWorks()
        {
            CreateGround(-20f, 0f); // ledge edge at x = 0
            yield return SpawnPlayerOnGround(-2f);
            yield return RunOffLedge();

            yield return new WaitForFixedUpdate(); // ~0.02 s, inside the 0.1 s coyote window
            player.JumpHeld = true;
            player.PressJump();
            yield return new WaitForFixedUpdate();

            Assert.That(player.Velocity.y, Is.GreaterThan(settings.JumpVelocity * 0.8f));
        }

        [UnityTest]
        public IEnumerator JumpLongAfterLeavingLedge_DoesNothing()
        {
            CreateGround(-20f, 0f);
            yield return SpawnPlayerOnGround(-2f);
            yield return RunOffLedge();

            yield return WaitSeconds(settings.coyoteTime + 0.1f);
            player.JumpHeld = true;
            player.PressJump();
            yield return new WaitForFixedUpdate();

            Assert.That(player.Velocity.y, Is.LessThan(0f));
        }

        [UnityTest]
        public IEnumerator JumpPressedJustBeforeLanding_IsBuffered()
        {
            CreateGround(-20f, 20f);
            SpawnPlayer(new Vector2(0f, 4f));

            // Fall until the ground is about 0.07 s away, then press jump.
            for (int guard = Steps(3f); guard > 0; guard--)
            {
                yield return new WaitForFixedUpdate();
                float fallSpeed = -player.Velocity.y;
                if (fallSpeed > 0.1f && Feet.y / fallSpeed < settings.jumpBufferTime * 0.6f) break;
            }
            Assert.That(player.IsGrounded, Is.False, "landed before the jump could be pressed");

            player.JumpHeld = true;
            player.PressJump();
            float maxRise = float.MinValue;
            for (int i = 0; i < Steps(0.3f); i++)
            {
                yield return new WaitForFixedUpdate();
                maxRise = Mathf.Max(maxRise, player.Velocity.y);
            }

            Assert.That(maxRise, Is.GreaterThan(settings.JumpVelocity * 0.8f), "buffered jump did not fire on landing");
        }

        // ---------- Helpers ----------

        void CreateGround(float left, float right, float top = 0f)
        {
            var go = new GameObject("TestGround") { layer = LayerMask.NameToLayer("Ground") };
            go.transform.position = new Vector3((left + right) * 0.5f, top - 0.5f, 0f);
            go.AddComponent<BoxCollider2D>().size = new Vector2(right - left, 1f);
            spawned.Add(go);
        }

        void SpawnPlayer(Vector2 feet)
        {
            var go = new GameObject("TestPlayer") { layer = LayerMask.NameToLayer("Player") };
            go.SetActive(false); // so Awake runs after settings are assigned
            go.transform.position = feet;
            var collider = go.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(0.8f, 1.9f);
            collider.offset = new Vector2(0f, 0.95f);
            player = go.AddComponent<PlayerController2D>();
            player.Settings = settings;
            playerBody = go.GetComponent<Rigidbody2D>();
            go.SetActive(true);
            spawned.Add(go);
        }

        IEnumerator SpawnPlayerOnGround(float x)
        {
            SpawnPlayer(new Vector2(x, 0.02f));
            for (int guard = Steps(1f); guard > 0 && !player.IsGrounded; guard--)
                yield return new WaitForFixedUpdate();
            Assert.That(player.IsGrounded, Is.True, "player never touched the ground");
        }

        IEnumerator RunOffLedge()
        {
            player.MoveInput = Vector2.right;
            for (int guard = Steps(2f); guard > 0 && player.IsGrounded; guard--)
                yield return new WaitForFixedUpdate();
            Assert.That(player.IsGrounded, Is.False, "never left the ledge");
        }

        static IEnumerator WaitSeconds(float seconds)
        {
            for (int i = 0; i < Steps(seconds); i++)
                yield return new WaitForFixedUpdate();
        }

        static int Steps(float seconds) => Mathf.CeilToInt(seconds / Time.fixedDeltaTime);
    }
}
