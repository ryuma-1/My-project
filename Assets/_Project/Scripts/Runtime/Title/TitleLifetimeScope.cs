using VContainer;
using VContainer.Unity;

namespace Game.Title
{
    public sealed class TitleLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<TitleFlow>();
        }
    }
}
