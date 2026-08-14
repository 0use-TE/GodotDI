# Tutorial: ServiceHost

Register services on a node boundary. Descendants resolve through cascading MSDI scopes.

## Autoload root

```csharp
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

`InheritParent = false` stops looking further up (correct for the global Autoload).

## Nested hosts

```csharp
[ServiceHost] // InheritParent = true by default
public partial class LevelRoot : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ILevelConfig>(new LevelConfig { WaveCount = 10 });
    }
}

[ServiceHost]
public partial class Player : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IPlayerState, PlayerState>();
    }
}
```

A child under `Player` can resolve `IPlayerState` (local), `ILevelConfig` (parent host), and `IAudio` (Autoload) via cascade.

## Rules

- Class must be `partial`
- Must define `ConfigureServices(IServiceCollection)`
- Must call `NotifyDi` from `_Notification`
- Host builds on **EnterTree**; dispose on **ExitTree**

## Further Reading

> **How it works:** [Architecture — ServiceHost generation](../architecture.md#servicehost-generation)
