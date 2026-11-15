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
        Assert.Equal("YUEtoJA", factory.tag);
        Assert.Equal("ZH-YUE", factory.language);
        Assert.Equal(type.FullName, factory.Create().Id);
    }

    [Theory]
    [InlineData("maa1", "ま", null)] [InlineData("maa", "ま", null)]
    [InlineData("媽", "ま", null)] [InlineData("妈", "ま", null)] [InlineData("嗎", "ま", null)]
    [InlineData("maa7", "ま", null)] [InlineData("sik2", "し", "く")]
    [InlineData("nei5", "ね", "い")] [InlineData("你", "ね", "い")]
    [InlineData("gwong2", "ご", "ん")] [InlineData("光", "ご", "ん")]
    [InlineData("syu1", "しゅ", null)] [InlineData("soeng2", "そ", "ん")]
    [InlineData("zoek3", "ぞ", "く")] [InlineData("sam1", "さ", "ん")]
    [InlineData("san1", "さ", "ん")] [InlineData("sang1", "さ", "ん")]
    [InlineData("sap6", "さ", "ぷ")] [InlineData("jat1", "や", "と")]
    [InlineData("sik6", "し", "く")] [InlineData("m4", "ん", null)]
    [InlineData("ng5", "ん", null)] [InlineData("sau", "さ", "う")]
    public void EmitsEveryConfirmedSegment(string text, string candidate, string? final) {
        var singer = new Singer();
        singer.Aliases[candidate] = candidate + "C4";
        if (final is not null) singer.Aliases[final] = final + "C4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var phonemes = Run(plugin, text).phonemes;
        Assert.Equal(final is null ? 1 : 2, phonemes.Length);
        Assert.Equal(candidate + "C4", phonemes[0].phoneme);
        Assert.Equal(0, phonemes[0].position);
        Assert.Equal(0, phonemes[0].index);
        Assert.Null(phonemes[0].error);
        Assert.Contains((candidate, 60, ""), singer.Requests);
        if (final is not null) {
            Assert.Equal(final + "C4", phonemes[1].phoneme);
            Assert.Equal(360, phonemes[1].position);
            Assert.Equal(1, phonemes[1].index);
            Assert.Contains((final, 60, ""), singer.Requests);
        }
    }

    [Fact]
    public void MissingAliasSingerOrInputProducesNoSuccessfulPhoneme() {
        var plugin = new CantoneseToJapanesePhonemizer();
        Assert.Empty(Run(plugin, "maa1").phonemes);
        var singer = new Singer();
        plugin.SetSinger(singer);
        Assert.Empty(Run(plugin, "maa1").phonemes);
        Assert.Equal(2, singer.Requests.Count);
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
    [Fact]
    public void PhraseStartAliasIsConfirmedAndNotUsedInsidePhrase() {
        var singer = new Singer();
        singer.Aliases["- ま"] = "- まC4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        Assert.Equal("- まC4", Assert.Single(Run(plugin, "媽").phonemes).phoneme);
        var notes = new[] { new Phonemizer.Note { lyric = "maa", tone = 60, duration = 480 } };
        Assert.Empty(plugin.Process(notes, null, null, notes[0], null, Array.Empty<Phonemizer.Note>()).phonemes);
    }

    [Fact]
    public void SetUpRomanizesHanziAndPreservesNoteDataAndHints() {
        var plugin = new CantoneseToJapanesePhonemizer();
        var attributes = new[] { new Phonemizer.PhonemeAttributes { index = 0, toneShift = 12 } };
        var first = new Phonemizer.Note { lyric = "媽", tone = 60, position = 120, duration = 480,
            phonemeAttributes = attributes };
        var extender = new Phonemizer.Note { lyric = "+", tone = 62, duration = 240 };
        var hinted = new Phonemizer.Note { lyric = "媽", phoneticHint = "nei", tone = 61 };
        var groups = new[] { new[] { first, extender }, new[] { hinted },
            new[] { new Phonemizer.Note { lyric = "maa1" } },
            new[] { new Phonemizer.Note { lyric = "你" } } };
        plugin.SetUp(groups, null!, null!);
        Assert.Equal("maa", groups[0][0].lyric);
        first.lyric = "maa";
        Assert.Equal(first, groups[0][0]);
        Assert.Equal(extender, groups[0][1]);
        Assert.Equal(hinted, groups[1][0]);
        Assert.Equal("maa1", groups[2][0].lyric);
        Assert.Equal("nei", groups[3][0].lyric);
        var singer = new Singer();
        singer.Aliases["ま"] = "まC5";
        singer.Aliases["ね"] = "ね";
        singer.Aliases["い"] = "い";
        plugin.SetSinger(singer);
        Assert.Single(plugin.Process(groups[0], null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes);
        Assert.Equal(new[] { "ね", "い" }, Run(plugin, "媽", hint: "nei").phonemes.Select(p => p.phoneme));
        plugin.CleanUp();
    }

    [Theory]
    [InlineData("媽媽")] [InlineData("媽maa1")] [InlineData("🙂")] [InlineData("。")]
    public void UnconvertibleOrUnsupportedHanziFailsSafely(string lyric) {
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(new Singer());
        Assert.Empty(Run(plugin, lyric).phonemes);
    }

    [Fact]
    public void MissingFinalNeverReturnsOnlyTheFirstSegment() {
        var singer = new Singer();
        singer.Aliases["ね"] = "ね";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        Assert.Empty(Run(plugin, "nei").phonemes);
        Assert.Contains(("い", 60, ""), singer.Requests);
        // A phrase-start vowel is not a valid substitute inside this syllable.
        singer.Aliases["- い"] = "- い";
        Assert.Empty(Run(plugin, "nei").phonemes);
    }

    [Fact]
    public void EachSegmentUsesItsOwnAttributes() {
        var singer = new Singer();
        singer.Aliases["ね"] = "ねC4";
        singer.Aliases["い2"] = "い2_softC5";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var attributes = new[] {
            new Phonemizer.PhonemeAttributes { index = 1, toneShift = 12, voiceColor = "soft", alternate = 2 },
        };
        Assert.Equal(new[] { "ねC4", "い2_softC5" }, Run(plugin, "nei", attributes).phonemes.Select(p => p.phoneme));
        Assert.Equal(new[] { ("ね", 60, ""), ("い2", 72, "soft") }, singer.Requests);
    }

    [Theory]
    [InlineData(480, 0, 360)] [InlineData(480, 240, 600)]
    [InlineData(30, 0, 20)] [InlineData(2, 0, 1)]
    public void FinalTimingStaysWithinTheWholeNoteGroup(int duration, int extenderDuration, int expected) {
        var singer = new Singer();
        singer.Aliases["ご"] = "ご";
        singer.Aliases["ん"] = "ん";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var notes = new List<Phonemizer.Note> {
            new() { lyric = "gwong", tone = 60, position = 100, duration = duration },
        };
        if (extenderDuration > 0) notes.Add(new() { lyric = "+", tone = 60, duration = extenderDuration });
        var result = plugin.Process(notes.ToArray(), null, null, null, null, Array.Empty<Phonemizer.Note>());
        Assert.Equal(new[] { "ご", "ん" }, result.phonemes.Select(p => p.phoneme));
        Assert.Equal(new[] { 0, expected }, result.phonemes.Select(p => p.position));
    }

    [Theory]
    [InlineData(0)] [InlineData(1)] [InlineData(-1)]
    public void TooShortOrInvalidDurationCannotDropTheFinal(int duration) {
        var singer = new Singer();
        singer.Aliases["ね"] = "ね";
        singer.Aliases["い"] = "い";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        Assert.Empty(plugin.Process(new[] { new Phonemizer.Note { lyric = "nei", duration = duration } },
            null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes);
    }

}
