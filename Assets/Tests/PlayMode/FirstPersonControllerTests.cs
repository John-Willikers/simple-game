using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SimpleGame.Tests
{
    public class FirstPersonControllerTests : PlaygroundTestBase
    {
        [UnityTest]
        public IEnumerator HoldingWMovesThePlayerForward()
        {
            var start = Player.transform.position;
            var forward = Player.transform.forward;

            Input.Press(Keyboard.wKey);
            yield return new WaitForSeconds(0.3f);

            Assert.That(Vector3.Dot(Player.transform.position - start, forward), Is.GreaterThan(0.5f));
        }

        [UnityTest]
        public IEnumerator WalkingIntoAWallDoesNotLeaveTheRoom()
        {
            var wall = GameObject.Find("Wall South").GetComponent<Collider>().bounds;
            Place(new Vector3(0f, 0.1f, wall.max.z + 1f), Quaternion.Euler(0f, 180f, 0f));

            Input.Press(Keyboard.wKey);
            yield return new WaitForSeconds(1f);

            Assert.That(Player.transform.position.z, Is.LessThan(wall.max.z + 0.8f), "never reached the wall");
            Assert.That(Player.transform.position.z, Is.GreaterThan(wall.max.z), "went through the wall");
        }

        [UnityTest]
        public IEnumerator GravityPullsThePlayerToTheFloor()
        {
            Place(new Vector3(0f, 1.5f, 0f), Quaternion.identity);

            yield return new WaitForSeconds(1.2f);

            Assert.That(Player.transform.position.y, Is.EqualTo(0f).Within(0.15f));
        }

        [UnityTest]
        public IEnumerator MovingTheMouseSidewaysTurnsThePlayer()
        {
            var yaw = Player.transform.eulerAngles.y;

            Input.Move(Mouse.position, new Vector2(200f, 0f), new Vector2(200f, 0f), queueEventOnly: true);
            yield return null;

            Assert.That(Mathf.DeltaAngle(yaw, Player.transform.eulerAngles.y), Is.GreaterThan(1f));
        }

        [UnityTest]
        public IEnumerator VerticalLookStopsAt85DegreesUpAndDown()
        {
            var view = Player.GetComponentInChildren<Camera>().transform;

            Input.Move(Mouse.position, new Vector2(0f, 9000f), new Vector2(0f, 9000f), queueEventOnly: true);
            yield return null;
            Assert.That(Mathf.DeltaAngle(0f, view.localEulerAngles.x), Is.EqualTo(-85f).Within(0.1f));

            Input.Move(Mouse.position, new Vector2(0f, -20000f), new Vector2(0f, -29000f), queueEventOnly: true);
            yield return null;
            Assert.That(Mathf.DeltaAngle(0f, view.localEulerAngles.x), Is.EqualTo(85f).Within(0.1f));
        }

        [UnityTest]
        public IEnumerator EscapeReleasesTheCursorAndClickingLocksItAgain()
        {
            Assert.That(Player.CursorLocked, Is.True, "locked at the start");

            Input.PressAndRelease(Keyboard.escapeKey);
            yield return null;
            Assert.That(Player.CursorLocked, Is.False, "after Escape");

            Input.PressAndRelease(Mouse.leftButton);
            yield return null;
            Assert.That(Player.CursorLocked, Is.True, "after a click");
        }

        [UnityTest]
        public IEnumerator TurningInputOffStopsMovementAndKeepsTheCursorFree()
        {
            Player.InputEnabled = false;
            var start = Player.transform.position;

            Input.Press(Keyboard.wKey);
            Input.PressAndRelease(Mouse.leftButton);
            yield return new WaitForSeconds(0.3f);

            var moved = Player.transform.position - start;
            Assert.That(new Vector2(moved.x, moved.z).magnitude, Is.LessThan(0.01f));
            Assert.That(Player.CursorLocked, Is.False);
        }

        void Place(Vector3 position, Quaternion rotation)
        {
            Player.transform.SetPositionAndRotation(position, rotation);
            Physics.SyncTransforms();
        }
    }
}
