using System.Reflection;
using Godot;
using Microsoft.Extensions.DependencyInjection;

namespace Ouse.Godot.DependencyInjection;

/// <summary>
/// Resolves services from the nearest ancestor <see cref="IServiceHost"/> (or Autoload host under <c>/root</c>).
/// </summary>
public static class NodeServiceExtensions
{
    /// <summary>
    /// Returns the cascading <see cref="IServiceProvider"/> for <paramref name="node"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">
    /// Thrown when no host is found, or the host has not built its provider yet.
    /// </exception>
    public static IServiceProvider GetServiceProvider(this Node node)
    {
        ArgumentNullException.ThrowIfNull(node);

        var host = FindServiceHost(node);
        if (host is null)
        {
            throw new InvalidOperationException(
                $"No {nameof(IServiceHost)} found for node '{DescribeNode(node)}'. " +
                "Add [ServiceHost] to an ancestor (level/character boundary), " +
                "or register a global Autoload with [ServiceHost(InheritParent = false)].");
        }

        if (!host.IsBuilt)
        {
            throw new InvalidOperationException(
                $"Service host '{DescribeHost(host)}' has not built its provider yet " +
                $"(dependent node: '{DescribeNode(node)}'). " +
                "Hosts build on NotificationEnterTree via NotifyDi; ensure the host is in the tree before GetService/Ready injection.");
        }

        return host.Services;
    }

    public static T GetRequiredService<T>(this Node node) where T : notnull
        => node.GetServiceProvider().GetRequiredService<T>();

    public static object GetRequiredService(this Node node, Type serviceType)
        => node.GetServiceProvider().GetRequiredService(serviceType);

    public static T? GetService<T>(this Node node)
        => node.GetServiceProvider().GetService<T>();

    public static object? GetService(this Node node, Type serviceType)
        => node.GetServiceProvider().GetService(serviceType);

    /// <summary>
    /// Finds the nearest host: self, then ancestors, then Autoload hosts under the scene tree root.
    /// </summary>
    public static IServiceHost? FindServiceHost(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);

        for (Node? current = node; current is not null; current = current.GetParent())
        {
            if (current is IServiceHost host)
                return host;
        }

        return FindAutoloadServiceHost(node);
    }

    /// <summary>
    /// Finds the nearest ancestor host (not including <paramref name="node"/> itself), then Autoload hosts.
    /// </summary>
    public static IServiceHost? FindParentServiceHost(Node node)
    {
        ArgumentNullException.ThrowIfNull(node);

        for (var current = node.GetParent(); current is not null; current = current.GetParent())
        {
            if (current is IServiceHost host)
                return host;
        }

        return FindAutoloadServiceHost(node);
    }

    private static IServiceHost? FindAutoloadServiceHost(Node node)
    {
        var root = node.GetTree()?.Root;
        if (root is null)
            return null;

        foreach (var child in root.GetChildren())
        {
            if (child is not IServiceHost host)
                continue;

            // Skip the current scene branch (main scene is a sibling of Autoloads under /root).
            if (child == node || child.IsAncestorOf(node))
                continue;

            return host;
        }

        return null;
    }

    internal static string DescribeHost(IServiceHost host)
        => host is Node n ? DescribeNode(n) : host.GetType().FullName ?? host.GetType().Name;

    internal static string DescribeNode(Node node)
    {
        try
        {
            return node.IsInsideTree() ? node.GetPath().ToString() : $"{node.Name} (not in tree)";
        }
        catch
        {
            return node.Name;
        }
    }
}

/// <summary>
/// Injects <see cref="InjectAttribute"/> properties. Uses the source generator when available; otherwise reflection.
/// </summary>
public static class NodeInjectionExtensions
{
    /// <summary>
    /// Assigns all <see cref="InjectAttribute"/> properties on <paramref name="node"/>.
    /// Source-generated types implement <see cref="ISourceGeneratedInjectable"/> and take this path without reflection.
    /// </summary>
    public static void InjectServices(this Node node)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (node is ISourceGeneratedInjectable generated)
        {
            generated.InjectServices();
            return;
        }

        InjectServicesByReflection(node);
    }

    /// <summary>
    /// Reflection fallback used when no source-generated stub is present.
    /// </summary>
    public static void InjectServicesByReflection(this Node node)
    {
        ArgumentNullException.ThrowIfNull(node);

        var provider = node.GetServiceProvider();
        var type = node.GetType();

        foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (!property.IsDefined(typeof(InjectAttribute), inherit: true))
                continue;

            var setter = property.GetSetMethod(nonPublic: true)
                ?? throw new InvalidOperationException(
                    $"Injected property '{type.Name}.{property.Name}' on '{NodeServiceExtensions.DescribeNode(node)}' must have a setter.");

            var service = provider.GetRequiredService(property.PropertyType);
            setter.Invoke(node, [service]);
        }
    }
}
