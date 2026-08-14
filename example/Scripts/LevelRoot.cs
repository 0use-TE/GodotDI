using Godot;
using Microsoft.Extensions.DependencyInjection;
using Ouse.Godot.DependencyInjection;

namespace Example;

/// <summary>Level DI boundary — cascades up to GameServices Autoload.</summary>
[ServiceHost]
public partial class LevelRoot : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    /// <summary>Binds child named "Spawner" (property name).</summary>
    [AutoNode]
    public Spawner Spawner { get; private set; } = null!;

    /// <summary>Binds child named "Player" (explicit path).</summary>
    [AutoNode("Player")]
    public Player Player { get; private set; } = null!;

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ILevelConfig>(new LevelConfig
        {
            WaveCount = 10,
            LevelName = "Demo Level",
        });
    }

    public override void _Ready()
    {
        // NotifyDi already ran AutoNode on NotificationReady before this.
        GD.Print($"[LevelRoot] AutoNode Spawner='{Spawner.Name}', Player='{Player.Name}'");
    }
}
