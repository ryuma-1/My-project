using UnityEngine.InputSystem;
using VContainer;
using VContainer.Unity;

namespace Game.Core
{
    /// <summary>起動時に生成され、シーンを切り替えても破棄されないスコープ。</summary>
    public sealed class RootLifetimeScope : LifetimeScope
    {
        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<SceneLoader>(Lifetime.Singleton);
            builder.RegisterInstance(InputSystem.actions);
        }
    }
}
