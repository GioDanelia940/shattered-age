using System.Collections;
using NUnit.Framework;
using ShatteredAge.Core;
using ShatteredAge.UI;
using ShatteredAge.World;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The hub's pieces (docs/design/hub.md): jump-through floors, walk-in buildings, NPC greetings. Built in code (D11).</summary>
    public class HubTests
    {
        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null;
        }

        // ---------- Jump-through floors ----------

        IEnumerator PlayerUnderAFloor(float floorTop)
        {
            world.CreateGround(-20f, 20f);
            world.CreateOneWayPlatform(new Vector2(0f, floorTop - 0.25f), new Vector2(6f, 0.5f));
            yield return world.CreatePlayerOnGround(0f, p => player = p);
        }

        [UnityTest]
        public IEnumerator JumpingUnderAOneWayFloor_PassesThrough_AndLandsOnTop()
        {
            yield return PlayerUnderAFloor(2.5f);
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => player.Feet.y > 1f, 0.5f, "the jump never started");
            yield return WaitUntil(() => player.Controller.Velocity.y < 0f, 1f, "never reached the top of the jump");
            yield return WaitUntil(() => player.Controller.IsGrounded, 1f, "never landed");
            Assert.That(player.Feet.y, Is.EqualTo(2.5f).Within(0.1f), "lands on top of the floor it jumped up through");
        }

        [UnityTest]
        public IEnumerator DownAndJump_OnAOneWayFloor_DropsThrough()
        {
            world.CreateGround(-20f, 20f);
            world.CreateOneWayPlatform(new Vector2(0f, 2.25f), new Vector2(6f, 0.5f));
            player = world.CreatePlayer(new Vector2(0f, 2.52f));
            yield return WaitUntilGrounded(player.Controller);
            Assert.That(player.Feet.y, Is.EqualTo(2.5f).Within(0.1f), "setup: standing on the floor");

            player.Controller.MoveInput = Vector2.down;
            player.Controller.PressJump();
            yield return WaitUntil(() => player.Feet.y < 0.1f && player.Controller.IsGrounded, 1.5f, "should drop through to the ground below");
            player.Controller.MoveInput = Vector2.zero;

            // The floor is solid again from above: jump back up and land on it.
            yield return WaitSeconds(0.3f);
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => player.Feet.y > 1f, 0.5f, "the jump never started");
            yield return WaitUntil(() => player.Controller.Velocity.y < 0f, 1f, "never reached the top of the jump");
            yield return WaitUntil(() => player.Controller.IsGrounded, 1f, "never landed");
            Assert.That(player.Feet.y, Is.EqualTo(2.5f).Within(0.1f), "the floor holds again after the drop");
        }

        [UnityTest]
        public IEnumerator PlainJump_OnAOneWayFloor_StillJumps()
        {
            world.CreateGround(-20f, 20f);
            world.CreateOneWayPlatform(new Vector2(0f, 2.25f), new Vector2(6f, 0.5f));
            player = world.CreatePlayer(new Vector2(0f, 2.52f));
            yield return WaitUntilGrounded(player.Controller);

            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => player.Feet.y > 4f, 1f, "Jump without Down jumps up as usual");
        }

        [UnityTest]
        public IEnumerator DownAndJump_OnSolidGround_IsANormalJump()
        {
            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            player.Controller.MoveInput = Vector2.down;
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => player.Feet.y > 1.5f, 1f, "there's nothing to drop through, so it jumps");
        }

        // ---------- Walk-in buildings ----------

        [UnityTest]
        public IEnumerator WalkingIntoABuilding_FadesItsFront_AndLeavingBringsItBack()
        {
            world.CreateGround(-20f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            var front = world.Track(new GameObject("TestFront")).AddComponent<SpriteRenderer>();
            var buildingObject = world.Track(new GameObject("TestBuilding"));
            buildingObject.SetActive(false);
            buildingObject.transform.position = new Vector2(10f, 0f);
            var building = buildingObject.AddComponent<BuildingCutaway>();
            building.Configure(new Vector2(0f, 4f), new Vector2(8f, 8f), 1 << world.PlayerLayer, new[] { front });
            buildingObject.SetActive(true);

            yield return WaitSeconds(0.2f);
            Assert.That(building.PlayerInside, Is.False);
            Assert.That(front.color.a, Is.EqualTo(1f).Within(0.01f), "solid while she's outside");

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => building.PlayerInside, 2f, "walking in should count as inside");
            player.Controller.MoveInput = Vector2.zero;
            yield return WaitUntil(() => front.color.a < 0.05f, 1f, "the front should fade away");

            player.Controller.MoveInput = Vector2.left;
            yield return WaitUntil(() => !building.PlayerInside, 2f, "walking out should count as outside");
            player.Controller.MoveInput = Vector2.zero;
            yield return WaitUntil(() => front.color.a > 0.95f, 1f, "the front should come back");
        }

        // ---------- Background ----------

        ParallaxLayer CreateLayer(Camera cam, Vector3 at, Vector2 follow, float texel)
        {
            var layerObject = world.Track(new GameObject("TestLayer"));
            layerObject.SetActive(false);
            layerObject.transform.position = at;
            var layer = layerObject.AddComponent<ParallaxLayer>();
            layer.Configure(follow, texel, cam);
            layerObject.SetActive(true);
            return layer;
        }

        [UnityTest]
        public IEnumerator AParallaxLayer_FollowsItsShareOfTheCamerasMovement()
        {
            var cam = world.Track(new GameObject("TestCamera")).AddComponent<Camera>();
            cam.transform.position = new Vector3(10f, 2f, -10f);
            var layer = CreateLayer(cam, new Vector3(10f, 2f, 5f), new Vector2(0.5f, 0.25f), 0f);

            cam.transform.position = new Vector3(20f, 6f, -10f);
            yield return null;
            yield return null;
            Vector3 at = layer.transform.position;
            Assert.That(at.x, Is.EqualTo(15f).Within(0.001f), "half of the camera's 10 units sideways");
            Assert.That(at.y, Is.EqualTo(3f).Within(0.001f), "a quarter of its 4 units up");
            Assert.That(at.z, Is.EqualTo(5f), "its depth stays");

            cam.transform.position = new Vector3(10f, 2f, -10f);
            yield return null;
            Assert.That((Vector2)layer.transform.position, Is.EqualTo(new Vector2(10f, 2f)), "back where it was placed when the camera returns");
        }

        [UnityTest]
        public IEnumerator AParallaxLayer_SnapsToItsTexelGrid()
        {
            var cam = world.Track(new GameObject("TestCamera")).AddComponent<Camera>();
            cam.transform.position = new Vector3(0f, 0f, -10f);
            var layer = CreateLayer(cam, Vector3.zero, new Vector2(0.5f, 0.5f), 0.25f);

            cam.transform.position = new Vector3(1.3f, -0.9f, -10f); // half of it is 0.65, -0.45
            yield return null;
            yield return null;
            Assert.That(layer.transform.position.x, Is.EqualTo(0.75f).Within(0.0001f));
            Assert.That(layer.transform.position.y, Is.EqualTo(-0.5f).Within(0.0001f));
        }

        // ---------- Interact prompt ----------

        T CreateInteractable<T>(string name, Vector2 centre) where T : Component
        {
            var go = world.Track(new GameObject(name) { layer = world.InteractableLayer });
            go.transform.position = centre;
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2f, 3f);
            return go.AddComponent<T>();
        }

        InteractPrompt CreatePrompt(BoolEventChannel menu = null)
        {
            var promptObject = world.Track(new GameObject("TestPrompt"));
            promptObject.SetActive(false);
            var prompt = promptObject.AddComponent<InteractPrompt>();
            prompt.Configure(player.Interactor, null, menu);
            promptObject.SetActive(true);
            return prompt;
        }

        [UnityTest]
        public IEnumerator StandingAtADoor_ThePromptSaysWhereItLeads_AndGoesWhenYouWalkAway()
        {
            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            var door = CreateInteractable<Door>("TestDoor", new Vector2(0.5f, 1.5f));
            door.Configure(null, new RoomTransitionRequest("Somewhere", "here"), "Movement wing");
            InteractPrompt prompt = CreatePrompt();

            yield return WaitUntil(() => prompt.IsShowing, 0.5f, "standing at the door should show its prompt");
            Assert.That(player.Interactor.Current, Is.SameAs(door));
            Assert.That(prompt.Action, Is.EqualTo("Enter: Movement wing"));
            Assert.That(prompt.Key, Is.Not.Empty, "it names the key to press");

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => !prompt.IsShowing, 2f, "walking away should hide the prompt");
            player.Controller.MoveInput = Vector2.zero;
            Assert.That(player.Interactor.Current, Is.Null);
        }

        [UnityTest]
        public IEnumerator ThePrompt_ShowsTheNearestThing_AndHidesWhileAMenuIsOpen()
        {
            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            var near = CreateInteractable<Npc>("NearNpc", new Vector2(0.2f, 1.5f));
            var far = CreateInteractable<Npc>("FarNpc", new Vector2(1.6f, 1.5f));
            var menu = world.Track(ScriptableObject.CreateInstance<BoolEventChannel>());
            InteractPrompt prompt = CreatePrompt(menu);

            yield return WaitUntil(() => prompt.IsShowing, 0.5f, "standing at the NPCs should show a prompt");
            Assert.That(player.Interactor.Current, Is.SameAs(near), "the nearer one is the one Interact would use");
            Assert.That(far, Is.Not.Null);
            Assert.That(prompt.Action, Is.EqualTo("Talk"));

            menu.Raise(true);
            yield return null;
            Assert.That(prompt.IsShowing, Is.False, "a menu hides the prompt");
            menu.Raise(false);
            yield return WaitUntil(() => prompt.IsShowing, 0.5f, "closing the menu brings it back");
        }

        // ---------- NPCs ----------

        [UnityTest]
        public IEnumerator TalkingToAnNpc_ShowsTheirLinesInTurn_InTheDialogueBox()
        {
            var channel = world.Track(ScriptableObject.CreateInstance<DialogueChannel>());
            var boxObject = world.Track(new GameObject("TestDialogueBox"));
            boxObject.SetActive(false);
            var box = boxObject.AddComponent<DialogueBox>();
            box.Configure(channel, 1f);
            boxObject.SetActive(true);

            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            var npcObject = world.Track(new GameObject("TestNpc") { layer = world.InteractableLayer });
            npcObject.transform.position = new Vector2(0.5f, 1f);
            var trigger = npcObject.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2f, 2f);
            var npc = npcObject.AddComponent<Npc>();
            npc.Configure("Smith", new[] { "First.", "Second." }, channel);

            player.Interactor.PressInteract();
            yield return WaitUntil(() => box.IsShowing, 0.5f, "talking should show a line");
            Assert.That(box.Current.Speaker, Is.EqualTo("Smith"));
            Assert.That(box.Current.Text, Is.EqualTo("First."));

            player.Interactor.PressInteract();
            yield return WaitUntil(() => box.Current.Text == "Second.", 0.5f, "talking again shows the next line");

            yield return WaitUntil(() => !box.IsShowing, 2f, "the box hides after a while");
        }
    }
}
