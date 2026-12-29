using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Field;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Tests.Field
{
    /// <summary>Field のマップ（左下が (0, 0)、右上が (32, 20)）で、カメラの映す範囲を確かめる。</summary>
    public sealed class CameraFollowTests
    {
        /// <summary>主人公がマップの端から離れているとき、カメラの中心は主人公に重なる。</summary>
        [Test]
        public async Task LateUpdate_ProtagonistAwayFromEdges_CentersOnProtagonist()
        {
            Camera camera = await LoadFieldWithProtagonistAtAsync(new Vector2(17f, 9f));

            Assert.That(Vector2.Distance(camera.transform.position, new Vector2(17f, 9f)), Is.LessThan(0.01f));
        }

        /// <summary>主人公がマップの左下の隅にいるとき、画面の左下はマップの左下で止まる。</summary>
        [Test]
        public async Task LateUpdate_ProtagonistAtBottomLeft_StopsAtMapEdge()
        {
            Camera camera = await LoadFieldWithProtagonistAtAsync(new Vector2(1.5f, 1.5f));

            Assert.That(Vector2.Distance(camera.ViewportToWorldPoint(Vector3.zero), Vector2.zero), Is.LessThan(0.1f));
        }

        /// <summary>主人公がマップの右上の隅にいるとき、画面の右上はマップの右上で止まる。</summary>
        [Test]
        public async Task LateUpdate_ProtagonistAtTopRight_StopsAtMapEdge()
        {
            Camera camera = await LoadFieldWithProtagonistAtAsync(new Vector2(30.5f, 18.4f));

            Assert.That(Vector2.Distance(camera.ViewportToWorldPoint(Vector3.one), new Vector2(32f, 20f)), Is.LessThan(0.1f));
        }

        private static async UniTask<Camera> LoadFieldWithProtagonistAtAsync(Vector2 position, CancellationToken cancellationToken = default)
        {
            await SceneManager.LoadSceneAsync(SceneNames.Field).ToUniTask(cancellationToken: cancellationToken);
            Object.FindAnyObjectByType<ProtagonistMovement>().transform.position = position;
            await UniTask.WaitForSeconds(0.1f, cancellationToken: cancellationToken);
            return Camera.main;
        }
    }
}
