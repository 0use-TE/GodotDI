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
                // AutoNode first (scene refs), then [Inject] + OnInjected.
                if (node is IDiAutoNode autoNode)
                    autoNode.ConnectNodes();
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

/// <summary>
/// Resolves scene-tree children for <see cref="AutoNodeAttribute"/>.
/// </summary>
public static class AutoNodeRuntime
{
    /// <summary>
    /// Gets a typed child/descendant by path, or by unique name <c>%name</c> when <paramref name="path"/> has no slash.
    /// </summary>
    public static T GetRequiredNode<T>(Node host, string path) where T : class
    {
        ArgumentNullException.ThrowIfNull(host);
        ArgumentNullException.ThrowIfNull(path);

        if (path.Length == 0)
            throw new ArgumentException("Node path must not be empty.", nameof(path));

        var found = host.GetNodeOrNull(path);
        if (found is T typed)
            return typed;

        // Property-name style: also try unique node name.
        if (!path.StartsWith('%') && path.IndexOf('/') < 0)
        {
            found = host.GetNodeOrNull("%" + path);
            if (found is T uniqueTyped)
                return uniqueTyped;
        }

        var actual = found is null
            ? "missing"
            : $"found {found.GetType().FullName} at '{found.GetPath()}'";

        throw new InvalidOperationException(
            $"AutoNode: could not bind {typeof(T).Name} on '{NodeServiceExtensions.DescribeNode(host)}' " +
            $"via path '{path}' ({actual}).");
    }
}
