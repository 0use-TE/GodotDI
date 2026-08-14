# Tutorial: AutoNode

Chickensoft AutoConnect / `[Node]` analogue: bind properties to child nodes by name or path.

```csharp
[ServiceHost]
public partial class LevelRoot : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    [AutoNode]                 // path = property name "Spawner", also tries %Spawner
    public Spawner Spawner { get; private set; } = null!;

    [AutoNode("Player")]       // explicit path
    public Player Player { get; private set; } = null!;

    [AutoNode("Player/Weapon")]
    public Weapon NestedWeapon { get; private set; } = null!;

    private void ConfigureServices(IServiceCollection services) { /* ... */ }

    public override void _Ready()
    {
        // NotifyDi already connected AutoNode on NotificationReady
        GD.Print(Spawner.Name, Player.Name);
    }
}
```

## Rules

- Type of the property must match the node (or be a compatible Godot/`Node` type you cast to)
- Name/path must exist under this node
- Binding runs on **Ready**, **before** `[Inject]`
- Still requires `NotifyDi`

## Further Reading

> **How it works:** [Architecture — AutoNode generation](../architecture.md#autonode-generation)
