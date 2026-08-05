using Godot;
using Microsoft.Extensions.DependencyInjection;
using Ouse.Godot.DependencyInjection;

namespace Example;

/// <summary>Character DI boundary — owns per-player services.</summary>
[ServiceHost]
public partial class Player : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IPlayerState, PlayerState>();
    }
}
