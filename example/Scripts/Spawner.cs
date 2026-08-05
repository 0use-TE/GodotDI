using Godot;
using Ouse.Godot.DependencyInjection;

namespace Example;

public partial class Spawner : Node
{
    public override void _Notification(int what) => this.NotifyDi(what);

    [Inject] public ILevelConfig Config { get; private set; } = null!;
    [Inject] public IAudio Audio { get; private set; } = null!;

    private void OnInjected()
    {
        Audio.Play("spawn");
        GD.Print($"[Spawner] level='{Config.LevelName}', waves={Config.WaveCount}");
    }
}
