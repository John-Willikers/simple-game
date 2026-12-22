using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace SimpleGame.Tests
{
    public class BuildSettingsTests
    {
        [Test]
        public void PlaygroundIsTheFirstEnabledSceneInTheBuild()
        {
            var scene = EditorBuildSettings.scenes.First(s => s.enabled);

            Assert.That(scene.path, Is.EqualTo("Assets/Scenes/Playground.unity"));
        }
    }
}
