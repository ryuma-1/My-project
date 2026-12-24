using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEditor;
using VContainer.Unity;

namespace Game.Tests
{
    public sealed class ProjectSetupTests
    {
        [Test]
        public void ビルド設定のシーンはTitleとFieldの順に並ぶ()
        {
            string[] paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Assert.That(paths, Is.EqualTo(new[]
            {
                "Assets/_Project/Scenes/Title.unity",
                "Assets/_Project/Scenes/Field.unity",
            }));
        }

        [Test]
        public void VContainerSettingsが事前読み込みされルートにRootLifetimeScopeが設定されている()
        {
            VContainerSettings settings = PlayerSettings.GetPreloadedAssets().OfType<VContainerSettings>().SingleOrDefault();
            Assert.That(settings, Is.Not.Null);
            Assert.That(settings.RootLifetimeScope, Is.InstanceOf<RootLifetimeScope>());
        }
    }
}
