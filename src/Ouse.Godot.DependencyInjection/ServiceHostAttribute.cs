namespace Ouse.Godot.DependencyInjection;

/// <summary>
/// Marks a Godot <c>Node</c> as an MSDI service host boundary (Chickensoft Provider analogue).
/// Requires <c>partial</c>, a <c>ConfigureServices(IServiceCollection)</c> method,
/// and <c>public override void _Notification(int what) =&gt; this.NotifyDi(what);</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class ServiceHostAttribute : Attribute
{
    /// <summary>
    /// When true (default), unresolved services fall back to the nearest parent / Autoload host.
    /// Set false on the global Autoload root.
    /// </summary>
    public bool InheritParent { get; set; } = true;
}
