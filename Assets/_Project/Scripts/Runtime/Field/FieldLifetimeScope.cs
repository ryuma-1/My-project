using VContainer;
using VContainer.Unity;

namespace Game.Field
{
    public sealed class FieldLifetimeScope : LifetimeScope
    {
        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<FieldFlow>();
        }
    }
}
