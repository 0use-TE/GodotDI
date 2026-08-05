using Godot;
using Microsoft.Extensions.DependencyInjection;
using Ouse.Godot.DependencyInjection;

namespace Example;

/// <summary>Autoload global DI root.</summary>
[ServiceHost(InheritParent = false)]
public partial class GameServices : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IAudio, GodotAudioService>();
    }
}
