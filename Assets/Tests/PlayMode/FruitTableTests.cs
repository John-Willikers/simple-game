using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SimpleGame.Tests
{
    public class FruitTableTests : PlaygroundTestBase
    {
        [UnityTest]
        public IEnumerator MatchingFruitMovesFromTheHandsToTheTable()
        {
            Interactor.Inventory.TryAdd(FruitType.Banana);
            Interactor.Inventory.TryAdd(FruitType.Banana);

            yield return UseTable(FruitType.Banana);

            Assert.That(Interactor.Inventory.Count(FruitType.Banana), Is.EqualTo(1));
            Assert.That(TableFor(FruitType.Banana).PlacedCount, Is.EqualTo(1));
            Assert.That(VisibleStack(FruitType.Banana), Is.EqualTo(1));
            Assert.That(Hud.Progress, Is.EqualTo("1/25"));
            Assert.That(Hud.Message, Is.Empty);
        }

        [UnityTest]
        public IEnumerator TheWrongFruitStaysInTheHands()
        {
            Interactor.Inventory.TryAdd(FruitType.Banana);

            yield return UseTable(FruitType.Apple);

            Assert.That(Hud.Message, Is.EqualTo("No, that doesn't go there!"));
            Assert.That(Interactor.Inventory.Count(FruitType.Banana), Is.EqualTo(1));
            Assert.That(TableFor(FruitType.Apple).PlacedCount, Is.EqualTo(0));
            Assert.That(VisibleStack(FruitType.Apple), Is.EqualTo(0));
            Assert.That(Hud.Progress, Is.EqualTo("0/25"));
        }

        [UnityTest]
        public IEnumerator UsingATableEmptyHandedSaysSo()
        {
            yield return UseTable(FruitType.Apple);

            Assert.That(Hud.Message, Is.EqualTo("You're not holding anything."));
        }

        [UnityTest]
        public IEnumerator PlacedFruitCannotBePickedUpAgain()
        {
            Interactor.Inventory.TryAdd(FruitType.Orange);
            yield return UseTable(FruitType.Orange);
            var placed = TableFor(FruitType.Orange).GetComponentsInChildren<Renderer>()
                .Single(IsStacked);

            yield return LookAt(placed.bounds.center);
            yield return Tap(Keyboard.eKey);

            Assert.That(Interactor.Inventory.Total, Is.EqualTo(0));
            Assert.That(TableFor(FruitType.Orange).PlacedCount, Is.EqualTo(1));
        }

        static int VisibleStack(FruitType type) =>
            TableFor(type).GetComponentsInChildren<Renderer>().Count(IsStacked);

        static bool IsStacked(Renderer renderer)
        {
            for (var t = renderer.transform; t != null; t = t.parent)
                if (t.name.StartsWith("Stack"))
                    return true;
            return false;
        }
    }
}
