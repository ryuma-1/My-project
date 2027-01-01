using UnityEngine;
using UnityEngine.Tilemaps;
using VContainer;
using VContainer.Unity;

namespace Game.Field
{
    /// <summary>Field シーンのスコープ。<see cref="FieldFlow"/> を動かし、カメラを生成する。</summary>
    public sealed class FieldLifetimeScope : LifetimeScope
    {
        [SerializeField, Tooltip("生成するカメラのプレハブ。")]
        private CameraFollow _cameraPrefab = null!;

        [SerializeField, Tooltip("地面のタイルマップ。カメラが映してよい範囲になる。画面（横20マス、縦11.25マス）以上の広さにする。")]
        private Tilemap _ground = null!;

        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponentInHierarchy<ProtagonistMovement>();
            builder.RegisterEntryPoint<FieldFlow>();

            builder.RegisterComponentInNewPrefab(_cameraPrefab, Lifetime.Scoped).WithParameter(_ground);
            // カメラを受け取るクラスがなく、登録だけでは生成されないので、ここで生成させる
            builder.RegisterBuildCallback(container => container.Resolve<CameraFollow>());
        }
    }
}
