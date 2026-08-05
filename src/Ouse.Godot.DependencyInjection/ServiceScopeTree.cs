using Microsoft.Extensions.DependencyInjection;

namespace Ouse.Godot.DependencyInjection;

/// <summary>
/// Pure C# cascading service scope tree for unit tests and non-Godot hosts.
/// </summary>
public sealed class ServiceScopeTree : IServiceHost, IDisposable
{
    private readonly ServiceProvider _owned;
    private bool _disposed;

    private ServiceScopeTree(ServiceProvider owned, IServiceProvider services, ServiceScopeTree? parent)
    {
        _owned = owned;
        Services = services;
        Parent = parent;
    }

    public IServiceProvider Services { get; }

    /// <inheritdoc />
    public bool IsBuilt => !_disposed;

    public ServiceScopeTree? Parent { get; }

    public static ServiceScopeTree CreateRoot(Action<IServiceCollection> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);

        var collection = new ServiceCollection();
        configure(collection);
        var owned = collection.BuildServiceProvider();
        return new ServiceScopeTree(owned, owned, parent: null);
    }

    public ServiceScopeTree CreateChild(Action<IServiceCollection> configure)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        ArgumentNullException.ThrowIfNull(configure);

        var collection = new ServiceCollection();
        configure(collection);
        var owned = collection.BuildServiceProvider();
        var cascading = new CascadingServiceProvider(owned, Services);
        return new ServiceScopeTree(owned, cascading, parent: this);
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _owned.Dispose();
    }
}
