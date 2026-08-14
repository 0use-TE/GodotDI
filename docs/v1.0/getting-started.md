# Getting Started

## Install

```bash
dotnet add package Ouse.Godot.DependencyInjection --version 1.0.0
```

NuGet packages the runtime library plus **source generators** and **analyzers** automatically.

### Project reference (this repo)

```xml
<ProjectReference Include="...\Ouse.Godot.DependencyInjection.csproj" />
<ProjectReference Include="...\Ouse.Godot.DependencyInjection.Generators.csproj"
                  OutputItemType="Analyzer"
                  ReferenceOutputAssembly="false" />
<ProjectReference Include="...\Ouse.Godot.DependencyInjection.Analyzers.csproj"
                  OutputItemType="Analyzer"
                  ReferenceOutputAssembly="false" />
```

## Required notification forward

Every node that uses `[ServiceHost]`, `[Inject]`, or `[AutoNode]` must forward Godot notifications:

```csharp
public override void _Notification(int what) => this.NotifyDi(what);
```

If you forget, analyzer **OGD020** errors and offers a code fix (same idea as Chickensoft.AutoInject.Analyzers).

## Minimal Autoload host

```csharp
using Godot;
using Microsoft.Extensions.DependencyInjection;
using Ouse.Godot.DependencyInjection;

[ServiceHost(InheritParent = false)]
public partial class GameServices : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IAudio, GodotAudioService>();
    }
}
```

Register `GameServices` as an Autoload in Project Settings.

## Level host + inject

```csharp
[ServiceHost]
public partial class LevelRoot : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ILevelConfig>(new LevelConfig { LevelName = "Demo" });
    }
}

public partial class Spawner : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    [Inject] public ILevelConfig Config { get; private set; } = null!;
    [Inject] public IAudio Audio { get; private set; } = null!;

    private void OnInjected()
    {
        Audio.Play("spawn");
        GD.Print(Config.LevelName);
    }
}
```

## Sample project

See the `example/` folder in the repository for a full Autoload → Level → Player → Weapon cascade, including `[AutoNode]`.

## Further Reading

> **How it works:** [Architecture](architecture.md)
