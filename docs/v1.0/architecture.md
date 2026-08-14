# Architecture

Implementation details for **v1.0**. Tutorials stay short; link here from “Further Reading”.

## Design goals

1. **MSDI as the container** — familiar `IServiceCollection` / `IServiceProvider` / lifetimes
2. **Scene-tree scopes** — Autoload / Level / Character as nested hosts with cascade
3. **Chickensoft-like surface** — attributes + `_Notification`, no library `Node` subclasses
4. **Hot-reload safe** — generated stubs compile into the **game** assembly

## Lifecycle: `NotifyDi`

```csharp
public override void _Notification(int what) => this.NotifyDi(what);
```

| Notification | Action |
|--------------|--------|
| EnterTree | `IDiHost.OnEnterTree` → build `ServiceProvider` |
| ExitTree | `IDiHost.OnExitTree` → dispose owned provider |
| Ready | `IDiAutoNode.ConnectNodes` then `IDiInjectable.OnReady` (inject + optional `OnInjected`) |

Order on Ready matters: **AutoNode first**, then **Inject**, so injected services can use bound nodes if needed.

## ServiceHost generation

Classes marked `[ServiceHost]` must be `partial` and declare:

```csharp
private void ConfigureServices(IServiceCollection services) { ... }
```

The generator emits:

- `IServiceHost` (`IsBuilt`, `Services`)
- `IDiHost` enter/exit hooks
- Call into `ServiceHostRuntime.Build(this, inheritParent, ConfigureServices)`

`InheritParent` (attribute named arg, default `true`) wraps the local provider in `CascadingServiceProvider` that falls back to the nearest parent / Autoload host.

## Cascading resolution

`NodeServiceExtensions.FindServiceHost` walks **self → ancestors → Autoload siblings under `/root`**.

`GetRequiredService<T>(this Node)` uses that host’s (possibly cascading) `IServiceProvider`.

`CascadingServiceProvider` resolves local first, then parent. It does **not** merge `IEnumerable<T>` across layers (MS.DI empty enumerables stay local).

## Inject generation

Properties with `[Inject]` generate `ISourceGeneratedInjectable.InjectServices()` (no reflection) and `IDiInjectable.OnReady`. If an instance method `OnInjected()` exists, it is called after assignment.

Reflection fallback remains in `NodeInjectionExtensions` for types without a generated stub.

## AutoNode generation

`[AutoNode]` / `[AutoNode("Path")]` generate `IDiAutoNode.ConnectNodes()`, calling `AutoNodeRuntime.GetRequiredNode<T>`. Path defaults to the property name; unique names `%Name` are tried when the path has no `/`.

## Analyzers

`Ouse.Godot.DependencyInjection.Analyzers` reports **OGD020** when a type uses DI attributes but does not forward `_Notification` → `NotifyDi`. A code fix inserts the standard one-liner.

Generators and analyzers are separate assemblies (Roslyn RS1038): generators must not reference Workspaces.

## Inheritance notes

- Put `[ServiceHost]` + `ConfigureServices` on a `BaseCharacter`; scene script `Player : BaseCharacter` is still an `IServiceHost` instance — child nodes can resolve from it.
- `[Inject]` properties on a base class are usable from derived classes if visibility allows (`protected` / `public`).
- Prefer `_Notification` → `NotifyDi` on the base so derived types inherit the forward.

## What is intentionally not in 1.0

- Chickensoft Introspection mixins / blackboard
- Waiting for async “Provide()” readiness (hosts build synchronously on EnterTree)
- Full AOT validation matrix beyond “generators avoid reflection on the hot path”
