namespace Ouse.Godot.DependencyInjection;

/// <summary>
/// Marks a property for DI assignment on Ready via <c>NotifyDi</c> / <c>InjectServices()</c>.
/// Prefer <c>partial</c> types so the source generator emits a reflection-free stub and optional <c>OnInjected</c> call.
/// </summary>
[AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class InjectAttribute : Attribute;
