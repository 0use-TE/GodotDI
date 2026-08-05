# Ouse.Godot.DependencyInjection

Scene-tree cascading DI for Godot 4 (.NET), built on `Microsoft.Extensions.DependencyInjection`.

API style mirrors [Chickensoft.AutoInject](https://github.com/chickensoft-games/AutoInject) (attributes + `_Notification`), but the container is MSDI with cascading `IServiceProvider` scopes.

```bash
dotnet add package Ouse.Godot.DependencyInjection
```

When referencing the project directly (not NuGet), also add the generator as an analyzer:

```xml
<ProjectReference Include="...\Ouse.Godot.DependencyInjection.csproj" />
<ProjectReference Include="...\Ouse.Godot.DependencyInjection.Generators.csproj"
                  OutputItemType="Analyzer"
                  ReferenceOutputAssembly="false" />
```

## Usage

Every participating node must forward notifications (same requirement as AutoInject):

```csharp
public override void _Notification(int what) => this.NotifyDi(what);
```

### Service host (Provider)

```csharp
[ServiceHost(InheritParent = false)] // Autoload root
public partial class GameServices : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IAudio, GodotAudioService>();
    }
}

[ServiceHost] // cascades to parent / Autoload by default
public partial class LevelRoot : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ILevelConfig>(new LevelConfig { LevelName = "Demo" });
    }
}
```

### Inject (Dependent)

```csharp
public partial class Spawner : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    [Inject] public ILevelConfig Config { get; private set; } = null!;
    [Inject] public IAudio Audio { get; private set; } = null!;

    private void OnInjected()
    {
        Audio.Play("spawn");
    }
}
```

| Chickensoft | This library |
|---|---|
| Provider + `Provide()` | `[ServiceHost]` + `ConfigureServices` |
| `[Dependency]` + `DependOn<T>()` | `[Inject]` properties |
| `Notify` / `OnResolved` | `NotifyDi` / `OnInjected` |

No `Node` subclasses are shipped in the package DLL — hosts and inject stubs are source-generated into your game assembly (required for Godot C# hot-reload).

Hot reload: after changing `ConfigureServices` registrations, restart the editor/game so hosts rebuild.
