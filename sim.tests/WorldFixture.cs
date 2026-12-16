using Sim.Data;
using Sim.Generation;

namespace Sim.Tests;

/// <summary>
/// Generates a small world in memory once per test run, on top of the real content files in data/common,
/// so tests exercise the same pipeline as the game without depending on the committed map.
/// </summary>
public sealed class WorldFixture
{
    public readonly string Root;
    public readonly MemoryDataSource Source;
    public readonly GameData Data;

    public WorldFixture()
    {
        Root = FindRoot();
        Source = MakeSource(Root, seed: 7);
        Data = GameData.Load(Source);
    }

    public static MemoryDataSource MakeSource(string root, int seed, IEnumerable<ModInfo>? mods = null)
    {
        var world = WorldGenerator.Generate(new WorldGenOptions
        {
            Seed = seed, Width = 1024, Height = 512, LandProvinces = 260, SeaZones = 30,
            Countries = 18, Cultures = 6, Religions = 3,
        });
        var src = new MemoryDataSource(new LayeredDataSource(Path.Combine(root, "data"), mods));
        foreach (var (path, bytes) in world.Files) src.Put(path, bytes);
        return src;
    }

    public static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "data", "common")) && Directory.Exists(Path.Combine(dir.FullName, "sim")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("Could not find the repository root (folder with data/common and sim/)");
    }
}

[CollectionDefinition("world")]
public class WorldCollection : ICollectionFixture<WorldFixture> { }
