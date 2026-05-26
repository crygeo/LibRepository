using LibWpfControls.EmojiPicker;
using Xunit;

namespace LibWpfControls.Tests;

public class EmojiServiceTests
{
    [Fact]
    public void All_ReturnsNonEmptyList()
    {
        var all = EmojiService.All;
        Assert.NotEmpty(all);
        Assert.True(all.Count > 3000);
    }

    [Fact]
    public void All_FirstEntry_IsGrinningFace()
    {
        var first = EmojiService.All[0];
        Assert.Equal("😀", first.Value);
        Assert.Equal("grinning face", first.Name);
        Assert.Equal(EmojiCategory.SmileysAndEmotion, first.Category);
    }

    [Fact]
    public void Search_EmptyQuery_ReturnsAll()
    {
        var result = EmojiService.Search("");
        Assert.Equal(EmojiService.All.Count, result.Count);
    }

    [Fact]
    public void Search_WhitespaceQuery_ReturnsAll()
    {
        var result = EmojiService.Search("   ");
        Assert.Equal(EmojiService.All.Count, result.Count);
    }

    [Fact]
    public void Search_PrefixSmil_ReturnsSmileEmojis()
    {
        var result = EmojiService.Search("smil");
        Assert.NotEmpty(result);
        // All results must have "smil" as prefix of at least one keyword
        foreach (var item in result)
            Assert.Contains(item.Keywords, kw => kw.StartsWith("smil", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Search_FullWord_ReturnsMatchingEmojis()
    {
        var result = EmojiService.Search("heart");
        Assert.NotEmpty(result);
    }

    [Fact]
    public void Search_UnknownQuery_ReturnsEmpty()
    {
        var result = EmojiService.Search("zzzznotaword");
        Assert.Empty(result);
    }

    [Fact]
    public void ByCategory_ContainsAllNineCategories()
    {
        var byCategory = EmojiService.ByCategory;
        foreach (EmojiCategory cat in Enum.GetValues<EmojiCategory>())
            Assert.True(byCategory.ContainsKey(cat), $"Missing category: {cat}");
    }

    [Fact]
    public void ByCategory_SmileysAndEmotion_IsNonEmpty()
    {
        var smileys = EmojiService.ByCategory[EmojiCategory.SmileysAndEmotion];
        Assert.NotEmpty(smileys);
        Assert.All(smileys, e => Assert.Equal(EmojiCategory.SmileysAndEmotion, e.Category));
    }

    [Fact]
    public void Search_IsCaseInsensitive()
    {
        var lower = EmojiService.Search("heart");
        var upper = EmojiService.Search("HEART");
        Assert.Equal(lower.Count, upper.Count);
    }
}
