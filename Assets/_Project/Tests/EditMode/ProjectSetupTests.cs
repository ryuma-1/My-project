using System.Linq;
using Game.Core;
using NUnit.Framework;
using UnityEditor;
using VContainer.Unity;

namespace Game.Tests
{
    public sealed class ProjectSetupTests
    {
        /// <summary>ビルド設定で有効なシーンは、Title、Field の順に並ぶ。</summary>
        [Test]
        public void EnabledBuildScenes_AreTitleThenField()
        {
            string[] paths = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Assert.That(paths, Is.EqualTo(new[]
            {
                "Assets/_Project/Scenes/Title.unity",
                "Assets/_Project/Scenes/Field.unity",
            }));
        }

        /// <summary>事前読み込みされる VContainerSettings のルートには、RootLifetimeScope が設定されている。</summary>
        [Test]
        public void PreloadedVContainerSettings_RootLifetimeScope_IsRootLifetimeScope()
        {
            VContainerSettings settings = PlayerSettings.GetPreloadedAssets().OfType<VContainerSettings>().SingleOrDefault();
            Assert.That(settings, Is.Not.Null, "VContainerSettings が事前読み込みのアセットにない");
            Assert.That(settings.RootLifetimeScope, Is.InstanceOf<RootLifetimeScope>());
        }
    }
}
