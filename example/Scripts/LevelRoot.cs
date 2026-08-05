using Godot;
using Microsoft.Extensions.DependencyInjection;
using Ouse.Godot.DependencyInjection;

namespace Example;

/// <summary>Level DI boundary — cascades up to GameServices Autoload.</summary>
[ServiceHost]
public partial class LevelRoot : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    private void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<ILevelConfig>(new LevelConfig
        {
            WaveCount = 10,
            LevelName = "Demo Level",
        });
    }
    
}
