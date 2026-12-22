using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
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

        [UnitySetUp]
        public IEnumerator LoadPlayground()
        {
            Input.Setup();
            Keyboard = InputSystem.AddDevice<Keyboard>();
            Mouse = InputSystem.AddDevice<Mouse>();
            yield return SceneManager.LoadSceneAsync("Playground", LoadSceneMode.Single);
            yield return null;
            Player = Object.FindAnyObjectByType<FirstPersonController>();
            Assert.That(Player, Is.Not.Null, "The playground has no player.");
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
