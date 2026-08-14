# Introduction

**Ouse.Godot.DependencyInjection** brings Microsoft.Extensions.DependencyInjection (MSDI) to Godot 4 C# projects, with **scene-tree cascading scopes**.

The public API mirrors [Chickensoft.AutoInject](https://github.com/chickensoft-games/AutoInject) in spirit:

| Chickensoft | This library |
|-------------|--------------|
| Provider + `Provide()` | `[ServiceHost]` + `ConfigureServices` |
| `[Dependency]` + `DependOn<T>()` | `[Inject]` properties |
| `[Node]` / AutoConnect | `[AutoNode]` |
| `Notify` / `OnResolved` | `NotifyDi` / `OnInjected` |

## Why not inherit Node from a NuGet DLL?

Godot C# does **not** officially support `Node` / `GodotObject` subclasses living in external assemblies for hot-reload. This package therefore:

- Ships **no** `Node` base classes in the DLL
- Source-generates host / inject / AutoNode stubs **into your game assembly**

You always inherit `Godot.Node` yourself and opt in with attributes.

## What you get in 1.0.0

- **`[ServiceHost]`** — build an MSDI `ServiceProvider` on enter-tree; dispose on exit-tree; optional parent cascade
- **`[Inject]`** — assign services on Ready (reflection-free via generator)
- **`[AutoNode]`** — bind child nodes by name/path on Ready (before inject)
- **`NotifyDi`** — single notification forward from `_Notification`
- **OGD020 analyzer + code fix** — catch missing `NotifyDi` in the IDE
- **Cascading resolution** — Autoload → Level → Character, like nested DI scopes

## Requirements

- Godot **4.7+** (.NET / Mono build)
- Target framework compatible with the package (`net10.0` for the library; game projects typically `net8.0`+ / `net10.0` with Godot.NET.Sdk)

## Next steps

- [Getting Started](getting-started.md)
- [Architecture](architecture.md)
