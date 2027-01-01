using System.Threading;
using System.Threading.Tasks;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Field;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

namespace Game.Tests.Field
{
    public sealed class ProtagonistMovementTests
    {
        private Gamepad? _gamepad;

        [TearDown]
        public void RemoveGamepad()
        {
            if (_gamepad != null) InputSystem.RemoveDevice(_gamepad);
            _gamepad = null;
        }

        /// <summary>スティックを右に倒すと、主人公は右へ歩き、上下にはずれない。</summary>
        [Test]
        public async Task Move_StickRight_WalksRight()
        {
            ProtagonistMovement protagonist = await LoadFieldAsync();
            Vector2 start = protagonist.transform.position;

            await HoldStickAsync(Vector2.right, 0.5f);

            Vector2 moved = (Vector2)protagonist.transform.position - start;
            Assert.That(moved.x, Is.GreaterThan(1f), "右へ歩いていない");
            Assert.That(moved.y, Is.EqualTo(0f).Within(0.01f), "上下にずれた");
        }

        /// <summary>歩いている途中でスティックを離すと、主人公はその場で止まる。</summary>
        [Test]
        public async Task Move_StickReleased_Stops()
        {
            ProtagonistMovement protagonist = await LoadFieldAsync();
            await HoldStickAsync(Vector2.right, 0.2f);

            await HoldStickAsync(Vector2.zero, 0.1f);
            Vector2 stopped = protagonist.transform.position;
            await HoldStickAsync(Vector2.zero, 0.2f);

            Assert.That((Vector2)protagonist.transform.position, Is.EqualTo(stopped));
        }

        /// <summary>斜めに歩く速さは、まっすぐ歩く速さと同じになる。</summary>
        [Test]
        public async Task Move_StickDiagonal_WalksAtSameSpeedAsStraight()
        {
            ProtagonistMovement protagonist = await LoadFieldAsync();
            Rigidbody2D body = protagonist.GetComponent<Rigidbody2D>();
            await HoldStickAsync(Vector2.right, 0.1f);
            float straight = body.linearVelocity.magnitude;

            await HoldStickAsync(Vector2.one, 0.1f);

            Assert.That(straight, Is.GreaterThan(0f), "まっすぐ歩いていないので、速さを比べられない");
            Assert.That(body.linearVelocity.magnitude, Is.EqualTo(straight).Within(0.01f), "斜めの速さが、まっすぐの速さと違う");
        }

        /// <summary>マップの左端の壁（x は 0 から 1）に向かって歩き続けると、体の左端が壁に触れた所で止まる。</summary>
        [Test]
        public async Task Move_TowardWall_StopsAtWall()
        {
            ProtagonistMovement protagonist = await LoadFieldAsync();
            protagonist.transform.position = new Vector2(2.5f, 10f);

            await HoldStickAsync(Vector2.left, 0.8f);

            // 当たり判定の幅は 0.75 マスなので、中心は壁の右端から 0.375 マス離れる
            Assert.That(protagonist.transform.position.x, Is.EqualTo(1.375f).Within(0.05f));
        }

        /// <summary>壁に向かって斜めに歩くと、壁に引っかからず、壁に沿う向きの速さを保って滑る。</summary>
        [Test]
        public async Task Move_DiagonallyIntoWall_SlidesAlongWall()
        {
            ProtagonistMovement protagonist = await LoadFieldAsync();
            protagonist.transform.position = new Vector2(1.4f, 5f);
            await HoldStickAsync(Vector2.left, 0.1f);

            await HoldStickAsync(new Vector2(-1f, 1f), 0.5f);

            // 速さ 4 の斜め 45 度は縦に約 2.83 マス毎秒なので、0.5 秒で約 1.41 マス進む
            Assert.That(protagonist.transform.position.y - 5f, Is.GreaterThan(1.2f));
        }

        /// <summary>Field を読み込み、入力に使うゲームパッドをつなぐ。</summary>
        /// <param name="cancellationToken">読み込みを止めるためのトークン。</param>
        /// <returns>Field にいる主人公。</returns>
        private async UniTask<ProtagonistMovement> LoadFieldAsync(CancellationToken cancellationToken = default)
        {
            await SceneManager.LoadSceneAsync(SceneNames.Field).ToUniTask(cancellationToken: cancellationToken);
            // エディタにフォーカスがなくても入力が届くよう、キーボードではなくゲームパッドを使う
            _gamepad = InputSystem.AddDevice<Gamepad>();
            return Object.FindAnyObjectByType<ProtagonistMovement>();
        }

        private async UniTask HoldStickAsync(Vector2 stick, float seconds, CancellationToken cancellationToken = default)
        {
            InputSystem.QueueStateEvent(_gamepad, new GamepadState { leftStick = stick });
            await UniTask.WaitForSeconds(seconds, cancellationToken: cancellationToken);
        }
    }
}
