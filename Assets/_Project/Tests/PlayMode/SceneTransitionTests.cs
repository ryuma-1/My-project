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
        // UnityTest は IEnumerator を要求するため、UniTask.ToCoroutine で async の本体を包む。
        [UnityTest]
        public IEnumerator TitleからFieldへ切り替えてもルートスコープは残る() => UniTask.ToCoroutine(async () =>
        {
            await SceneManager.LoadSceneAsync(SceneNames.Title).ToUniTask();
            RootLifetimeScope root = Object.FindAnyObjectByType<RootLifetimeScope>();
            Assert.That(root, Is.Not.Null, "ルート LifetimeScope が生成されていない");

            await root.Container.Resolve<SceneLoader>().LoadAsync(SceneNames.Field);

            Assert.That(SceneManager.GetActiveScene().name, Is.EqualTo(SceneNames.Field));
            Assert.That(Object.FindAnyObjectByType<RootLifetimeScope>(), Is.SameAs(root));
            Assert.That(Object.FindAnyObjectByType<Game.Field.FieldLifetimeScope>().Parent, Is.SameAs(root));
        });
    }
}
