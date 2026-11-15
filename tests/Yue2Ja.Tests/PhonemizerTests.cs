using System.Reflection;
using OpenUtau.Api;
using OpenUtau.Core.Ustx;
using Xunit;

namespace Yue2Ja.Tests;

public class PhonemizerTests {
    // Uses the real USinger/UOto API; this fake models lookup, not audio playback.
    private sealed class Singer : USinger {
        public readonly List<(string Alias, int Tone, string Color)> Requests = new();
        public readonly Dictionary<string, string> Aliases = new();
        public override bool TryGetMappedOto(string phoneme, int tone, string color, out UOto oto) {
            Requests.Add((phoneme, tone, color));
            if (Aliases.TryGetValue(phoneme, out var mapped)) { oto = UOto.OfDummy(mapped); return true; }
            oto = null!;
            return false;
        }
    }

    private static Phonemizer.Result Run(Phonemizer phonemizer, string text,
        Phonemizer.PhonemeAttributes[]? attributes = null, string? hint = null) => phonemizer.Process(
            new[] { new Phonemizer.Note { lyric = text, phoneticHint = hint!, tone = 60,
                duration = 480, phonemeAttributes = attributes! } },
            null, null, null, null, Array.Empty<Phonemizer.Note>());

    [Fact]
    public void OfficialFactoryDiscoversDllAndCreatesPlugin() {
        // Same LoadFile/GetExportedTypes/factory path as DocManager.SearchAllPlugins.
        var assembly = Assembly.LoadFile(typeof(CantoneseToJapanesePhonemizer).Assembly.Location);
        var type = Assert.Single(assembly.GetExportedTypes(), t => !t.IsAbstract && t.IsSubclassOf(typeof(Phonemizer)));
        var factory = PhonemizerFactory.Get(type);
        Assert.NotNull(factory);
        Assert.Equal("YUE to JA", factory.tag);
        Assert.Equal("YUE", factory.language);
        Assert.Equal(type.FullName, factory.Create().Id);
    }

    [Theory]
    [InlineData("maa1", "ま")] [InlineData("nei5", "ね")]
    [InlineData("gwong2", "ご")] [InlineData("syu1", "しゅ")]
    [InlineData("soeng2", "そ")] [InlineData("zoek3", "ぞ")]
    [InlineData("sam1", "さ")] [InlineData("san1", "さ")]
    [InlineData("sang1", "さ")] [InlineData("sap6", "さ")]
    [InlineData("jat1", "や")] [InlineData("sik6", "し")]
    [InlineData("m4", "ん")] [InlineData("ng5", "ん")]
    public void EmitsOnlyConfirmedAlias(string text, string candidate) {
        var singer = new Singer();
        singer.Aliases[candidate] = candidate + "C4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var phoneme = Assert.Single(Run(plugin, text).phonemes);
        Assert.Equal(candidate + "C4", phoneme.phoneme);
        Assert.Equal(0, phoneme.position);
        Assert.Equal(0, phoneme.index);
        Assert.Null(phoneme.error);
        Assert.Contains((candidate, 60, ""), singer.Requests);
    }

    [Fact]
    public void MissingAliasSingerOrInputProducesNoSuccessfulPhoneme() {
        var plugin = new CantoneseToJapanesePhonemizer();
        Assert.Empty(Run(plugin, "maa1").phonemes);
        var singer = new Singer();
        plugin.SetSinger(singer);
        Assert.Empty(Run(plugin, "maa1").phonemes);
        Assert.Single(singer.Requests);
        singer.Requests.Clear();
        Assert.Empty(Run(plugin, "not-jyutping").phonemes);
        Assert.Empty(Run(plugin, "faa1").phonemes); // valid input, unsupported bootstrap mapping
        Assert.Empty(singer.Requests);
        Assert.Empty(plugin.Process(Array.Empty<Phonemizer.Note>(), null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes);
    }

    [Fact]
    public void LookupHonorsShiftColorAndAlternateAndResetsSinger() {
        var singer = new Singer();
        singer.Aliases["ま2"] = "ま2_softC5";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var attributes = new[] {
            new Phonemizer.PhonemeAttributes { index = 1, toneShift = -12 },
            new Phonemizer.PhonemeAttributes { index = 0, toneShift = 12, voiceColor = "soft", alternate = 2 },
        };
        Assert.Equal("ま2_softC5", Assert.Single(Run(plugin, "maa1", attributes).phonemes).phoneme);
        Assert.Equal(("ま2", 72, "soft"), Assert.Single(singer.Requests));
        singer.Aliases.Clear();
        singer.Aliases["ま"] = "まC5";
        Assert.Equal("まC5", Assert.Single(Run(plugin, "maa1", attributes).phonemes).phoneme);
        plugin.SetSinger(new Singer());
        Assert.Empty(Run(plugin, "maa1").phonemes);
    }

    [Fact]
    public void JyutpingHintOverridesLyric() {
        var singer = new Singer();
        singer.Aliases["ま"] = "ま";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        Assert.Single(Run(plugin, "嗎", hint: "maa1").phonemes);
        Assert.Empty(Run(plugin, "maa1", hint: "invalid").phonemes);
    }
}
