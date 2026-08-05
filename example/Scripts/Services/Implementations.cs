using Godot;

namespace Example;

public sealed class GodotAudioService : IAudio
{
    public void Play(string cue) => GD.Print($"[Audio] play '{cue}'");
}

public sealed class LevelConfig : ILevelConfig
{
    public int WaveCount { get; init; }
    public string LevelName { get; init; } = "";
}

public sealed class PlayerState : IPlayerState
{
    public int Ammo { get; set; }
}
