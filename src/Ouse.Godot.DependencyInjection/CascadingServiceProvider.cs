namespace Ouse.Godot.DependencyInjection;

/// <summary>
/// Resolves from a local <see cref="IServiceProvider"/>, then falls back to a parent provider.
/// Does not flatten service collections; <c>IEnumerable&lt;T&gt;</c> is not merged across layers.
/// </summary>
public sealed class CascadingServiceProvider : IServiceProvider
{
    private readonly IServiceProvider _local;
    private readonly IServiceProvider? _parent;

    public CascadingServiceProvider(IServiceProvider local, IServiceProvider? parent = null)
    {
        _local = local ?? throw new ArgumentNullException(nameof(local));
        _parent = parent;
    }

    public object? GetService(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        var local = _local.GetService(serviceType);
        if (local is not null)
            return local;

        // MS.DI returns empty IEnumerable<T> (never null) for unregistered enumerables,
        // so those stay at the nearest layer and are never merged with parents.
        return _parent?.GetService(serviceType);
    }
}
