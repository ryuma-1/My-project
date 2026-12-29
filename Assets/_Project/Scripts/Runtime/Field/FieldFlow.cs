using Cysharp.Threading.Tasks;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace Game.Field
{
    /// <summary>フィールドの操作: Move で主人公を歩かせ、Cancel で Title へ戻る（仮）。</summary>
    public sealed class FieldFlow : ITickable
    {
        private readonly SceneLoader _sceneLoader;
        private readonly ProtagonistMovement _protagonist;
        private readonly InputAction _move;
        private readonly InputAction _cancel;

        /// <summary>VContainer が依存を渡して生成する。</summary>
        /// <param name="sceneLoader">Title へ戻るのに使う。</param>
        /// <param name="protagonist">歩かせる主人公。</param>
        /// <param name="actions">Move と Cancel のアクションを取り出す入力アセット。</param>
        public FieldFlow(SceneLoader sceneLoader, ProtagonistMovement protagonist, InputActionAsset actions)
        {
            _sceneLoader = sceneLoader;
            _protagonist = protagonist;
            _move = actions.FindAction("Player/Move", throwIfNotFound: true);
            _cancel = actions.FindAction("Player/Cancel", throwIfNotFound: true);
        }

        /// <inheritdoc/>
        public void Tick()
        {
            _protagonist.Move(_move.ReadValue<Vector2>());

            if (_cancel.WasPressedThisFrame())
            {
                _sceneLoader.LoadAsync(SceneNames.Title).Forget(Debug.LogException);
            }
        }
    }
}
