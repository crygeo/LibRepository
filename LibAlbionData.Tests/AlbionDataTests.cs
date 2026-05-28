using LibAlbionData;
using LibAlbionData.Core;

namespace LibAlbionData.Tests;

public sealed class AlbionDataTests
{
    [Fact]
    public void Constructor_UsesConfiguredLanguage()
    {
        var albion = new AlbionData(path: null, lang: "EN-US", resolvePath: false);

        Assert.Equal("EN-US", albion.Language);
        Assert.Null(albion.GameRootPath);
    }

    [Fact]
    public void SetLang_UpdatesLanguage()
    {
        var albion = new AlbionData(path: null, resolvePath: false);

        albion.SetLang("EN-US");

        Assert.Equal("EN-US", albion.Language);
    }

    [Fact]
    public void SetPath_ValidatesPath()
    {
        var albion = new AlbionData(path: null, resolvePath: false);

        Assert.Throws<AlbionGamePathInvalidException>(() => albion.SetPath("Z:\\missing\\albion"));
    }
}
