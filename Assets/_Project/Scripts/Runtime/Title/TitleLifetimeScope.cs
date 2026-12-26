using VContainer;
using VContainer.Unity;

namespace Game.Title
{
    /// <summary>Title シーンのスコープ。<see cref="TitleFlow"/> を動かす。</summary>
    public sealed class TitleLifetimeScope : LifetimeScope
    {
        /// <inheritdoc/>
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<TitleFlow>();
        }
    }
}
