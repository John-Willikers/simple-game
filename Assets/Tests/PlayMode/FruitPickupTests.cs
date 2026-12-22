using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SimpleGame.Tests
{
    public class FruitPickupTests : PlaygroundTestBase
    {
        [UnityTest]
        public IEnumerator FiveOfEachFruitLieOnTheGround()
        {
            foreach (FruitType type in Enum.GetValues(typeof(FruitType)))
                Assert.That(FruitOnTheGround().Count(f => f.Type == type), Is.EqualTo(5), type.ToString());
            yield break;
        }

        [UnityTest]
        public IEnumerator PressingEPicksUpTheTargetedFruit()
        {
            var fruit = FruitOnTheGround().OrderByDescending(f => f.transform.position.y).First();
            var type = fruit.Type;

            yield return LookAt(fruit.GetComponent<Collider>().bounds.center);
            Assert.That(Hud.Prompt, Does.Contain("Pick up"));
            yield return Tap(Keyboard.eKey);

            Assert.That(FruitOnTheGround().Length, Is.EqualTo(24));
            Assert.That(Interactor.Inventory.Total, Is.EqualTo(1));
            Assert.That(Interactor.Inventory.Count(type), Is.EqualTo(1));
            Assert.That(Hud.Carried, Is.EqualTo("1/10"));
            Assert.That(Hud.SlotText(type), Does.EndWith("x1"));
        }

        [UnityTest]
        public IEnumerator TheEleventhFruitStaysOnTheGround()
        {
            for (var i = 0; i < 10; i++)
                yield return PickUp(FruitOnTheGround().First());
            Assert.That(Hud.Carried, Is.EqualTo("10/10"));
            Assert.That(Hud.Message, Is.Empty);

            var eleventh = FruitOnTheGround().First();
            yield return PickUp(eleventh);

            Assert.That(eleventh != null, "the eleventh fruit left the ground");
            Assert.That(FruitOnTheGround().Length, Is.EqualTo(15));
            Assert.That(Interactor.Inventory.Total, Is.EqualTo(10));
            Assert.That(Hud.Message, Is.EqualTo("Your hands are full!"));
        }

        [UnityTest]
        public IEnumerator FruitOutOfReachIsNotTargeted()
        {
            var fruit = FruitOnTheGround().First();
            yield return LookAt(fruit.GetComponent<Collider>().bounds.center);
            Player.transform.position += Vector3.back * 3f;
            Player.GetComponentInChildren<Camera>().transform.LookAt(fruit.GetComponent<Collider>().bounds.center);
            yield return Tap(Keyboard.eKey);

            Assert.That(Hud.Prompt, Is.Empty);
            Assert.That(Interactor.Inventory.Total, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator NumberKeysAndTheScrollWheelChooseTheHeldFruit()
        {
            Player.enabled = false;
            var held = UnityEngine.Object.FindAnyObjectByType<HeldFruitView>();
            Assert.That(held.Shown, Is.Null);
            Interactor.Inventory.TryAdd(FruitType.Apple);
            Interactor.Inventory.TryAdd(FruitType.Orange);
            Assert.That(held.Shown, Is.EqualTo(FruitType.Apple));

            yield return Tap(Keyboard.digit3Key);
            Assert.That(held.Shown, Is.EqualTo(FruitType.Orange));

            Input.Set(Mouse.scroll, new Vector2(0f, -1f));
            yield return null;
            Assert.That(held.Shown, Is.EqualTo(FruitType.Apple));
        }

        [UnityTest]
        public IEnumerator NothingIsPickedUpWhileInputIsOff()
        {
            yield return LookAt(FruitOnTheGround().First().GetComponent<Collider>().bounds.center);
            Player.InputEnabled = false;
            yield return Tap(Keyboard.eKey);

            Assert.That(FruitOnTheGround().Length, Is.EqualTo(25));
        }
    }
}
