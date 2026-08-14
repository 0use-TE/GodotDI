# Tutorial: Inject

Pull services from the nearest cascading host into properties.

```csharp
public partial class Weapon : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    [Inject] public IPlayerState State { get; private set; } = null!;
    [Inject] public ILevelConfig Level { get; private set; } = null!;
    [Inject] public IAudio Audio { get; private set; } = null!;

    private void OnInjected()
    {
        State.Ammo = 30;
        Audio.Play("weapon_ready");
        GD.Print(Level.LevelName);
    }
}
```

## Rules

- Property must have a setter (`private set` is fine)
- Containing type must be `partial`
- Injection runs on **Ready** (after `[AutoNode]` if both are present)
- Use `OnInjected()` for logic that needs injected values — **not** the constructor

You can also call `this.InjectServices()` / `this.GetRequiredService<T>()` manually when needed.

## Further Reading

> **How it works:** [Architecture — Inject generation](../architecture.md#inject-generation)
