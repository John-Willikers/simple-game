using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace SimpleGame.Tests
{
    public class TidyUpGameTests : PlaygroundTestBase
    {
        static readonly FruitType[] Types = (FruitType[])Enum.GetValues(typeof(FruitType));

        [UnityTest]
        public IEnumerator PlayingFromStartToFinishWinsOnlyOnTheLastFruit()
        {
            var placed = 0;
            while (placed < 25)
            {
                while (!Interactor.Inventory.IsFull && FruitOnTheGround().Length > 0)
                {
                    var before = Interactor.Inventory.Total;
                    yield return PickUp(FruitOnTheGround().First());
                    Assert.That(Interactor.Inventory.Total, Is.EqualTo(before + 1), "a fruit could not be picked up");
                }

                while (Interactor.Inventory.Selected is FruitType type)
                {
                    Assert.That(WinScreen(), Is.Null, $"won after {placed} fruits");
                    yield return UseTable(type);
                    placed++;
                    Assert.That(Hud.Progress, Is.EqualTo($"{placed}/25"));
                }
            }

            Assert.That(WinScreen(), Is.Not.Null);
            Assert.That(WinScreen().GetComponentsInChildren<Text>().Select(t => t.text),
                Is.EquivalentTo(new[] { "You won, you're a good gamer!", "Awesome!" }));
            Assert.That(Player.InputEnabled, Is.False);
            Assert.That(Player.CursorLocked, Is.False);
        }

        [UnityTest]
        public IEnumerator ClickingAwesomeStartsAFreshRoundWithWorkingControls()
        {
            foreach (var type in Types)
                for (var i = 0; i < 5; i++)
                    Assert.That(TableFor(type).TryPlace(type), Is.True);
            yield return null;
            var button = WinScreen().GetComponentInChildren<Button>();
            var oldPlayer = Player;

            Input.Set(Mouse.position, (Vector2)button.transform.position);
            yield return null;
            yield return Tap(Mouse.leftButton);
            yield return null;
            yield return null;

            Assert.That(oldPlayer == null, "the scene was not reloaded");
            FindSceneObjects();
            Assert.That(WinScreen(), Is.Null);
            Assert.That(FruitOnTheGround().Length, Is.EqualTo(25));
            Assert.That(Types.Sum(t => TableFor(t).PlacedCount), Is.EqualTo(0));
            Assert.That(Hud.Progress, Is.EqualTo("0/25"));
            Assert.That(Hud.Carried, Is.EqualTo("0/10"));
            Assert.That(Player.CursorLocked, Is.True);

            var start = Player.transform.position;
            Input.Press(Keyboard.wKey);
            yield return new WaitForSeconds(0.3f);
            Assert.That(Player.transform.position.z - start.z, Is.GreaterThan(0.5f));
        }

        // GameObject.Find only sees active objects, so this is null until the win screen shows.
        static GameObject WinScreen() => GameObject.Find("Win Screen");
    }
}
