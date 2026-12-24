using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    /// <summary>シーンを丸ごと入れ替える。シーンをまたいで残すものはルート LifetimeScope に置く。</summary>
    public sealed class SceneLoader
    {
        private bool _isLoading;

        public async UniTask LoadAsync(string sceneName, CancellationToken cancellationToken = default)
        {
            if (_isLoading) return;

            _isLoading = true;
            try
            {
                await SceneManager.LoadSceneAsync(sceneName).ToUniTask(cancellationToken: cancellationToken);
            }
            finally
            {
                _isLoading = false;
            }
        }
    }
}
