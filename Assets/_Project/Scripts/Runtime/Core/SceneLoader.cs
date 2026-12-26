using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace Game.Core
{
    /// <summary>シーンを丸ごと入れ替える。シーンをまたいで残すものはルート LifetimeScope に置く。</summary>
    public sealed class SceneLoader
    {
        private bool _isLoading;

        /// <summary>指定したシーンを読み込み、今のシーンと入れ替える。読み込み中に呼ばれたときは何もしないで戻る。</summary>
        /// <param name="sceneName">読み込むシーンの名前。<see cref="SceneNames"/> の定数を渡す。</param>
        /// <param name="cancellationToken">読み込みを待つのをやめるためのトークン。</param>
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
