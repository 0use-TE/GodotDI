namespace Example;

public interface IAudio
{
    void Play(string cue);
}

public interface ILevelConfig
{
    int WaveCount { get; }
    string LevelName { get; }
}

public interface IPlayerState
{
    int Ammo { get; set; }
}
