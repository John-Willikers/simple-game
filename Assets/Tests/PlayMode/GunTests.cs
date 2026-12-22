using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SimpleGame.Tests
{
    public class GunTests : PlaygroundTestBase
    {
        PlayerGun Gun => Player.GetComponent<PlayerGun>();

        [UnityTest]
        public IEnumerator TheGunIsPickedUpFromItsStand()
        {
            var item = Object.FindAnyObjectByType<GunItem>();
            yield return LookAt(item.transform.position);
            Assert.That(Hud.Prompt, Is.EqualTo("[E] Pick up Gun"));
            yield return Tap(Keyboard.eKey);

            Assert.That(Gun.HasGun, Is.True);
            Assert.That(item == null, "the gun is still on its stand");
            Assert.That(Interactor.Inventory.Total, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator ClickingWithoutTheGunDoesNothing()
        {
            yield return Shoot(FruitOnTheGround().First());

            Assert.That(FruitOnTheGround().Any(f => f.IsLoose), Is.False);
        }

        [UnityTest]
        public IEnumerator AShotFruitFliesOffAndScattersItsPile()
        {
            Gun.Take();
            var fruit = FruitOnTheGround().Where(f => f.Type != FruitType.Orange).OrderByDescending(f => f.transform.position.y).First();
            var start = fruit.transform.position;
            yield return Shoot(fruit);
            yield return new WaitForSeconds(0.3f);

            Assert.That(Vector3.Distance(fruit.transform.position, start), Is.GreaterThan(2f));
            Assert.That(FruitOnTheGround().Count(f => f.IsLoose), Is.GreaterThanOrEqualTo(5));
        }

        [UnityTest]
        public IEnumerator AShotOrangeExplodesAndScattersItsPile()
        {
            Gun.Take();
            var orange = TopOrange();
            yield return Shoot(orange);

            Assert.That(orange == null, "the orange is still there");
            Assert.That(FruitOnTheGround().Length, Is.EqualTo(24));
            Assert.That(FruitOnTheGround().Count(f => f.IsLoose), Is.GreaterThanOrEqualTo(4));
            Assert.That(Hud.Progress, Is.EqualTo("0/24"));
            Assert.That(Object.FindAnyObjectByType<FruitExplosion>(), Is.Not.Null);

            yield return new WaitForSeconds(1.5f);
            Assert.That(Object.FindAnyObjectByType<FruitExplosion>(), Is.Null, "the explosion was not cleaned up");
        }

        [UnityTest]
        public IEnumerator AShotOrangeOnItsTableExplodes()
        {
            Gun.Take();
            var table = TableFor(FruitType.Orange);
            table.TryPlace(FruitType.Orange);
            Assert.That(Hud.Progress, Is.EqualTo("1/25"));
            yield return null;

            var placed = table.GetComponentsInChildren<Collider>().First(c => c.name.StartsWith("Stack"));
            yield return LookAt(placed.bounds.center);
            yield return Tap(Mouse.leftButton);

            Assert.That(table.PlacedCount, Is.EqualTo(0));
            Assert.That(FruitOnTheGround().Length, Is.EqualTo(25));
            Assert.That(Hud.Progress, Is.EqualTo("0/24"));
        }

        [UnityTest]
        public IEnumerator BlowingUpTheLastMissingOrangeWinsTheRound()
        {
            Gun.Take();
            foreach (var table in Object.FindObjectsByType<FruitTable>(FindObjectsSortMode.None))
                for (var i = 0; i < (table.Accepts == FruitType.Orange ? 4 : 5); i++)
                    table.TryPlace(table.Accepts);
            Assert.That(Hud.Progress, Is.EqualTo("24/25"));
            Assert.That(GameObject.Find("Win Screen"), Is.Null);

            yield return Shoot(TopOrange());

            Assert.That(Hud.Progress, Is.EqualTo("24/24"));
            Assert.That(GameObject.Find("Win Screen"), Is.Not.Null);
        }

        [UnityTest]
        public IEnumerator FlyingFruitKnocksOtherFruitLoose()
        {
            var fruit = FruitOnTheGround();
            var thrown = fruit[0];
            var target = fruit.First(f => Vector3.Distance(f.transform.position, thrown.transform.position) > 2f);
            thrown.transform.position = target.transform.position + Vector3.up * 1.5f;
            Physics.SyncTransforms();
            thrown.Knock(Vector3.down * 10f);
            yield return new WaitForSeconds(0.5f);

            Assert.That(fruit.Count(f => f != thrown && f.IsLoose), Is.GreaterThanOrEqualTo(1));
        }

        [UnityTest]
        public IEnumerator ShootingPlacedFruitTakesItOffTheTableAndTheScore()
        {
            Gun.Take();
            var table = TableFor(FruitType.Apple);
            for (var i = 0; i < 3; i++)
                table.TryPlace(FruitType.Apple);
            Assert.That(Hud.Progress, Is.EqualTo("3/25"));
            var before = FruitOnTheGround().Length;
            yield return null;

            var placed = table.GetComponentsInChildren<Collider>().First(c => c.name.StartsWith("Stack"));
            yield return LookAt(placed.bounds.center);
            yield return Tap(Mouse.leftButton);

            Assert.That(table.PlacedCount, Is.EqualTo(0));
            Assert.That(Hud.Progress, Is.EqualTo("0/25"));
            Assert.That(FruitOnTheGround().Length, Is.EqualTo(before + 3));
            Assert.That(table.TryPlace(FruitType.Apple), Is.True);
        }

        [UnityTest]
        public IEnumerator LooseFruitUnderATableCanBePickedUp()
        {
            var fruit = FruitOnTheGround().First();
            fruit.transform.position = TableFor(FruitType.Apple).transform.position;
            Physics.SyncTransforms();
            yield return LookAt(fruit.GetComponent<Collider>().bounds.center);
            Player.transform.position += Vector3.down * 1.2f;
            Player.GetComponentInChildren<Camera>().transform.LookAt(fruit.GetComponent<Collider>().bounds.center);
            yield return null;
            yield return Tap(Keyboard.eKey);

            Assert.That(Interactor.Inventory.Total, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator FruitNeverLeavesTheRoom()
        {
            var fruit = FruitOnTheGround();
            Random.InitState(1);
            Time.timeScale = 4f;
            for (var round = 0; round < 15; round++)
            {
                foreach (var f in fruit)
                    f.Knock(Random.onUnitSphere * 25f);
                yield return new WaitForSeconds(0.6f);
            }
            yield return new WaitForSeconds(3f);

            foreach (var f in fruit)
            {
                var p = f.transform.position;
                Assert.That(Mathf.Abs(p.x) < 8.3f && Mathf.Abs(p.z) < 8.3f && p.y > -0.5f && p.y < 6.3f, $"{f.name} is at {p}");
            }
        }

        [UnityTest]
        public IEnumerator ThePlayerWalksThroughFruit()
        {
            var pile = FruitOnTheGround().OrderBy(f => f.transform.position.sqrMagnitude).First().transform.position;
            Player.enabled = false;
            Player.transform.position = new Vector3(pile.x, 0.05f, pile.z - 1f);
            Physics.SyncTransforms();
            var body = Player.GetComponent<CharacterController>();
            for (var i = 0; i < 40; i++)
            {
                body.Move(new Vector3(0f, -0.02f, 0.05f));
                yield return null;
            }

            Assert.That(Player.transform.position.z, Is.GreaterThan(pile.z + 0.8f));
            Assert.That(Player.transform.position.y, Is.LessThan(0.15f));
        }

        [TearDown]
        public void RestoreTime() => Time.timeScale = 1f;

        static FruitItem TopOrange() =>
            FruitOnTheGround().Where(f => f.Type == FruitType.Orange).OrderByDescending(f => f.transform.position.y).First();

        IEnumerator Shoot(FruitItem fruit)
        {
            yield return LookAt(fruit.GetComponent<Collider>().bounds.center);
            yield return Tap(Mouse.leftButton);
        }
    }
}
