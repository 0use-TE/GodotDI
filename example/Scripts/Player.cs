using Godot;
using Microsoft.Extensions.DependencyInjection;
using Ouse.Godot.DependencyInjection;

namespace Example;

/// <summary>Character DI boundary — owns per-player services.</summary>
[ServiceHost]
public partial class Player : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    [AutoNode]
    public Weapon Weapon { get; private set; } = null!;

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IPlayerState, PlayerState>();
    }

    public override void _Ready()
    {
        GD.Print($"[Player] AutoNode Weapon='{Weapon.Name}'");
    }
}
