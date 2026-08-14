# Analyzer (OGD020)

Package `Ouse.Godot.DependencyInjection` includes **Ouse.Godot.DependencyInjection.Analyzers**.

## What it checks

If a class uses:

- `[ServiceHost]`, or
- `[Inject]` properties, or
- `[AutoNode]` properties

…it must override `_Notification` and call `NotifyDi` (on this type or a base type).

Missing forward → diagnostic **OGD020** (Error).

## Code fix

In Visual Studio / Rider, use **Quick Actions** → *Add `_Notification => NotifyDi(what)`*.

The fix adds:

```csharp
public override void _Notification(int what) => this.NotifyDi(what);
```

and ensures `using Ouse.Godot.DependencyInjection;` plus `partial` if needed.

## Why an error, not a warning?

Without `NotifyDi`, hosts never build and inject/AutoNode never run — silent runtime failure. Failing at compile/analyze time matches Chickensoft.AutoInject.Analyzers.
