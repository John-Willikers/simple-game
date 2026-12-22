using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace SimpleGame.Tests
{
    /// <summary>Loads the real playground scene with a simulated keyboard and mouse.</summary>
    public abstract class PlaygroundTestBase
    {
        protected readonly InputTestFixture Input = new InputTestFixture();
        protected Keyboard Keyboard;
        protected Mouse Mouse;
        protected FirstPersonController Player;
        protected PlayerInteractor Interactor;
        protected GameHud Hud;

        [UnitySetUp]
        public IEnumerator LoadPlayground()
        {
            Input.Setup();
            Keyboard = InputSystem.AddDevice<Keyboard>();
            Mouse = InputSystem.AddDevice<Mouse>();
            yield return SceneManager.LoadSceneAsync("Playground", LoadSceneMode.Single);
            yield return null;
            FindSceneObjects();
        }

        protected void FindSceneObjects()
        {
            Player = Object.FindAnyObjectByType<FirstPersonController>();
            Assert.That(Player, Is.Not.Null, "The playground has no player.");
            Interactor = Player.GetComponent<PlayerInteractor>();
            Hud = Object.FindAnyObjectByType<GameHud>();
        }

        /// <summary>Puts the player just south of a target, looking straight at it.</summary>
        protected IEnumerator LookAt(Vector3 target)
        {
            Player.enabled = false;
            var view = Player.GetComponentInChildren<Camera>().transform;
            Player.transform.SetPositionAndRotation(new Vector3(target.x, 0f, target.z - 1.3f), Quaternion.identity);
            view.LookAt(target);
            Physics.SyncTransforms();
            yield return null;
        }

        protected IEnumerator Tap(ButtonControl button)
        {
            Input.Press(button);
            yield return null;
            Input.Release(button);
            yield return null;
        }

        protected static FruitItem[] FruitOnTheGround() => Object.FindObjectsByType<FruitItem>(FindObjectsSortMode.None);

        protected static FruitTable TableFor(FruitType type)
        {
            var table = Object.FindObjectsByType<FruitTable>(FindObjectsSortMode.None).FirstOrDefault(t => t.Accepts == type);
            Assert.That(table, Is.Not.Null, $"There is no table for {type}.");
            return table;
        }

        /// <summary>Looks at a table's top and presses E.</summary>
        protected IEnumerator UseTable(FruitType type)
        {
            yield return LookAt(TableFor(type).transform.position + Vector3.up);
            yield return Tap(Keyboard.eKey);
        }

        protected IEnumerator PickUp(FruitItem fruit)
        {
            yield return LookAt(fruit.GetComponent<Collider>().bounds.center);
            yield return Tap(Keyboard.eKey);
        }

        [UnityTearDown]
        public IEnumerator UnloadPlayground()
        {
            var playground = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("Empty " + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(playground);
            Input.TearDown();
        }
    }
}
