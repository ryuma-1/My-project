using Cysharp.Threading.Tasks;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace Game.Field
{
    /// <summary>仮のフィールド: Cancel で Title へ戻る。</summary>
    public sealed class FieldFlow : ITickable
    {
        private readonly SceneLoader _sceneLoader;
        private readonly InputAction _cancel;

        public FieldFlow(SceneLoader sceneLoader, InputActionAsset actions)
        {
            _sceneLoader = sceneLoader;
            _cancel = actions.FindAction("Player/Cancel", throwIfNotFound: true);
        }

        /// <inheritdoc/>
        public void Tick()
        {
            if (_cancel.WasPressedThisFrame())
            {
                _sceneLoader.LoadAsync(SceneNames.Title).Forget(Debug.LogException);
            }
        }
    }
}
