# Ouse.Godot.DependencyInjection

Scene-tree cascading DI for Godot 4 (.NET), built on `Microsoft.Extensions.DependencyInjection`.

API style mirrors [Chickensoft.AutoInject](https://github.com/chickensoft-games/AutoInject) (attributes + `_Notification`), but the container is MSDI with cascading `IServiceProvider` scopes.

```bash
dotnet add package Ouse.Godot.DependencyInjection --version 1.0.0
```

Full docs: build with DocFX (`docfx docfx.json`) or read `docs/v1.0/` in the repo.

When referencing the project directly (not NuGet), also add the generator and analyzer:

```xml
<ProjectReference Include="...\Ouse.Godot.DependencyInjection.csproj" />
<ProjectReference Include="...\Ouse.Godot.DependencyInjection.Generators.csproj"
                  OutputItemType="Analyzer"
                  ReferenceOutputAssembly="false" />
<ProjectReference Include="...\Ouse.Godot.DependencyInjection.Analyzers.csproj"
                  OutputItemType="Analyzer"
                  ReferenceOutputAssembly="false" />
```

## Usage

Every participating node must forward notifications (same requirement as AutoInject):

```csharp
public override void _Notification(int what) => this.NotifyDi(what);
```

The analyzer **OGD020** errors if this line is missing; Visual Studio / Rider can apply the code fix “Add _Notification => NotifyDi(what)”.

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

### AutoNode (scene child binding)

Chickensoft AutoConnect / `[Node]` analogue — bind properties to child nodes by name or path (Ready, before `[Inject]`):

```csharp
[AutoNode]              // child named "Spawner", or unique name %Spawner
public Spawner Spawner { get; private set; } = null!;

[AutoNode("Player")]    // explicit path
public Player Player { get; private set; } = null!;

[AutoNode("Player/Weapon")]
public Weapon Weapon { get; private set; } = null!;
```

| Chickensoft | This library |
|---|---|
| Provider + `Provide()` | `[ServiceHost]` + `ConfigureServices` |
| `[Dependency]` + `DependOn<T>()` | `[Inject]` properties |
| `[Node]` / AutoConnect | `[AutoNode]` |
| `Notify` / `OnResolved` | `NotifyDi` / `OnInjected` |

No `Node` subclasses are shipped in the package DLL — stubs are source-generated into your game assembly (required for Godot C# hot-reload).

Hot reload: after changing `ConfigureServices` registrations, restart the editor/game so hosts rebuild.
