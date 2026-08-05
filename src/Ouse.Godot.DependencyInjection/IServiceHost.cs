namespace Ouse.Godot.DependencyInjection;

/// <summary>
/// Holds an <see cref="IServiceProvider"/> for a DI boundary (global, level, character, etc.).
/// </summary>
public interface IServiceHost
{
    /// <summary>
    /// Whether <see cref="Services"/> has been built for the current lifetime.
    /// </summary>
    bool IsBuilt { get; }

    /// <summary>
    /// Services for this host. May be a <see cref="CascadingServiceProvider"/> that falls back to a parent.
    /// </summary>
    IServiceProvider Services { get; }
}
