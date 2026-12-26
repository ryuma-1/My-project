using System.Collections;
using Cysharp.Threading.Tasks;
using Game.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;
using VContainer.Unity;

namespace Game.Tests
{
    public sealed class SceneTransitionTests
    {
        private RootLifetimeScope _root;

        // UnitySetUp は IEnumerator を要求するため、UniTask.ToCoroutine で async の本体を包む。
        [UnitySetUp]
        public IEnumerator SetUp() => UniTask.ToCoroutine(async () =>
        {
            await SceneManager.LoadSceneAsync(SceneNames.Title).ToUniTask();
            _root = Object.FindAnyObjectByType<RootLifetimeScope>();
            Assert.That(_root, Is.Not.Null, "ルート LifetimeScope が生成されていない");

            await _root.Container.Resolve<SceneLoader>().LoadAsync(SceneNames.Field);
        });

        /// <summary>Title から Field へ切り替えると、Field がアクティブなシーンになる。</summary>
        [Test]
        public void LoadAsync_TitleToField_ActivatesField()
        {
            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.Field));
        }

        /// <summary>Title から Field へ切り替えた後も、ルート LifetimeScope が同じインスタンスのまま残る。</summary>
        [Test]
        public void LoadAsync_TitleToField_KeepsRootScope()
        {
            Assert.That(Object.FindAnyObjectByType<RootLifetimeScope>(), Is.SameAs(_root), "ルート LifetimeScope が切り替えの前と別のインスタンスになっている");
        }

        /// <summary>Title から Field へ切り替えると、Field の LifetimeScope の親はルート LifetimeScope になる。</summary>
        [Test]
        public void LoadAsync_TitleToField_ParentsFieldScopeToRoot()
        {
            Assert.That(Object.FindAnyObjectByType<Game.Field.FieldLifetimeScope>().Parent, Is.SameAs(_root), "Field の LifetimeScope の親がルート LifetimeScope ではない");
        }
    }
}
