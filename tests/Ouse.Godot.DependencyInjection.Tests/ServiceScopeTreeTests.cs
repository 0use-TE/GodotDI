using Microsoft.Extensions.DependencyInjection;
using Ouse.Godot.DependencyInjection;
using Xunit;

namespace Ouse.Godot.DependencyInjection.Tests;

public class ServiceScopeTreeTests
{
    [Fact]
    public void CreateRoot_ResolvesRegisteredService()
    {
        using var root = ServiceScopeTree.CreateRoot(s =>
            s.AddSingleton<ILevelConfig>(new LevelConfig(3)));

        var config = root.Services.GetRequiredService<ILevelConfig>();
        Assert.Equal(3, config.WaveCount);
    }

    [Fact]
    public void CreateChild_FallsBackToParent()
    {
        using var root = ServiceScopeTree.CreateRoot(s =>
            s.AddSingleton<ILevelConfig>(new LevelConfig(10)));

        using var child = root.CreateChild(s =>
            s.AddSingleton<IPlayerState, PlayerState>());

        Assert.NotNull(child.Services.GetRequiredService<ILevelConfig>());
        Assert.Equal(10, child.Services.GetRequiredService<ILevelConfig>().WaveCount);
        Assert.NotNull(child.Services.GetRequiredService<IPlayerState>());
    }

    [Fact]
    public void CreateChild_OverridesSameTypeFromParent()
    {
        using var root = ServiceScopeTree.CreateRoot(s =>
            s.AddSingleton<ILevelConfig>(new LevelConfig(1)));

        using var child = root.CreateChild(s =>
            s.AddSingleton<ILevelConfig>(new LevelConfig(99)));

        Assert.Equal(99, child.Services.GetRequiredService<ILevelConfig>().WaveCount);
        Assert.Equal(1, root.Services.GetRequiredService<ILevelConfig>().WaveCount);
    }

    [Fact]
    public void Dispose_DoesNotDisposeParent()
    {
        using var root = ServiceScopeTree.CreateRoot(s =>
            s.AddSingleton<ILevelConfig>(new LevelConfig(5)));

        var child = root.CreateChild(s => s.AddSingleton<IPlayerState, PlayerState>());
        child.Dispose();

        Assert.Equal(5, root.Services.GetRequiredService<ILevelConfig>().WaveCount);
    }

    [Fact]
    public void IEnumerable_DoesNotMergeAcrossLayers()
    {
        using var root = ServiceScopeTree.CreateRoot(s =>
        {
            s.AddSingleton<IPlugin, PluginA>();
        });

        using var child = root.CreateChild(s =>
        {
            s.AddSingleton<IPlugin, PluginB>();
        });

        var plugins = child.Services.GetServices<IPlugin>().ToList();
        Assert.Single(plugins);
        Assert.IsType<PluginB>(plugins[0]);
    }

    [Fact]
    public void MissingService_Throws()
    {
        using var root = ServiceScopeTree.CreateRoot(_ => { });

        Assert.Throws<InvalidOperationException>(() =>
            root.Services.GetRequiredService<ILevelConfig>());
    }
}

public class CascadingServiceProviderTests
{
    [Fact]
    public void LocalWinsOverParent()
    {
        var parent = new ServiceCollection()
            .AddSingleton<ILevelConfig>(new LevelConfig(1))
            .BuildServiceProvider();

        var local = new ServiceCollection()
            .AddSingleton<ILevelConfig>(new LevelConfig(2))
            .BuildServiceProvider();

        var cascading = new CascadingServiceProvider(local, parent);
        Assert.Equal(2, cascading.GetRequiredService<ILevelConfig>().WaveCount);
    }

    [Fact]
    public void FallsBackWhenLocalMissing()
    {
        var parent = new ServiceCollection()
            .AddSingleton<ILevelConfig>(new LevelConfig(7))
            .BuildServiceProvider();

        var local = new ServiceCollection().BuildServiceProvider();
        var cascading = new CascadingServiceProvider(local, parent);

        Assert.Equal(7, cascading.GetRequiredService<ILevelConfig>().WaveCount);
    }
}

file interface ILevelConfig
{
    int WaveCount { get; }
}

file sealed record LevelConfig(int WaveCount) : ILevelConfig;

file interface IPlayerState;

file sealed class PlayerState : IPlayerState;

file interface IPlugin;

file sealed class PluginA : IPlugin;

file sealed class PluginB : IPlugin;
