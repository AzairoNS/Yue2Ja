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
            if (Aliases.TryGetValue(phoneme, out var mapped)) {
                oto = UOto.OfDummy(mapped);
                if (!string.IsNullOrEmpty(color) && mapped.StartsWith(phoneme, StringComparison.Ordinal)) {
                    var bank = new OpenUtau.Classic.Subbank { Color = color, Prefix = "", Suffix = mapped[phoneme.Length..],
                        ToneRanges = new[] { "C1-B7" } };
                    oto = new UOto(new OpenUtau.Classic.Oto { Alias = mapped, Phonetic = phoneme },
                        new UOtoSet(new OpenUtau.Classic.OtoSet { Name = "" }, ""), new[] { new USubbank(bank) });
                }
                return true;
            }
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
    [InlineData("maa1", "ま", null, 360)] [InlineData("maa", "ま", null, 360)]
    [InlineData("媽", "ま", null, 360)] [InlineData("妈", "ま", null, 360)] [InlineData("嗎", "ま", null, 360)]
    [InlineData("maa7", "ま", null, 360)] [InlineData("sak2", "さ", "く", 160)]
    [InlineData("nei5", "ね", "い", 360)] [InlineData("你", "ね", "い", 360)]
    [InlineData("gwong2", "ぐぉ", "ん", 360)] [InlineData("光", "ぐぉ", "ん", 360)]
    [InlineData("syu1", "す", null, 360)] [InlineData("soeng2", "そ", "ん", 360)]
    [InlineData("zoek3", "ぞ", "く", 360)] [InlineData("sam1", "さ", "ん", 160)]
    [InlineData("san1", "さ", "ん", 160)] [InlineData("sang1", "さ", "ん", 160)]
    [InlineData("sap6", "さ", "ぷ", 160)] [InlineData("jat1", "や", "と", 160)]
    [InlineData("sak6", "さ", "く", 160)] [InlineData("m4", "ん", null, 360)]
    [InlineData("ng5", "ん", null, 360)] [InlineData("sau", "さ", "う", 160)]
    public void EmitsEveryConfirmedSegment(string text, string candidate, string? final, int tailPosition) {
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
            Assert.Equal(tailPosition, phonemes[1].position);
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
        Assert.NotNull(Assert.Single(Run(plugin, "maa1").phonemes).error);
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
        Assert.NotNull(Assert.Single(Run(plugin, "maa1").phonemes).error);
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
        Assert.NotNull(Assert.Single(plugin.Process(notes, null, null, notes[0], null, Array.Empty<Phonemizer.Note>()).phonemes).error);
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
        var failure = Assert.Single(Run(plugin, "nei").phonemes);
        Assert.NotNull(failure.error);
        Assert.Contains("segment 2", failure.error.Message);
        Assert.Contains("e い", failure.error.Message);
        Assert.Contains(("い", 60, ""), singer.Requests);
        // A phrase-start vowel is not a valid substitute inside this syllable.
        singer.Aliases["- い"] = "- い";
        Assert.NotNull(Assert.Single(Run(plugin, "nei").phonemes).error);
    }

    [Theory]
    [InlineData("si", "すぃ", "し")]
    [InlineData("zi", "ずぃ", "じ")]
    public void SiAndZiPreferDedicatedSmallIAlias(string lyric, string preferred, string fallback) {
        var singer = new Singer();
        singer.Aliases[preferred] = preferred + "C4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);

        Assert.Equal(preferred + "C4", Assert.Single(Run(plugin, lyric).phonemes).phoneme);
        Assert.Contains((preferred, 60, ""), singer.Requests);
        Assert.DoesNotContain((fallback, 60, ""), singer.Requests);
    }

    [Theory]
    [InlineData("si", "すぃ", "し")]
    [InlineData("zi", "ずぃ", "じ")]
    public void SiAndZiFallBackToShiAndJiWithoutDedicatedRecording(string lyric, string preferred, string fallback) {
        var singer = new Singer();
        singer.Aliases[fallback] = fallback + "C4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);

        Assert.Equal(fallback + "C4", Assert.Single(Run(plugin, lyric).phonemes).phoneme);
        Assert.Contains((preferred, 60, ""), singer.Requests);
        Assert.Contains((fallback, 60, ""), singer.Requests);
    }

    [Theory]
    [InlineData("loeng", "ろ")]
    [InlineData("hoeng", "ほ")]
    public void NewlyMappedInitialsPreserveOContextForNgFinal(string lyric, string cv) {
        var singer = new Singer();
        singer.Aliases[cv] = cv + "C4";
        singer.Aliases["o ん"] = "o んC4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);

        var result = Run(plugin, lyric).phonemes;

        Assert.Equal(new[] { cv + "C4", "o んC4" }, result.Select(p => p.phoneme));
        Assert.All(result, phoneme => Assert.Null(phoneme.error));
        Assert.Contains(("o ん", 60, ""), singer.Requests);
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
        Assert.Contains(("ね", 60, ""), singer.Requests);
        Assert.Contains(("e い2", 72, "soft"), singer.Requests);
        Assert.Contains(("い2", 72, "soft"), singer.Requests);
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
            new() { lyric = "gong", tone = 60, position = 100, duration = duration },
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

    [Theory]
    [InlineData("maa", "a")] [InlineData("nei", "i")]
    [InlineData("gwong", "n")] [InlineData("syu", "u")]
    public void PreviousNoteContextComesFromItsLastJapaneseSegment(string previous, string context) {
        var singer = new Singer();
        singer.Aliases[context + " ね"] = context + " ねC4";
        singer.Aliases["e い"] = "e い_softC4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var result = plugin.Process(new[] { new Phonemizer.Note { lyric = "你", tone = 60, duration = 480 } },
            null, null, new Phonemizer.Note { lyric = previous }, null, Array.Empty<Phonemizer.Note>());
        Assert.Equal(new[] { context + " ねC4", "e い_softC4" }, result.phonemes.Select(p => p.phoneme));
        Assert.All(result.phonemes, p => Assert.Null(p.error));
    }

    [Fact]
    public void ContextualAliasPrecedesWildcardAndCvAndUsesIndexedAttributes() {
        var singer = new Singer();
        singer.Aliases["ね"] = "ねC4";
        singer.Aliases["e い2"] = "e い2_softC5";
        singer.Aliases["* い2"] = "* い2C5";
        singer.Aliases["い2"] = "い2C5";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var attributes = new[] { new Phonemizer.PhonemeAttributes {
            index = 1, alternate = 2, toneShift = 12, voiceColor = "soft",
        } };
        var result = Run(plugin, "nei", attributes);
        Assert.Equal(new[] { "ねC4", "e い2_softC5" }, result.phonemes.Select(p => p.phoneme));
        Assert.Contains(("e い2", 72, "soft"), singer.Requests);
        Assert.DoesNotContain(singer.Requests, r => r.Alias.StartsWith("* "));
    }

    [Fact]
    public void WrongContextOrPhraseStartFinalIsNeverAccepted() {
        var singer = new Singer();
        singer.Aliases["ね"] = "ね";
        singer.Aliases["o い"] = "o い";
        singer.Aliases["- い"] = "- い";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var failed = Assert.Single(Run(plugin, "nei").phonemes);
        Assert.NotNull(failed.error);
        Assert.Contains("e い, * い, い", failed.error.Message);
        Assert.DoesNotContain(singer.Requests, r => r.Alias is "o い" or "- い");
    }

    [Theory]
    [InlineData("sam", "さ", "a m", "a ん", "ん")]
    [InlineData("sap", "さ", "a p", "a ぷ", "ぷ")]
    [InlineData("jat", "や", "a t", "a と", "と")]
    [InlineData("sak", "さ", "a k", "a く", "く")]
    public void CodaVcWinsOverExistingVcvAndCv(string lyric, string cv, string vc, string vcv, string fallback) {
        var singer = new Singer();
        foreach (string alias in new[] { cv, vc, vcv, fallback }) singer.Aliases[alias] = alias + "C4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var result = Run(plugin, lyric).phonemes;
        Assert.Equal(new[] { cv + "C4", vc + "C4" }, result.Select(p => p.phoneme));
        Assert.All(result, p => Assert.Null(p.error));
        Assert.DoesNotContain(singer.Requests, r => r.Alias == vcv || r.Alias == fallback);
    }

    [Theory]
    [InlineData("sam", "さ", "a m", "a ん", "ん", true)]
    [InlineData("sap", "さ", "a p", "a ぷ", "ぷ", true)]
    [InlineData("jat", "や", "a t", "a と", "と", true)]
    [InlineData("sak", "さ", "a k", "a く", "く", true)]
    [InlineData("sam", "さ", "a m", "a ん", "ん", false)]
    [InlineData("sap", "さ", "a p", "a ぷ", "ぷ", false)]
    [InlineData("jat", "や", "a t", "a と", "と", false)]
    [InlineData("sak", "さ", "a k", "a く", "く", false)]
    public void MissingCodaVcFallsBackToVcvThenCv(string lyric, string cv, string vc, string vcv, string fallback, bool hasVcv) {
        var singer = new Singer();
        singer.Aliases[cv] = cv;
        singer.Aliases[fallback] = fallback;
        if (hasVcv) singer.Aliases[vcv] = vcv;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        Assert.Equal(new[] { cv, hasVcv ? vcv : fallback }, Run(plugin, lyric).phonemes.Select(p => p.phoneme));
        Assert.True(singer.Requests.FindIndex(r => r.Alias == vc) < singer.Requests.FindIndex(r => r.Alias == vcv));
    }

    [Fact]
    public void VcUsesTailAttributesAndBaseVcPrecedesAlternateVcv() {
        var singer = new Singer();
        singer.Aliases["さ"] = "さ";
        singer.Aliases["a p"] = "a p_softC5";
        singer.Aliases["a ぷ2"] = "a ぷ2_softC5";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var attributes = new[] { new Phonemizer.PhonemeAttributes {
            index = 1, alternate = 2, toneShift = 12, voiceColor = "soft",
        } };
        Assert.Equal(new[] { "さ", "a p_softC5" }, Run(plugin, "sap", attributes).phonemes.Select(p => p.phoneme));
        Assert.Contains(("a p2", 72, "soft"), singer.Requests);
        Assert.Contains(("a p", 72, "soft"), singer.Requests);
        Assert.DoesNotContain(singer.Requests, r => r.Alias == "a ぷ2");
        singer.Aliases["a p2"] = "a p2_softC5";
        Assert.Equal("a p2_softC5", Run(plugin, "sap", attributes).phonemes[1].phoneme);
    }

    [Theory]
    [InlineData("san", "さ", "a n", "a ん")]
    [InlineData("sang", "さ", "a ng", "a ん")]
    [InlineData("nei", "ね", "e i", "e い")]
    [InlineData("sau", "さ", "a u", "a う")]
    public void OtherFinalsDoNotUseConsonantVcTier(string lyric, string cv, string wrongVc, string final) {
        var singer = new Singer();
        singer.Aliases[cv] = cv;
        singer.Aliases[wrongVc] = wrongVc;
        singer.Aliases[final] = final;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        Assert.Equal(new[] { cv, final }, Run(plugin, lyric).phonemes.Select(p => p.phoneme));
        Assert.DoesNotContain(singer.Requests, r => r.Alias == wrongVc);
    }

    [Fact]
    public void RealStopVcDoesNotInventTheFallbackVowelForNextNote() {
        var singer = new Singer();
        singer.Aliases["a p"] = "a pC4";
        singer.Aliases["* ね"] = "* ね";
        singer.Aliases["u ね"] = "u ね";
        singer.Aliases["e い"] = "e い";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var result = plugin.Process(new[] { new Phonemizer.Note { lyric = "nei", duration = 480, tone = 60 } },
            null, null, new Phonemizer.Note { lyric = "sap", tone = 60 }, null, Array.Empty<Phonemizer.Note>());
        Assert.Equal(new[] { "* ね", "e い" }, result.phonemes.Select(p => p.phoneme));
        Assert.DoesNotContain(singer.Requests, r => r.Alias == "u ね");
    }

    [Fact]
    public void MissingVcAndFallbackReportsBothTiers() {
        var singer = new Singer();
        singer.Aliases["さ"] = "さ";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var failed = Assert.Single(Run(plugin, "sap").phonemes);
        Assert.NotNull(failed.error);
        Assert.Contains("a p, a ぷ, * ぷ, ぷ", failed.error.Message);
    }

    [Theory]
    [InlineData("sam", "さ", "a m")]
    [InlineData("sap", "さ", "a p")]
    [InlineData("jat", "や", "a t")]
    [InlineData("sak", "さ", "a k")]
    public void PureVcCodaNeedsNoVcvOrCvRecording(string lyric, string cv, string vc) {
        var singer = new Singer();
        singer.Aliases[cv] = cv;
        singer.Aliases[vc] = vc;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var result = Run(plugin, lyric);
        Assert.Equal(new[] { cv, vc }, result.phonemes.Select(p => p.phoneme));
        Assert.All(result.phonemes, p => Assert.Null(p.error));
    }

    [Theory]
    [InlineData("gwaa", "ぐぁ", "が", null)]
    [InlineData("gwi", "ぐぃ", "ぎ", null)]
    [InlineData("gwe", "ぐぇ", "げ", null)]
    [InlineData("gwong", "ぐぉ", "ご", "ん")]
    [InlineData("kwaa", "くぁ", "か", null)]
    [InlineData("kwok", "くぉ", "こ", "o k")]
    public void LabializedOnsetPrecedesSplitOnsetAndNeverUsesPlainRow(string lyric,
        string preferred, string fallback, string? final) {
        var singer = new Singer();
        singer.Aliases["- " + preferred] = "- " + preferred + "C4";
        singer.Aliases[fallback] = fallback + "C4";
        if (final is not null) singer.Aliases[final] = final;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var result = Run(plugin, lyric).phonemes;
        Assert.Equal("- " + preferred + "C4", result[0].phoneme);
        Assert.All(result, p => Assert.Null(p.error));
        Assert.DoesNotContain(singer.Requests, r => r.Alias == fallback);
        singer.Aliases.Remove("- " + preferred);
        string baseCv = preferred[..1] == "ぐ" ? "ぐ" : "く";
        string vowel = preferred[^1] switch { 'ぁ' => "わ", 'ぃ' => "うぃ", 'ぇ' => "うぇ", _ => "うぉ" };
        singer.Aliases[baseCv] = baseCv;
        singer.Aliases[vowel] = vowel;
        result = Run(plugin, lyric).phonemes;
        var expected = final is null ? new[] { baseCv, vowel } : new[] { baseCv, vowel, final };
        Assert.Equal(expected, result.Select(p => p.phoneme));
        Assert.DoesNotContain(singer.Requests, r => r.Alias == fallback);
        Assert.All(result, p => Assert.Null(p.error));
    }

    [Theory]
    [InlineData("sik", "せ", "い", "i k")]
    [InlineData("sing", "せ", "い", "i ん")]
    [InlineData("suk", "そ", "う", "u k")]
    [InlineData("sung", "そ", "う", "u ん")]
    [InlineData("色", "せ", "い", "i k")]
    [InlineData("星", "せ", "い", "i ん")]
    [InlineData("kwik", "くぇ", "い", "i k")]
    public void SpecialRimeHasNucleusGlideAndFinal(string lyric, string cv, string glide, string final) {
        var singer = new Singer();
        singer.Aliases[cv] = cv;
        string joinedGlide = (glide == "い" ? "e " : "o ") + glide;
        singer.Aliases[joinedGlide] = joinedGlide;
        singer.Aliases[final] = final;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var result = Run(plugin, lyric).phonemes;
        Assert.Equal(new[] { cv, joinedGlide, final }, result.Select(p => p.phoneme));
        Assert.Equal(new[] { 0, 1, 2 }, result.Select(p => p.index!.Value));
        Assert.Equal(new[] { 0, 180, 360 }, result.Select(p => p.position));
        Assert.All(result, p => Assert.Null(p.error));
    }

    [Fact]
    public void ThreeSegmentsUseSeparateOverridesAndTailVcOnlyAtIndexTwo() {
        var singer = new Singer();
        singer.Aliases["せ"] = "せC4";
        singer.Aliases["e い8"] = "e い8C3";
        singer.Aliases["i k2"] = "i k2_softC5";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var attributes = new[] {
            new Phonemizer.PhonemeAttributes { index = 1, alternate = 8, toneShift = -12 },
            new Phonemizer.PhonemeAttributes { index = 2, alternate = 2, toneShift = 12, voiceColor = "soft" },
        };
        var result = Run(plugin, "sik", attributes).phonemes;
        Assert.Equal(new[] { "せC4", "e い8C3", "i k2_softC5" }, result.Select(p => p.phoneme));
        Assert.Contains(("e い8", 48, ""), singer.Requests);
        Assert.Contains(("i k2", 72, "soft"), singer.Requests);
        Assert.DoesNotContain(singer.Requests, r => r.Alias.StartsWith("e k"));
    }

    [Theory]
    [InlineData(480, 180, 360)] [InlineData(3, 1, 2)] [InlineData(30, 11, 23)]
    public void ThreeSegmentTimingIsDistinctAndWithinTheNote(int duration, int glidePosition, int finalPosition) {
        var singer = new Singer();
        foreach (string alias in new[] { "せ", "い", "ん" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var result = plugin.Process(new[] { new Phonemizer.Note { lyric = "sing", duration = duration, tone = 60 } },
            null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes;
        Assert.Equal(new[] { "せ", "い", "ん" }, result.Select(p => p.phoneme));
        Assert.Equal(new[] { 0, glidePosition, finalPosition }, result.Select(p => p.position));
    }

    [Fact]
    public void MissingGlideReportsFailureInsteadOfSilentlySkippingIt() {
        var singer = new Singer();
        singer.Aliases["せ"] = "せ";
        singer.Aliases["i k"] = "i k";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var failed = Assert.Single(Run(plugin, "sik").phonemes);
        Assert.NotNull(failed.error);
        Assert.Contains("segment 2", failed.error.Message);
        Assert.DoesNotContain(singer.Requests, r => r.Alias == "i k");
        Assert.Empty(plugin.Process(new[] { new Phonemizer.Note { lyric = "sik", duration = 2 } },
            null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes);
    }

    [Fact]
    public void FollowingNoteReconstructsIndexTwoStopWithoutInventingAVowel() {
        var singer = new Singer();
        singer.Aliases["i k2"] = "i k2C5";
        singer.Aliases["* ね"] = "* ね";
        singer.Aliases["e い"] = "e い";
        singer.Aliases["u ね"] = "u ね";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "sik", tone = 60, duration = 480,
            phonemeAttributes = new[] { new Phonemizer.PhonemeAttributes { index = 2, alternate = 2, toneShift = 12 } } };
        var result = plugin.Process(new[] { new Phonemizer.Note { lyric = "nei", tone = 60, duration = 480 } },
            previous, null, previous, null, Array.Empty<Phonemizer.Note>());
        Assert.Equal(new[] { "* ね", "e い" }, result.phonemes.Select(p => p.phoneme));
        Assert.DoesNotContain(singer.Requests, r => r.Alias is "u ね" or "e k2");
    }

    [Theory]
    [InlineData("sam", "ま")] [InlineData("sam", "- ま")]
    [InlineData("sap", "ま")] [InlineData("sap", "- ま")]
    [InlineData("jat", "ま")] [InlineData("jat", "- ま")]
    [InlineData("sik", "ま")] [InlineData("sik", "- ま")]
    public void ClosedCodaRestartsFollowingWordBeforeConnectedAliases(string previousLyric, string restart) {
        var singer = new Singer();
        foreach (string alias in new[] { restart, "n ま", "u ま", "o ま", "* ま" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = previousLyric, duration = 480, tone = 60 };
        var result = plugin.Process(new[] { new Phonemizer.Note { lyric = "maa", duration = 480, tone = 60 } },
            previous, null, previous, null, Array.Empty<Phonemizer.Note>());
        Assert.Equal(restart, Assert.Single(result.phonemes).phoneme);
        Assert.Null(result.phonemes[0].error);
        Assert.DoesNotContain(singer.Requests, r => r.Alias is "n ま" or "u ま" or "o ま" or "* ま");
    }

    [Theory]
    [InlineData("sam")] [InlineData("sap")] [InlineData("jat")] [InlineData("sik")]
    public void ClosedCodaRestartStillHonorsHintAndAttributes(string previousHint) {
        var singer = new Singer();
        singer.Aliases["- ね2"] = "- ね2_softC5";
        singer.Aliases["e い"] = "e い";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", phoneticHint = previousHint };
        var note = new Phonemizer.Note { lyric = "你", duration = 480, tone = 60,
            phonemeAttributes = new[] { new Phonemizer.PhonemeAttributes { index = 0, alternate = 2, toneShift = 12, voiceColor = "soft" } } };
        var result = plugin.Process(new[] { note }, previous, null, previous, null, Array.Empty<Phonemizer.Note>());
        Assert.Equal(new[] { "- ね2_softC5", "e い" }, result.phonemes.Select(p => p.phoneme));
        Assert.Contains(("- ね2", 72, "soft"), singer.Requests);
    }

    [Theory]
    [InlineData(480, 0, 120, 255, 390)]
    [InlineData(240, 0, 60, 127, 195)]
    [InlineData(4, 0, 1, 2, 3)]
    [InlineData(480, 240, 360, 495, 630)]
    public void SplitOnsetPlusSpecialRimeHasFourDistinctSegments(int duration, int extenderDuration,
        int vowelPosition, int glidePosition, int codaPosition) {
        var singer = new Singer();
        foreach (string alias in new[] { "ぐ", "u うぇ", "e い", "i k" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var notes = new List<Phonemizer.Note> { new() { lyric = "gwik", duration = duration, tone = 60 } };
        if (extenderDuration > 0) notes.Add(new() { lyric = "+", duration = extenderDuration, tone = 60 });
        var result = plugin.Process(notes.ToArray(), null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes;
        Assert.Equal(new[] { "ぐ", "u うぇ", "e い", "i k" }, result.Select(p => p.phoneme));
        Assert.Equal(new[] { 0, vowelPosition, glidePosition, codaPosition }, result.Select(p => p.position));
        Assert.Equal(new[] { 0, 1, 2, 3 }, result.Select(p => p.index!.Value));
        Assert.All(result, p => Assert.Null(p.error));
    }

    [Fact]
    public void SplitOnsetUsesActualTailIndexAndDoesNotDropMissingVowel() {
        var singer = new Singer();
        foreach (string alias in new[] { "く", "u うぇ", "e い", "i k3" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var attributes = new[] { new Phonemizer.PhonemeAttributes { index = 3, alternate = 3, toneShift = 12 } };
        Assert.Equal(new[] { "く", "u うぇ", "e い", "i k3" }, Run(plugin, "kwik", attributes).phonemes.Select(p => p.phoneme));
        Assert.Contains(("i k3", 72, ""), singer.Requests);
        singer.Aliases.Remove("u うぇ");
        var failed = Assert.Single(Run(plugin, "kwik", attributes).phonemes);
        Assert.NotNull(failed.error);
        Assert.Contains("segment 2", failed.error.Message);
    }

    [Fact]
    public void NativeOnsetIsNotReplacedWhenOnlyItsTailRecordingIsMissing() {
        var singer = new Singer();
        foreach (string alias in new[] { "ぐぉ", "ぐ", "u うぉ" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var failed = Assert.Single(Run(plugin, "gwong").phonemes);
        Assert.NotNull(failed.error);
        Assert.DoesNotContain(singer.Requests, r => r.Alias is "ぐ" or "u うぉ");
    }

    [Theory]
    [InlineData("caa", "ちゃ", null)] [InlineData("ci", "ち", null)]
    [InlineData("cyu", "ちゅ", null)] [InlineData("ce", "ちぇ", null)]
    [InlineData("co", "ちょ", null)] [InlineData("茶", "ちゃ", null)]
    [InlineData("caam", "ちゃ", "a m")] [InlineData("cap", "ちゃ", "a p")]
    [InlineData("cit", "ち", "i t")]
    [InlineData("syu", "す", null)] [InlineData("syu1", "す", null)]
    [InlineData("syut", "す", "u t")] [InlineData("syun", "す", "u ん")]
    public void COnsetAndSyuUseRequestedKanaAndRetainFinals(string lyric, string cv, string? tail) {
        var singer = new Singer();
        singer.Aliases[cv] = cv + "C4";
        singer.Aliases["しゅ"] = "しゅ";
        if (tail is not null) singer.Aliases[tail] = tail + "C4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var result = Run(plugin, lyric).phonemes;
        Assert.Equal(tail is null ? new[] { cv + "C4" } : new[] { cv + "C4", tail + "C4" }, result.Select(p => p.phoneme));
        Assert.All(result, p => Assert.Null(p.error));
        Assert.DoesNotContain(singer.Requests, r => r.Alias.Contains("しゅ"));
    }

    [Theory]
    [InlineData("cik", "ちぇ", "e い", "i k")]
    [InlineData("cing", "ちぇ", "e い", "i ん")]
    [InlineData("cuk", "ちょ", "o う", "u k")]
    [InlineData("cung", "ちょ", "o う", "u ん")]
    public void COnsetAlsoSupportsSpecialThreeSegmentRimes(string lyric, string cv, string glide, string tail) {
        var singer = new Singer();
        foreach (string alias in new[] { cv, glide, tail }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var result = Run(plugin, lyric).phonemes;
        Assert.Equal(new[] { cv, glide, tail }, result.Select(p => p.phoneme));
        Assert.Equal(new[] { 0, 180, 360 }, result.Select(p => p.position));
        Assert.All(result, p => Assert.Null(p.error));
    }

    [Fact]
    public void SyuNeverFallsBackToOldShuAndSyutRetainsCvFallback() {
        var singer = new Singer();
        singer.Aliases["しゅ"] = "しゅ";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        Assert.NotNull(Assert.Single(Run(plugin, "syu").phonemes).error);
        singer.Aliases["す"] = "す";
        singer.Aliases["と"] = "と";
        Assert.Equal(new[] { "す", "と" }, Run(plugin, "syut").phonemes.Select(p => p.phoneme));
        Assert.Contains(("u t", 60, ""), singer.Requests);
    }

    [Theory]
    [InlineData("gwaa", "a ぐ|u わ", "-60|0")]
    [InlineData("kwaa", "a く|u わ", "-60|0")]
    [InlineData("gwong", "a ぐ|u うぉ|o ん", "-60|0|360")]
    [InlineData("kwik", "a く|u うぇ|e い|i k", "-60|0|180|360")]
    public void SplitLabializedOnsetIsAnticipatedAndNucleusStartsAtZero(string lyric, string expectedAliases, string positions) {
        var expected = expectedAliases.Split('|');
        var singer = new Singer();
        foreach (string alias in expected) singer.Aliases[alias] = alias + "C4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = 480, tone = 60 };
        var current = new Phonemizer.Note { lyric = lyric, position = 480, duration = 480, tone = 60 };
        var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes;
        Assert.Equal(expected.Select(a => a + "C4"), result.Select(p => p.phoneme));
        Assert.Equal(positions.Split('|').Select(int.Parse), result.Select(p => p.position));
        Assert.Equal(Enumerable.Range(0, expected.Length), result.Select(p => p.index!.Value));
        Assert.All(result, p => Assert.Null(p.error));
        Assert.Equal(480, previous.duration);
    }

    [Theory]
    [InlineData(480, -60)] [InlineData(80, -40)] [InlineData(2, -1)] [InlineData(1, 0)]
    public void AnticipationIsBoundedByPreviousAvailableDuration(int previousDuration, int expectedPosition) {
        var singer = new Singer();
        singer.Aliases["a ぐ"] = "a ぐ";
        singer.Aliases["u わ"] = "u わ";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", position = 100, duration = previousDuration };
        var current = new Phonemizer.Note { lyric = "gwaa", position = 100 + previousDuration, duration = 480, tone = 60 };
        var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes;
        Assert.Equal(expectedPosition, result[0].position);
        Assert.Equal(expectedPosition < 0 ? 0 : 360, result[1].position);
        Assert.True(current.position + result[0].position >= previous.position);
    }

    [Fact]
    public void LastPreviousExtenderBoundsLeadAndCurrentExtendersRetainTailTiming() {
        var singer = new Singer();
        foreach (string alias in new[] { "a ぐ", "u うぇ", "e い", "i k" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = 480 };
        var lastExtender = new Phonemizer.Note { lyric = "+", position = 480, duration = 24 };
        var notes = new[] {
            new Phonemizer.Note { lyric = "gwik", tone = 60, position = 504, duration = 480 },
            new Phonemizer.Note { lyric = "+", tone = 60, position = 984, duration = 240 },
        };
        var result = plugin.Process(notes, previous, null, previous, null, new[] { previous, lastExtender }).phonemes;
        Assert.Equal(new[] { -12, 0, 270, 540 }, result.Select(p => p.position));
        Assert.All(result, p => Assert.Null(p.error));
    }

    [Fact]
    public void AnticipationLetsThreeInNoteSegmentsFitInThreeTicks() {
        var singer = new Singer();
        foreach (string alias in new[] { "a ぐ", "u うぇ", "e い", "i k" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = 480 };
        var current = new Phonemizer.Note { lyric = "gwik", tone = 60, position = 480, duration = 3 };
        var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes;
        Assert.Equal(new[] { -60, 0, 1, 2 }, result.Select(p => p.position));
        Assert.All(result, p => Assert.Null(p.error));
    }

    [Fact]
    public void NativeLabializedKanaKeepsItsExistingTiming() {
        var singer = new Singer();
        singer.Aliases["a ぐぉ"] = "a ぐぉ";
        singer.Aliases["o ん"] = "o ん";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = 480 };
        var current = new Phonemizer.Note { lyric = "gwong", position = 480, duration = 480, tone = 60 };
        var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes;
        Assert.Equal(new[] { "a ぐぉ", "o ん" }, result.Select(p => p.phoneme));
        Assert.Equal(new[] { 0, 360 }, result.Select(p => p.position));
    }

    [Theory]
    [InlineData(false, 480, 480)] // No adjacent neighbour, even if a previous note exists.
    [InlineData(true, 100, 480)] // Contradictory neighbour input actually leaves a gap.
    [InlineData(true, 480, 0)] // Do not cross the beginning of the part.
    public void NoUsablePreviousTailLeavesTheSplitAtItsExistingPositions(bool adjacent, int previousDuration, int currentPosition) {
        var singer = new Singer();
        foreach (string alias in new[] { "ぐ", "- ぐ", "a ぐ", "u わ" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = previousDuration };
        var current = new Phonemizer.Note { lyric = "gwaa", position = currentPosition, duration = 480, tone = 60 };
        var result = plugin.Process(new[] { current }, previous, null, adjacent ? previous : null, null, new[] { previous }).phonemes;
        Assert.Equal(new[] { 0, 360 }, result.Select(p => p.position));
        Assert.All(result, p => Assert.Null(p.error));
    }

    [Theory]
    [InlineData("sam")] [InlineData("sap")] [InlineData("jat")] [InlineData("sik")]
    public void AnticipatedOnsetStillUsesRestartAliasAfterClosedCoda(string previousLyric) {
        var singer = new Singer();
        singer.Aliases["- ぐ"] = "- ぐ";
        singer.Aliases["u わ"] = "u わ";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = previousLyric, position = 0, duration = 480 };
        var current = new Phonemizer.Note { lyric = "gwaa", position = 480, duration = 480, tone = 60 };
        var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes;
        Assert.Equal(new[] { "- ぐ", "u わ" }, result.Select(p => p.phoneme));
        Assert.Equal(new[] { -60, 0 }, result.Select(p => p.position));
    }

    [Theory]
    [InlineData("sai", "saai", "い")]
    [InlineData("sau", "saau", "う")]
    [InlineData("sam", "saam", "a m")]
    [InlineData("san", "saan", "ん")]
    [InlineData("sang", "saang", "ん")]
    [InlineData("sap", "saap", "a p")]
    [InlineData("sat", "saat", "a t")]
    [InlineData("sak", "saak", "a k")]
    public void ShortARimesUseOneThirdTwoThirdsButLongAaKeepsLegacyTiming(string lyric, string longLyric, string tail) {
        var singer = new Singer();
        singer.Aliases["さ"] = "さ";
        singer.Aliases[tail] = tail;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        foreach (var scenario in new[] { (480, 0, 160), (480, 240, 240), (3, 0, 1), (2, 0, 1), (5, 0, 1) }) {
            var notes = new List<Phonemizer.Note> {
                new() { lyric = lyric, duration = scenario.Item1, tone = 60 },
            };
            if (scenario.Item2 > 0) notes.Add(new() { lyric = "+", duration = scenario.Item2, tone = 60 });
            var result = plugin.Process(notes.ToArray(), null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes;
            Assert.Equal(new[] { "さ", tail }, result.Select(p => p.phoneme));
            Assert.Equal(new[] { 0, scenario.Item3 }, result.Select(p => p.position));
            Assert.All(result, p => Assert.Null(p.error));
        }
        Assert.Equal(new[] { 0, 360 }, Run(plugin, longLyric).phonemes.Select(p => p.position));
    }

    [Theory]
    [InlineData("sik", "せ", "い", "i k")]
    [InlineData("sing", "せ", "い", "ん")]
    [InlineData("suk", "そ", "う", "u k")]
    [InlineData("sung", "そ", "う", "ん")]
    public void SpecialRimesReserveAQuarterAndSplitRemainingVowelsEqually(string lyric, string cv, string glide, string tail) {
        var singer = new Singer();
        foreach (string alias in new[] { cv, glide, tail }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        foreach (var scenario in new[] { (480, 0, 180, 360), (480, 240, 270, 540),
            (960, 0, 360, 720), (30, 0, 11, 23), (5, 0, 2, 4), (3, 0, 1, 2) }) {
            var notes = new List<Phonemizer.Note> { new() { lyric = lyric, duration = scenario.Item1, tone = 60 } };
            if (scenario.Item2 > 0) notes.Add(new() { lyric = "+", duration = scenario.Item2, tone = 60 });
            var result = plugin.Process(notes.ToArray(), null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes;
            Assert.Equal(new[] { cv, glide, tail }, result.Select(p => p.phoneme));
            Assert.Equal(new[] { 0, scenario.Item3, scenario.Item4 }, result.Select(p => p.position));
            Assert.All(result, p => Assert.Null(p.error));
        }
    }

    [Theory]
    [InlineData(false, "0|240|320")]
    [InlineData(true, "-60|0|160")]
    public void ARimeRatioExcludesTheSplitGwOnset(bool anticipated, string positions) {
        var singer = new Singer();
        foreach (string alias in new[] { "ぐ", "a ぐ", "u わ", "a い" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = 480 };
        var current = new Phonemizer.Note { lyric = "gwai", position = 480, duration = 480, tone = 60 };
        var result = plugin.Process(new[] { current }, anticipated ? previous : null, null,
            anticipated ? previous : null, null, anticipated ? new[] { previous } : Array.Empty<Phonemizer.Note>()).phonemes;
        Assert.Equal(anticipated ? new[] { "a ぐ", "u わ", "a い" } : new[] { "ぐ", "u わ", "a い" }, result.Select(p => p.phoneme));
        Assert.Equal(positions.Split('|').Select(int.Parse), result.Select(p => p.position));
    }

    [Theory]
    [InlineData("ngaa", "a ん|n あ", "-60|0")]
    [InlineData("nge", "a ん|n え", "-60|0")]
    [InlineData("ngo", "a ん|n お", "-60|0")]
    [InlineData("ngit", "a ん|n い|i t", "-60|0|360")]
    [InlineData("ngam", "a ん|n あ|a m", "-60|0|160")]
    [InlineData("ngang", "a ん|n あ|a ん", "-60|0|160")]
    [InlineData("ngak", "a ん|n あ|a k", "-60|0|160")]
    [InlineData("ngaai", "a ん|n あ|a い", "-60|0|360")]
    [InlineData("牙", "a ん|n あ", "-60|0")]
    [InlineData("我", "a ん|n お", "-60|0")]
    public void NgOnsetUsesAnticipatedNasalAndZeroPositionVowel(string lyric, string sequence, string positions) {
        var expected = sequence.Split('|');
        var singer = new Singer();
        foreach (string alias in expected.Concat(new[] { "な", "に", "ぬ", "ね", "の" })) singer.Aliases[alias] = alias + "C4";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", duration = 480, position = 0 };
        var current = new Phonemizer.Note { lyric = lyric, duration = 480, position = 480, tone = 60 };
        var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes;
        Assert.Equal(expected.Select(a => a + "C4"), result.Select(p => p.phoneme));
        Assert.Equal(positions.Split('|').Select(int.Parse), result.Select(p => p.position));
        Assert.Equal(Enumerable.Range(0, expected.Length), result.Select(p => p.index!.Value));
        Assert.All(result, p => Assert.Null(p.error));
        Assert.DoesNotContain(singer.Requests, r => r.Alias is "な" or "に" or "ぬ" or "ね" or "の");
    }

    [Theory]
    [InlineData(480, true, 480, 480, "-60|0")]
    [InlineData(20, true, 20, 480, "-10|0")]
    [InlineData(1, true, 1, 480, "0|360")]
    [InlineData(480, false, 480, 480, "0|360")]
    [InlineData(480, true, 0, 480, "0|360")]
    [InlineData(480, true, 480, 1, "-60|0")]
    public void NgOnsetSharesSafeLeadLimitsAndSupportsShortCurrentNotes(int previousDuration, bool adjacent,
        int position, int duration, string positions) {
        var singer = new Singer();
        foreach (string alias in new[] { "ん", "a ん", "n あ" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = previousDuration };
        var current = new Phonemizer.Note { lyric = "ngaa", position = position, duration = duration, tone = 60 };
        var result = plugin.Process(new[] { current }, previous, null, adjacent ? previous : null, null, new[] { previous }).phonemes;
        Assert.Equal(2, result.Length);
        Assert.Equal(positions.Split('|').Select(int.Parse), result.Select(p => p.position));
        Assert.All(result, p => Assert.Null(p.error));
    }

    [Theory]
    [InlineData("ng")] [InlineData("ng5")]
    public void SyllabicNgStaysSingleAndIsNotAnticipated(string lyric) {
        var singer = new Singer();
        singer.Aliases["a ん"] = "a ん";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", duration = 480, position = 0 };
        var current = new Phonemizer.Note { lyric = lyric, duration = 480, position = 480, tone = 60 };
        var phoneme = Assert.Single(plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes);
        Assert.Equal("a ん", phoneme.phoneme);
        Assert.Equal(0, phoneme.position);
        Assert.Null(phoneme.error);
    }

    [Fact]
    public void MissingNgNasalOrVowelNeverFallsBackToNaRowOrDropsASegment() {
        var singer = new Singer();
        singer.Aliases["な"] = "な";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var failed = Assert.Single(Run(plugin, "ngaa").phonemes);
        Assert.NotNull(failed.error);
        Assert.Contains("segment 1", failed.error.Message);
        singer.Aliases["ん"] = "ん";
        failed = Assert.Single(Run(plugin, "ngaa").phonemes);
        Assert.NotNull(failed.error);
        Assert.Contains("segment 2", failed.error.Message);
    }

    [Fact]
    public void NgUsesPreviousLastExtenderAndItsVowelContextForFollowingNotes() {
        var singer = new Singer();
        foreach (string alias in new[] { "a ん", "n お", "o ね", "e い" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = 480 };
        var lastExtender = new Phonemizer.Note { lyric = "+", position = 480, duration = 24 };
        var nasal = new Phonemizer.Note { lyric = "ngo", position = 504, duration = 480, tone = 60 };
        var result = plugin.Process(new[] { nasal }, previous, null, previous, null, new[] { previous, lastExtender }).phonemes;
        Assert.Equal(new[] { -12, 0 }, result.Select(p => p.position));
        var following = new Phonemizer.Note { lyric = "nei", position = 984, duration = 480, tone = 60 };
        result = plugin.Process(new[] { following }, nasal, null, nasal, null, new[] { nasal }).phonemes;
        Assert.Equal(new[] { "o ね", "e い" }, result.Select(p => p.phoneme));
        Assert.All(result, p => Assert.Null(p.error));
    }

    [Theory]
    [InlineData("sam")] [InlineData("sap")] [InlineData("jat")] [InlineData("sik")]
    public void NgAfterClosedCodaUsesRestartNasal(string previousLyric) {
        var singer = new Singer();
        singer.Aliases["- ん"] = "- ん";
        singer.Aliases["n あ"] = "n あ";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = previousLyric, position = 0, duration = 480 };
        var current = new Phonemizer.Note { lyric = "ngaa", position = 480, duration = 480, tone = 60 };
        var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes;
        Assert.Equal(new[] { "- ん", "n あ" }, result.Select(p => p.phoneme));
        Assert.Equal(new[] { -60, 0 }, result.Select(p => p.position));
    }

    [Theory]
    [InlineData("m")] [InlineData("- m")]
    [InlineData("a m")] [InlineData("i m")] [InlineData("u m")]
    [InlineData("e m")] [InlineData("o m")]
    public void SyllabicMUsesNativeOrVcBeforeJapaneseNasal(string alias) {
        var singer = new Singer();
        singer.Aliases[alias] = alias + "C4";
        singer.Aliases["ん"] = "ん";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        foreach (string lyric in new[] { "m", "m4", " M4 " }) {
            var phoneme = Assert.Single(Run(plugin, lyric).phonemes);
            Assert.Equal(alias + "C4", phoneme.phoneme);
            Assert.Equal(0, phoneme.index);
            Assert.Equal(0, phoneme.position);
            Assert.Null(phoneme.error);
        }
        Assert.DoesNotContain(singer.Requests, r => r.Alias is "m4" or "ん");
    }

    [Fact]
    public void BareSyllabicMPrecedesAllVcVariants() {
        var singer = new Singer();
        foreach (string alias in new[] { "m", "- m", "a m", "i m", "u m", "e m", "o m", "ん" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        Assert.Equal("m", Assert.Single(Run(plugin, "m4").phonemes).phoneme);
        Assert.Equal(("m", 60, ""), Assert.Single(singer.Requests));
    }

    [Theory]
    [InlineData("maa", "a m")] [InlineData("nei", "i m")]
    [InlineData("syu", "u m")] [InlineData("ce", "e m")]
    [InlineData("ngo", "o m")] [InlineData("ng5", "- m")]
    public void SyllabicMVcPrefersActualPreviousVowel(string previousLyric, string expected) {
        var singer = new Singer();
        foreach (string alias in new[] { "- m", "a m", "i m", "u m", "e m", "o m", "ん" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var previous = new Phonemizer.Note { lyric = previousLyric, position = 0, duration = 480, tone = 60 };
        var current = new Phonemizer.Note { lyric = "m4", position = 480, duration = 480, tone = 60 };
        var phoneme = Assert.Single(plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes);
        Assert.Equal(expected, phoneme.phoneme);
        Assert.Equal(0, phoneme.position);
        Assert.Null(phoneme.error);
        Assert.DoesNotContain(singer.Requests, r => r.Alias == "n m");
    }

    [Fact]
    public void SyllabicMFallsBackToNasalAndReportsMissingAllCandidates() {
        var singer = new Singer();
        singer.Aliases["ん"] = "ん";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        Assert.Equal("ん", Assert.Single(Run(plugin, "m4").phonemes).phoneme);
        foreach (string alias in new[] { "m", "- m", "a m", "i m", "u m", "e m", "o m" })
            Assert.Contains((alias, 60, ""), singer.Requests);
        singer.Aliases.Clear();
        var failed = Assert.Single(Run(plugin, "m4").phonemes);
        Assert.NotNull(failed.error);
        Assert.Contains("m, - m, a m, i m, u m, e m, o m", failed.error.Message);
    }

    [Fact]
    public void SyllabicMAppliesIndexZeroOverridesAndPreservesFollowingNasalContext() {
        var singer = new Singer();
        singer.Aliases["m2"] = "m2_softC5";
        singer.Aliases["n ね"] = "n ね";
        singer.Aliases["e い"] = "e い";
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        var attributes = new[] { new Phonemizer.PhonemeAttributes { index = 0, alternate = 2, toneShift = 12, voiceColor = "soft" } };
        var phoneme = Assert.Single(Run(plugin, "m4", attributes).phonemes);
        Assert.Equal("m2_softC5", phoneme.phoneme);
        Assert.Equal(0, phoneme.position);
        Assert.Contains(("m2", 72, "soft"), singer.Requests);
        var previous = new Phonemizer.Note { lyric = "m4", position = 0, duration = 480 };
        var current = new Phonemizer.Note { lyric = "nei", position = 480, duration = 480, tone = 60 };
        var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous });
        Assert.Equal(new[] { "n ね", "e い" }, result.phonemes.Select(p => p.phoneme));
    }

    [Fact]
    public void NativeSyllabicMDoesNotChangeCodaMOrSyllabicNg() {
        var singer = new Singer();
        foreach (string alias in new[] { "m", "さ", "a m", "ん" }) singer.Aliases[alias] = alias;
        var plugin = new CantoneseToJapanesePhonemizer();
        plugin.SetSinger(singer);
        Assert.Equal(new[] { "さ", "a m" }, Run(plugin, "sam").phonemes.Select(p => p.phoneme));
        Assert.DoesNotContain(singer.Requests, r => r.Alias == "m");
        singer.Requests.Clear();
        Assert.Equal("ん", Assert.Single(Run(plugin, "ng5").phonemes).phoneme);
        Assert.DoesNotContain(singer.Requests, r => r.Alias == "m");
    }

}
