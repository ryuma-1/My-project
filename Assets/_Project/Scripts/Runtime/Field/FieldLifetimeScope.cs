using VContainer;
using VContainer.Unity;

namespace Game.Field
{
    /// <summary>Field シーンのスコープ。<see cref="FieldFlow"/> を動かす。</summary>
    public sealed class FieldLifetimeScope : LifetimeScope
    {
        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponentInHierarchy<ProtagonistMovement>();
            builder.RegisterEntryPoint<FieldFlow>();
        }
    }
}
