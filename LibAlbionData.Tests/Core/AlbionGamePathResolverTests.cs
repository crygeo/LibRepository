using LibAlbionData.Core;

namespace LibAlbionData.Tests.Core;

public sealed class AlbionGamePathResolverTests
{
    [Fact]
    public void ValidateGameRoot_ThrowsForMissingExe()
    {
        var root = Directory.CreateTempSubdirectory();

        var ex = Assert.Throws<AlbionGamePathInvalidException>(
            () => AlbionGameDataPaths.ValidateGameRoot(root.FullName));

        Assert.Contains("Albion-Online.exe", ex.Message);
    }

    [Fact]
    public void ValidateGameRoot_ThrowsForMissingItemsBin()
    {
        var root = Directory.CreateTempSubdirectory();
        File.WriteAllText(Path.Combine(root.FullName, "Albion-Online.exe"), "");

        var ex = Assert.Throws<AlbionGamePathInvalidException>(
            () => AlbionGameDataPaths.ValidateGameRoot(root.FullName));

        Assert.Contains("items.bin", ex.Message);
    }

    [Fact]
    public void ValidateGameRoot_ReturnsNormalizedPathForValidRoot()
    {
        var root = Directory.CreateTempSubdirectory();
        File.WriteAllText(Path.Combine(root.FullName, "Albion-Online.exe"), "");
        var gameData = Path.Combine(root.FullName, "Albion-Online_Data", "StreamingAssets", "GameData");
        Directory.CreateDirectory(gameData);
        File.WriteAllText(Path.Combine(gameData, "items.bin"), "");

        var result = AlbionGameDataPaths.ValidateGameRoot(root.FullName);

        Assert.Equal(Path.GetFullPath(root.FullName), result);
    }
}
