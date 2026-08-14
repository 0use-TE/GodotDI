namespace Ouse.Godot.DependencyInjection;

/// <summary>
/// Source-generated lifecycle hooks for <see cref="ServiceHostAttribute"/> nodes.
/// Dispatched by <see cref="DiNotificationExtensions.NotifyDi"/>.
/// </summary>
public interface IDiHost
{
    void OnEnterTree();

    void OnExitTree();
}

/// <summary>
/// Source-generated child-node binding for <see cref="AutoNodeAttribute"/> properties.
/// Runs on Ready before <see cref="IDiInjectable"/>.
/// </summary>
public interface IDiAutoNode
{
    void ConnectNodes();
}

/// <summary>
/// Source-generated lifecycle hooks for nodes with <see cref="InjectAttribute"/> properties.
/// Dispatched by <see cref="DiNotificationExtensions.NotifyDi"/> on Ready.
/// </summary>
public interface IDiInjectable
{
    void OnReady();
}
