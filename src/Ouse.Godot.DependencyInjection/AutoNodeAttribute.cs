namespace Ouse.Godot.DependencyInjection;

/// <summary>
/// Binds a property to a child (or descendant path) node — Chickensoft AutoConnect / <c>[Node]</c> analogue.
/// </summary>
/// <remarks>
/// <para>
/// With no path: uses the property name as a <c>NodePath</c>, then tries unique-name <c>%Name</c>.
/// </para>
/// <para>
/// With a path: <c>GetNode</c> under this node (e.g. <c>"Weapon"</c>, <c>"Player/Weapon"</c>, <c>"%Weapon"</c>).
/// </para>
/// Requires <c>partial</c> and <c>_Notification</c> → <c>NotifyDi</c>. Binding runs on Ready, before <c>[Inject]</c>.
/// </remarks>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class AutoNodeAttribute : Attribute
{
    /// <summary>
    /// Node path relative to this node. When null or empty, the property name is used.
    /// </summary>
    public string? Path { get; }

    public AutoNodeAttribute()
    {
    }

    public AutoNodeAttribute(string path)
    {
        Path = path;
    }
}
