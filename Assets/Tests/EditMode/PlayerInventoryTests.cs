using NUnit.Framework;

namespace SimpleGame.Tests
{
    public class PlayerInventoryTests
    {
        PlayerInventory inventory;

        [SetUp]
        public void CreateInventory() => inventory = new PlayerInventory();

        [Test]
        public void CountsEachTypeSeparately()
        {
            Add(FruitType.Apple, 2);
            Add(FruitType.Grapes, 1);

            Assert.That(inventory.Count(FruitType.Apple), Is.EqualTo(2));
            Assert.That(inventory.Count(FruitType.Grapes), Is.EqualTo(1));
            Assert.That(inventory.Count(FruitType.Banana), Is.EqualTo(0));
            Assert.That(inventory.Total, Is.EqualTo(3));
        }

        [Test]
        public void HoldsTenFruitsInAnyMixAndRefusesTheEleventh()
        {
            Add(FruitType.Apple, 5);
            Add(FruitType.Orange, 4);
            Assert.That(inventory.IsFull, Is.False);
            Add(FruitType.Banana, 1);
            Assert.That(inventory.IsFull, Is.True);

            Assert.That(inventory.TryAdd(FruitType.Strawberry), Is.False);

            Assert.That(inventory.Total, Is.EqualTo(10));
            Assert.That(inventory.Count(FruitType.Strawberry), Is.EqualTo(0));
        }

        [Test]
        public void RemovingAFruitMakesRoomForAnother()
        {
            Add(FruitType.Apple, 10);

            Assert.That(inventory.TryRemove(FruitType.Apple), Is.True);

            Assert.That(inventory.Count(FruitType.Apple), Is.EqualTo(9));
            Assert.That(inventory.TryAdd(FruitType.Banana), Is.True);
        }

        [Test]
        public void RemovingAFruitThatIsNotHeldIsRefused()
        {
            Add(FruitType.Apple, 1);

            Assert.That(inventory.TryRemove(FruitType.Banana), Is.False);
            Assert.That(inventory.Total, Is.EqualTo(1));
        }

        [Test]
        public void NothingIsSelectedWhileEmpty()
        {
            Assert.That(inventory.Select(FruitType.Apple), Is.False);
            inventory.SelectNext(1);

            Assert.That(inventory.Selected, Is.Null);
        }

        [Test]
        public void TheFirstFruitIsSelectedAndLaterOnesKeepTheSelection()
        {
            Add(FruitType.Orange, 1);
            Add(FruitType.Apple, 1);

            Assert.That(inventory.Selected, Is.EqualTo(FruitType.Orange));
        }

        [Test]
        public void OnlyHeldTypesCanBeSelected()
        {
            Add(FruitType.Apple, 1);
            Add(FruitType.Banana, 1);

            Assert.That(inventory.Select(FruitType.Banana), Is.True);
            Assert.That(inventory.Select(FruitType.Grapes), Is.False);

            Assert.That(inventory.Selected, Is.EqualTo(FruitType.Banana));
        }

        [Test]
        public void SelectNextSkipsTypesNotHeldAndWrapsBothWays()
        {
            Add(FruitType.Apple, 1);
            Add(FruitType.Orange, 1);
            Add(FruitType.Strawberry, 1);

            inventory.SelectNext(1);
            Assert.That(inventory.Selected, Is.EqualTo(FruitType.Orange));
            inventory.SelectNext(-1);
            Assert.That(inventory.Selected, Is.EqualTo(FruitType.Apple));
            inventory.SelectNext(-1);
            Assert.That(inventory.Selected, Is.EqualTo(FruitType.Strawberry));
            inventory.SelectNext(1);
            Assert.That(inventory.Selected, Is.EqualTo(FruitType.Apple));
        }

        [Test]
        public void UsingUpTheSelectedTypeSelectsAnotherHeldOneOrNothing()
        {
            Add(FruitType.Apple, 1);
            Add(FruitType.Grapes, 1);

            inventory.TryRemove(FruitType.Apple);
            Assert.That(inventory.Selected, Is.EqualTo(FruitType.Grapes));
            inventory.TryRemove(FruitType.Grapes);
            Assert.That(inventory.Selected, Is.Null);
        }

        [Test]
        public void ChangedIsRaisedOnlyWhenSomethingChanged()
        {
            var changes = 0;
            inventory.Changed += () => changes++;

            Add(FruitType.Apple, 1);
            Assert.That(changes, Is.EqualTo(1));
            inventory.TryRemove(FruitType.Banana);
            Assert.That(changes, Is.EqualTo(1));
            inventory.TryRemove(FruitType.Apple);
            Assert.That(changes, Is.EqualTo(2));
        }

        void Add(FruitType type, int count)
        {
            for (var i = 0; i < count; i++)
                Assert.That(inventory.TryAdd(type), Is.True);
        }
    }
}
