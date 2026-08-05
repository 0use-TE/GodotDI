using Godot;
using Microsoft.Extensions.DependencyInjection;

namespace Ouse.Godot.DependencyInjection;

/// <summary>
/// Chickensoft-style notification dispatch: call from <c>_Notification</c> as
/// <c>public override void _Notification(int what) =&gt; this.NotifyDi(what);</c>.
/// </summary>
public static class DiNotificationExtensions
{
    public static void NotifyDi(this Node node, int what)
    {
        ArgumentNullException.ThrowIfNull(node);

        switch (what)
        {
            case (int)Node.NotificationEnterTree:
                if (node is IDiHost hostEnter)
                    hostEnter.OnEnterTree();
                break;

            case (int)Node.NotificationExitTree:
                if (node is IDiHost hostExit)
                    hostExit.OnExitTree();
                break;

            case (int)Node.NotificationReady:
                if (node is IDiInjectable injectable)
                    injectable.OnReady();
                break;
        }
    }
}

/// <summary>
/// Shared build/dispose helpers used by source-generated <see cref="ServiceHostAttribute"/> stubs.
/// </summary>
public static class ServiceHostRuntime
{
    public static readonly IServiceProvider Unbuilt = UnbuiltServiceProvider.Instance;

    public static (ServiceProvider Owned, IServiceProvider Services) Build(
        Node hostNode,
        bool inheritParent,
        Action<IServiceCollection> configure)
    {
        ArgumentNullException.ThrowIfNull(hostNode);
        ArgumentNullException.ThrowIfNull(configure);

        var collection = new ServiceCollection();
        configure(collection);
        var owned = collection.BuildServiceProvider();

        if (!inheritParent)
            return (owned, owned);

        var parent = NodeServiceExtensions.FindParentServiceHost(hostNode);
        IServiceProvider services = parent is not null
            ? new CascadingServiceProvider(owned, parent.Services)
            : owned;

        return (owned, services);
    }

    private sealed class UnbuiltServiceProvider : IServiceProvider
    {
        public static readonly UnbuiltServiceProvider Instance = new();

        public object? GetService(Type serviceType) => null;
    }
}
