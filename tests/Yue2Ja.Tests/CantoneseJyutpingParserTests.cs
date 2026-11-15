using Xunit;

namespace Yue2Ja.Tests;

public class CantoneseJyutpingParserTests {
    [Theory]
    [InlineData("maa1", "m", "aa", "", 1)]
    [InlineData("nei5", "n", "e", "i", 5)]
    [InlineData("gwong2", "gw", "o", "ng", 2)]
    [InlineData("syu1", "s", "yu", "", 1)]
    [InlineData("soeng2", "s", "oe", "ng", 2)]
    [InlineData("zoek3", "z", "oe", "k", 3)]
    [InlineData("sam1", "s", "a", "m", 1)]
    [InlineData("san1", "s", "a", "n", 1)]
    [InlineData("sang1", "s", "a", "ng", 1)]
    [InlineData("sap6", "s", "a", "p", 6)]
    [InlineData("jat1", "j", "a", "t", 1)]
    [InlineData("sik6", "s", "i", "k", 6)]
    [InlineData("m4", "", "m", "", 4)]
    [InlineData("ng5", "", "ng", "", 5)]
    [InlineData("aa3", "", "aa", "", 3)]
    [InlineData("jyu5", "j", "yu", "", 5)]
    [InlineData("jyun4", "j", "yu", "n", 4)]
    [InlineData("seoi2", "s", "eo", "i", 2)]
    [InlineData("kwai3", "kw", "a", "i", 3)]
    [InlineData("ngaa4", "ng", "aa", "", 4)]
    [InlineData("  MAA1  ", "m", "aa", "", 1)]
    [InlineData("maa", "m", "aa", "", 0)]
    [InlineData("maa0", "m", "aa", "", 0)]
    [InlineData("m", "", "m", "", 0)]
    [InlineData("ng", "", "ng", "", 0)]
    [InlineData("maa7", "m", "aa", "", 1)]
    [InlineData("sap8", "s", "a", "p", 3)]
    [InlineData("sik9", "s", "i", "k", 6)]
    [InlineData("sik2", "s", "i", "k", 2)]
    [InlineData("sap5", "s", "a", "p", 5)]
    [InlineData("jat4", "j", "a", "t", 4)]
    public void ParsesImf(string input, string initial, string medial, string final, int tone) {
        Assert.True(CantoneseJyutpingParser.TryParse(input, out var parsed));
        Assert.Equal(new CantoneseSyllable(initial, medial, final, tone, input), parsed);
    }

    [Theory]
    [InlineData(null)] [InlineData("")] [InlineData(" ")]
    [InlineData("maa11")]
    [InlineData("ma a1")] [InlineData("maa1 nei5")] [InlineData("嗎1")]
    [InlineData("xyz1")] [InlineData("bng1")] [InlineData("fyu1")]
    [InlineData("gwoeng2")] [InlineData("ngyu1")]
    [InlineData("ｍaa1")]
    public void InvalidInputFailsSafely(string? input) {
        Assert.False(CantoneseJyutpingParser.TryParse(input, out var parsed));
        Assert.Null(parsed);
    }
}
