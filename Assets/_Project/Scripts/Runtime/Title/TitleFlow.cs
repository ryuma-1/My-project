using Cysharp.Threading.Tasks;
using Game.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using VContainer.Unity;

namespace Game.Title
{
    /// <summary>仮のタイトル画面: Interact で Field へ進む。</summary>
    public sealed class TitleFlow : ITickable
    {
        private readonly SceneLoader _sceneLoader;
        private readonly InputAction _interact;

        public TitleFlow(SceneLoader sceneLoader, InputActionAsset actions)
        {
            _sceneLoader = sceneLoader;
            _interact = actions.FindAction("Player/Interact", throwIfNotFound: true);
        }

        /// <inheritdoc/>
        public void Tick()
        {
            if (_interact.WasPressedThisFrame())
            {
                _sceneLoader.LoadAsync(SceneNames.Field).Forget(Debug.LogException);
            }
        }
    }
}
