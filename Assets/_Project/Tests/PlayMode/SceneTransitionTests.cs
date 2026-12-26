using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Game.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace Game.Tests
{
    public sealed class SceneTransitionTests
    {
        /// <summary>Title から Field へ切り替えると、Field がアクティブなシーンになる。</summary>
        [Test]
        public async Task LoadAsync_TitleToField_ActivatesField()
        {
            await LoadFieldFromTitleAsync();

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.Field));
        }

        /// <summary>Title から Field へ切り替えた後も、ルート LifetimeScope が同じインスタンスのまま残る。</summary>
        [Test]
        public async Task LoadAsync_TitleToField_KeepsRootScope()
        {
            RootLifetimeScope root = await LoadFieldFromTitleAsync();

            Assert.That(Object.FindAnyObjectByType<RootLifetimeScope>(), Is.SameAs(root), "ルート LifetimeScope が切り替えの前と別のインスタンスになっている");
        }

        /// <summary>Title から Field へ切り替えると、Field の LifetimeScope の親はルート LifetimeScope になる。</summary>
        [Test]
        public async Task LoadAsync_TitleToField_ParentsFieldScopeToRoot()
        {
            RootLifetimeScope root = await LoadFieldFromTitleAsync();

            Assert.That(Object.FindAnyObjectByType<Game.Field.FieldLifetimeScope>().Parent, Is.SameAs(root), "Field の LifetimeScope の親がルート LifetimeScope ではない");
        }

        /// <summary>Title を読み込んでから Field へ切り替える。</summary>
        /// <param name="cancellationToken">読み込みを止めるためのトークン。</param>
        /// <returns>Title を読み込んだときに見つかったルート LifetimeScope。</returns>
        private static async UniTask<RootLifetimeScope> LoadFieldFromTitleAsync(CancellationToken cancellationToken = default)
        {
            await SceneManager.LoadSceneAsync(SceneNames.Title).ToUniTask(cancellationToken: cancellationToken);
            RootLifetimeScope root = Object.FindAnyObjectByType<RootLifetimeScope>();
            Assert.That(root, Is.Not.Null, "ルート LifetimeScope が生成されていない");

            await root.Container.Resolve<SceneLoader>().LoadAsync(SceneNames.Field, cancellationToken);
            return root;
        }
    }
}
