using Godot;
using Ouse.Godot.DependencyInjection;

namespace Example;

/// <summary>
/// Cascades: IPlayerState @ Player, ILevelConfig @ LevelRoot, IAudio @ Autoload.
/// </summary>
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
        GD.Print($"[Weapon] ammo={State.Ammo}, level='{Level.LevelName}' (cascaded)");
    }
}
