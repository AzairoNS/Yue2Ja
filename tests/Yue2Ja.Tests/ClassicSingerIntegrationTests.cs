using System.Text;
using OpenUtau.Api;
using OpenUtau.Classic;
using Xunit;

namespace Yue2Ja.Tests;

public class ClassicSingerIntegrationTests {
    [Theory]
    [InlineData("ま")]
    [InlineData("- ま")]
    public void DiskVoicebankReturnsExistingCvAndRejectsMissingRecording(string alias) {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string directory = Path.Combine(Path.GetTempPath(), "Yue2Ja-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            File.WriteAllText(Path.Combine(directory, "character.txt"), "name=Yue2Ja test\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(directory, "character.yaml"), "text_file_encoding: utf-8\n", new UTF8Encoding(false));
            // Valid PCM fixture: file presence is checked by VoicebankLoader (IsTest remains false).
            WritePcmFixture(Path.Combine(directory, "ma.wav"));
            File.WriteAllText(Path.Combine(directory, "oto.ini"),
                $"ma.wav={alias},0,100,-400,50,20\nma.wav=ね,0,100,-400,50,20\nma.wav=い,0,100,-400,50,20\nma.wav=ぐぉ,0,100,-400,50,20\nma.wav=ん,0,100,-400,50,20\nma.wav=ぞ,0,100,-400,50,20\nmissing.wav=く,0,100,-400,50,20\n", new UTF8Encoding(false));
            var voicebank = new Voicebank { File = Path.Combine(directory, "character.txt"), BasePath = directory };
            VoicebankLoader.LoadVoicebank(voicebank);
            using var singer = new ClassicSinger(voicebank);
            singer.EnsureLoaded();
            Assert.True(singer.Loaded);
            Assert.True(singer.TryGetMappedOto(alias, 60, "", out var oto));
            Assert.True(File.Exists(oto.File));
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            Phonemizer.Result Process(string lyric) => plugin.Process(
                new[] { new Phonemizer.Note { lyric = lyric, tone = 60, duration = 480 } },
                null, null, null, null, Array.Empty<Phonemizer.Note>());
            foreach (string lyric in new[] { "媽", "妈", "maa", "maa1", "maa6", "maa7" }) {
                var phoneme = Assert.Single(Process(lyric).phonemes);
                Assert.Equal(oto.Alias, phoneme.phoneme);
            }
            foreach (string lyric in new[] { "你", "nei", "nei5", "光", "gwong", "gwong2" }) {
                var result = Process(lyric).phonemes;
                Assert.Equal(lyric is "你" or "nei" or "nei5" ? new[] { "ね", "い" } : new[] { "ぐぉ", "ん" },
                    result.Select(p => p.phoneme));
                Assert.Equal(new[] { 0, 360 }, result.Select(p => p.position));
                foreach (var phoneme in result) {
                    Assert.True(singer.TryGetMappedOto(phoneme.phoneme, 60, "", out var segmentOto));
                    Assert.True(File.Exists(segmentOto.File));
                }
            }
            Assert.True(singer.TryGetMappedOto("ぞ", 60, "", out _));
            Assert.False(singer.TryGetMappedOto("く", 60, "", out _));
            Assert.NotNull(Assert.Single(Process("zoek3").phonemes).error);
        } finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData(false)] [InlineData(true)]
    public void ContiguousHanziNotesWorkWithOnlyConnectedOrWildcardAliases(bool wildcard) {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string directory = Path.Combine(Path.GetTempPath(), "Yue2Ja-vcv-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            File.WriteAllText(Path.Combine(directory, "character.txt"), "name=VCV fixture\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(directory, "character.yaml"), "text_file_encoding: utf-8\n", new UTF8Encoding(false));
            WritePcmFixture(Path.Combine(directory, "sample.wav"));
            var aliases = wildcard ? new[] { "- ま", "* ね", "* い", "* ぐぉ", "* ん" }
                : new[] { "- ま", "a ね", "e い", "i ぐぉ", "o ん" };
            File.WriteAllLines(Path.Combine(directory, "oto.ini"),
                aliases.Select(a => $"sample.wav={a},0,100,-400,50,20"), new UTF8Encoding(false));
            var bank = new Voicebank { File = Path.Combine(directory, "character.txt"), BasePath = directory };
            VoicebankLoader.LoadVoicebank(bank);
            using var singer = new ClassicSinger(bank);
            singer.EnsureLoaded();
            Assert.True(singer.Loaded);
            foreach (string cv in new[] { "ま", "ね", "い", "ぐぉ", "ん" })
                Assert.False(singer.TryGetMappedOto(cv, 60, "", out _));
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var groups = new[] { "媽", "你", "光" }.Select((lyric, i) => new[] {
                new Phonemizer.Note { lyric = lyric, tone = 60, position = i * 480, duration = 480 },
            }).ToArray();
            plugin.SetUp(groups, null!, null!);
            var results = groups.Select((g, i) => plugin.Process(g, i == 0 ? null : groups[i - 1][0],
                null, i == 0 ? null : groups[i - 1][0], null, i == 0 ? Array.Empty<Phonemizer.Note>() : groups[i - 1])).ToArray();
            Assert.Equal(new[] { aliases[0] }, results[0].phonemes.Select(p => p.phoneme));
            Assert.Equal(new[] { aliases[1], aliases[2] }, results[1].phonemes.Select(p => p.phoneme));
            Assert.Equal(new[] { aliases[3], aliases[4] }, results[2].phonemes.Select(p => p.phoneme));
            foreach (var phoneme in results.SelectMany(r => r.phonemes)) {
                Assert.Null(phoneme.error);
                Assert.True(singer.TryGetMappedOto(phoneme.phoneme, 60, "", out var oto));
                Assert.True(File.Exists(oto.File));
            }
        } finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("sam", "さ", "a", "m", "ん", false, true)]
    [InlineData("sap", "さ", "a", "p", "ぷ", false, true)]
    [InlineData("jat", "や", "a", "t", "と", false, true)]
    [InlineData("sak", "さ", "a", "k", "く", false, true)]
    [InlineData("sam", "さ", "a", "m", "ん", true, true)]
    [InlineData("sap", "さ", "a", "p", "ぷ", true, true)]
    [InlineData("jat", "や", "a", "t", "と", true, true)]
    [InlineData("sak", "さ", "a", "k", "く", true, true)]
    [InlineData("sam", "さ", "a", "m", "ん", true, false)]
    [InlineData("sap", "さ", "a", "p", "ぷ", true, false)]
    [InlineData("jat", "や", "a", "t", "と", true, false)]
    [InlineData("sak", "さ", "a", "k", "く", true, false)]
    public void DiskCvvcUsesPresampPadsAndResetsOnSingerChange(string lyric, string cv, string vowel,
        string consonant, string fallback, bool customPad, bool includeVc) {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string directory = Path.Combine(Path.GetTempPath(), "Yue2Ja-cvvc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            File.WriteAllText(Path.Combine(directory, "character.txt"), "name=CVVC fixture\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(directory, "character.yaml"), "text_file_encoding: utf-8\n", new UTF8Encoding(false));
            if (customPad) File.WriteAllText(Path.Combine(directory, "presamp.ini"),
                "[ALIAS]\nVCPAD=_\nVCVPAD=~\n", new UTF8Encoding(false));
            string vc = vowel + (customPad ? "_" : " ") + consonant;
            string vcv = vowel + (customPad ? "~" : " ") + fallback;
            WritePcmFixture(Path.Combine(directory, "sample.wav"));
            File.WriteAllLines(Path.Combine(directory, "oto.ini"),
                new[] { cv, vc, vcv, fallback }.Where(a => includeVc || a != vc).Select(a => $"sample.wav={a},0,100,-400,50,20"), new UTF8Encoding(false));
            var bank = new Voicebank { File = Path.Combine(directory, "character.txt"), BasePath = directory };
            VoicebankLoader.LoadVoicebank(bank);
            using var singer = new ClassicSinger(bank);
            singer.EnsureLoaded();
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var result = plugin.Process(new[] { new Phonemizer.Note { lyric = lyric, tone = 60, duration = 480 } },
                null, null, null, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(new[] { cv, includeVc ? vc : vcv }, result.phonemes.Select(p => p.phoneme));
            foreach (var phoneme in result.phonemes) {
                Assert.Null(phoneme.error);
                Assert.True(singer.TryGetMappedOto(phoneme.phoneme, 60, "", out var oto));
                Assert.True(File.Exists(oto.File));
            }
            // Switching to a singer without presamp must not retain custom separators.
            plugin.SetSinger(new SpacePadSinger());
            var resetResult = plugin.Process(new[] { new Phonemizer.Note { lyric = "sap", tone = 60, duration = 480 } },
                null, null, null, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(new[] { "さ", "a p" }, resetResult.phonemes.Select(p => p.phoneme));
        } finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    private sealed class SpacePadSinger : OpenUtau.Core.Ustx.USinger {
        public override bool TryGetMappedOto(string alias, int tone, string color, out OpenUtau.Core.Ustx.UOto oto) {
            oto = OpenUtau.Core.Ustx.UOto.OfDummy(alias);
            return alias is "さ" or "a p";
        }
    }

    [Theory]
    [InlineData("sik", "せ", "e い", "i k")]
    [InlineData("sing", "せ", "e い", "i ん")]
    [InlineData("suk", "そ", "o う", "u k")]
    [InlineData("sung", "そ", "o う", "u ん")]
    [InlineData("gwik", "ぐぇ", "e い", "i k")]
    [InlineData("kwik", "くぇ", "e い", "i k")]
    public void DiskVoicebankSupportsThreeSegmentsAndLabializedOnsets(string lyric, string cv, string glide, string final) {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string directory = Path.Combine(Path.GetTempPath(), "Yue2Ja-three-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            File.WriteAllText(Path.Combine(directory, "character.txt"), "name=three segment fixture\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(directory, "character.yaml"), "text_file_encoding: utf-8\n", new UTF8Encoding(false));
            WritePcmFixture(Path.Combine(directory, "sample.wav"));
            // Only connected glide/tail recordings: plain い/う/ん/く are unavailable.
            File.WriteAllLines(Path.Combine(directory, "oto.ini"),
                new[] { "- " + cv, glide, final, "げ", "け", "i く", "u く" }
                    .Select(a => $"sample.wav={a},0,100,-400,50,20"), new UTF8Encoding(false));
            var bank = new Voicebank { File = Path.Combine(directory, "character.txt"), BasePath = directory };
            VoicebankLoader.LoadVoicebank(bank);
            using var singer = new ClassicSinger(bank);
            singer.EnsureLoaded();
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var result = plugin.Process(new[] { new Phonemizer.Note { lyric = lyric, tone = 60, duration = 480 } },
                null, null, null, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(new[] { "- " + cv, glide, final }, result.phonemes.Select(p => p.phoneme));
            Assert.Equal(new[] { 0, 180, 360 }, result.phonemes.Select(p => p.position));
            foreach (var phoneme in result.phonemes) {
                Assert.Null(phoneme.error);
                Assert.True(singer.TryGetMappedOto(phoneme.phoneme, 60, "", out var oto));
                Assert.True(File.Exists(oto.File));
            }
        } finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Theory]
    [InlineData("sam")] [InlineData("sap")] [InlineData("jat")] [InlineData("sik")]
    public void DiskVcCodaCanBeFollowedByStartOnlyRecording(string previousLyric) {
        WithDiskBank(new[] { "- さ", "- や", "- せ", "e い", "a m", "a p", "a t", "i k", "- ま" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var previous = new Phonemizer.Note { lyric = previousLyric, tone = 60, duration = 480 };
            var first = plugin.Process(new[] { previous }, null, null, null, null, Array.Empty<Phonemizer.Note>());
            Assert.All(first.phonemes, p => Assert.Null(p.error));
            Assert.True(first.phonemes.Length >= 2);
            var next = plugin.Process(new[] { new Phonemizer.Note { lyric = "maa", tone = 60, duration = 480, position = 480 } },
                previous, null, previous, null, new[] { previous });
            Assert.Equal("- ま", Assert.Single(next.phonemes).phoneme);
            Assert.Null(next.phonemes[0].error);
        });
    }

    [Theory]
    [InlineData("gwaa", "ぐ|u わ")]
    [InlineData("gwi", "ぐ|u うぃ")]
    [InlineData("gwe", "ぐ|u うぇ")]
    [InlineData("gwong", "ぐ|u うぉ|o ん")]
    [InlineData("kwaa", "く|u わ")]
    [InlineData("kwok", "く|u うぉ|o k")]
    [InlineData("gwik", "ぐ|u うぇ|e い|i k")]
    [InlineData("kwik", "く|u うぇ|e い|i k")]
    public void DiskBankWithoutNativeLabializedKanaUsesFullSplitSequence(string lyric, string expectedAliases) {
        var expected = expectedAliases.Split('|');
        WithDiskBank(expected.Concat(new[] { "が", "ぎ", "げ", "ご", "か", "き", "け", "こ" }), singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var result = plugin.Process(new[] { new Phonemizer.Note { lyric = lyric, tone = 60, duration = 480 } },
                null, null, null, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(expected, result.phonemes.Select(p => p.phoneme));
            Assert.Equal(result.phonemes.Length, result.phonemes.Select(p => p.position).Distinct().Count());
            foreach (var phoneme in result.phonemes) {
                Assert.Null(phoneme.error);
                Assert.True(singer.TryGetMappedOto(phoneme.phoneme, 60, "", out var oto));
                Assert.True(File.Exists(oto.File));
            }
        });
    }

    [Theory]
    [InlineData("caa", "- ちゃ")]
    [InlineData("ci", "- ち")]
    [InlineData("cyu", "- ちゅ")]
    [InlineData("ce", "- ちぇ")]
    [InlineData("co", "- ちょ")]
    [InlineData("茶", "- ちゃ")]
    [InlineData("cit", "- ち|i t")]
    [InlineData("cik", "- ちぇ|e い|i k")]
    [InlineData("syu", "- す")]
    [InlineData("syut", "- す|u t")]
    [InlineData("syun", "- す|u ん")]
    public void DiskBankUsesChaRowAndSuIncludingConnectedCodas(string lyric, string expectedAliases) {
        var expected = expectedAliases.Split('|');
        WithDiskBank(expected.Concat(new[] { "しゅ", "- しゅ" }), singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var result = plugin.Process(new[] { new Phonemizer.Note { lyric = lyric, tone = 60, duration = 480 } },
                null, null, null, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(expected, result.phonemes.Select(p => p.phoneme));
            foreach (var phoneme in result.phonemes) {
                Assert.Null(phoneme.error);
                Assert.True(singer.TryGetMappedOto(phoneme.phoneme, 60, "", out var oto));
                Assert.True(File.Exists(oto.File));
            }
        });
    }

    private const string MixedColorConfiguration = """
text_file_encoding: utf-8
subbanks:
- color: ""
  prefix: ""
  suffix: ""
  tone_ranges: [C1-B7]
- color: CV
  prefix: ""
  suffix: _CV
  tone_ranges: [C1-B7]
- color: VCV
  prefix: ""
  suffix: _VCV
  tone_ranges: [C1-B7]
- color: CVVC
  prefix: ""
  suffix: _CVVC
  tone_ranges: [C1-B7]
""";

    [Theory]
    [InlineData("CV", "ね_CV", "い_CV")]
    [InlineData("VCV", "a ね_VCV", "e い_VCV")]
    [InlineData("missing-color", "a ね", "e い")]
    [InlineData("", "a ね", "e い")]
    public void SelectedColorPrecedesAliasOrderAndMissingColorStillFallsBack(string color, string onset, string tail) {
        WithDiskBank(new[] { "a ね", "e い", "ね_CV", "い_CV", "a ね_VCV", "e い_VCV" }, singer => {
            // Prove the host API reports success even though this is a default-color fallback.
            Assert.True(singer.TryGetMappedOto("a ね", 60, "CV", out var hostFallback));
            Assert.Equal("a ね", hostFallback.Alias);
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var note = new Phonemizer.Note { lyric = "nei", duration = 480, tone = 60,
                phonemeAttributes = new[] {
                    new Phonemizer.PhonemeAttributes { index = 0, voiceColor = color },
                    new Phonemizer.PhonemeAttributes { index = 1, voiceColor = color },
                } };
            var previous = new Phonemizer.Note { lyric = "maa" };
            var result = plugin.Process(new[] { note }, previous, null, previous, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(new[] { onset, tail }, result.phonemes.Select(p => p.phoneme));
            Assert.All(result.phonemes, p => Assert.Null(p.error));
        }, MixedColorConfiguration);
    }

    [Theory]
    [InlineData("CV", "さ_CV", "ん_CV")]
    [InlineData("VCV", "さ_VCV", "a ん_VCV")]
    [InlineData("CVVC", "さ_CVVC", "a m_CVVC")]
    public void SelectedColorAlsoPrecedesVcCodaPriority(string color, string onset, string tail) {
        WithDiskBank(new[] { "さ", "a m", "さ_CV", "ん_CV", "さ_VCV", "a ん_VCV", "さ_CVVC", "a m_CVVC" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var note = new Phonemizer.Note { lyric = "sam", duration = 480, tone = 60,
                phonemeAttributes = new[] {
                    new Phonemizer.PhonemeAttributes { index = 0, voiceColor = color },
                    new Phonemizer.PhonemeAttributes { index = 1, voiceColor = color },
                } };
            var result = plugin.Process(new[] { note }, null, null, null, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(new[] { onset, tail }, result.phonemes.Select(p => p.phoneme));
        }, MixedColorConfiguration);
    }

    [Theory]
    [InlineData(null, "い_CV")]
    [InlineData("VCV", "e い_VCV")]
    [InlineData("", "e い")]
    public void TrackColorIsInheritedUnlessPerSegmentColorOverridesIt(string? tailColor, string expectedTail) {
        WithDiskBank(new[] { "a ね", "e い", "ね_CV", "い_CV", "e い_VCV" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var track = new OpenUtau.Core.Ustx.UTrack("color test") {
                VoiceColorExp = new OpenUtau.Core.Ustx.UExpressionDescriptor("voice color", "clr", false,
                    new[] { "", "CV", "VCV" }) { CustomDefaultValue = 1 },
            };
            var note = new Phonemizer.Note { lyric = "nei", duration = 480, tone = 60,
                phonemeAttributes = new[] { new Phonemizer.PhonemeAttributes { index = 1, voiceColor = tailColor } } };
            plugin.SetUp(new[] { new[] { note } }, new OpenUtau.Core.Ustx.UProject(), track);
            var previous = new Phonemizer.Note { lyric = "maa" };
            var result = plugin.Process(new[] { note }, previous, null, previous, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(new[] { "ね_CV", expectedTail }, result.phonemes.Select(p => p.phoneme));
        }, MixedColorConfiguration);
    }

    [Fact]
    public void SelectedColorBaseAliasBeatsOtherColorAlternateWithTailOverrides() {
        WithDiskBank(new[] { "さ_CVVC", "a m2", "ん_CV" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var note = new Phonemizer.Note { lyric = "sam", duration = 480, tone = 60,
                phonemeAttributes = new[] {
                    new Phonemizer.PhonemeAttributes { index = 1, voiceColor = "CV", alternate = 2, toneShift = 12 },
                    new Phonemizer.PhonemeAttributes { index = 0, voiceColor = "CVVC" },
                } };
            var result = plugin.Process(new[] { note }, null, null, null, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(new[] { "さ_CVVC", "ん_CV" }, result.phonemes.Select(p => p.phoneme));
        }, MixedColorConfiguration);
    }

    [Fact]
    public void SelectedColorSplitOnsetBeatsOtherColorNativeKana() {
        WithDiskBank(new[] { "ぐぉ", "ぐ_CV", "うぉ_CV", "ん_CV" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var note = new Phonemizer.Note { lyric = "gwong", duration = 480, tone = 60,
                phonemeAttributes = Enumerable.Range(0, 3).Select(i => new Phonemizer.PhonemeAttributes { index = i, voiceColor = "CV" }).ToArray() };
            var result = plugin.Process(new[] { note }, null, null, null, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(new[] { "ぐ_CV", "うぉ_CV", "ん_CV" }, result.phonemes.Select(p => p.phoneme));
        }, MixedColorConfiguration);
    }

    [Theory]
    [InlineData(0, "ま_HIGH")]
    [InlineData(-24, "a ま_LOW")]
    public void ExactColorPassChecksShiftedPitchRangeAndPrefixSuffix(int shift, string expected) {
        const string configuration = """
text_file_encoding: utf-8
subbanks:
- color: ""
  prefix: ""
  suffix: ""
  tone_ranges: [C1-B7]
- color: CV
  prefix: ""
  suffix: _LOW
  tone_ranges: [C1-B3]
- color: CV
  prefix: ""
  suffix: _HIGH
  tone_ranges: [C4-B7]
""";
        WithDiskBank(new[] { "a ま", "a ま_LOW", "ま_HIGH" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var note = new Phonemizer.Note { lyric = "maa", duration = 480, tone = 60,
                phonemeAttributes = new[] { new Phonemizer.PhonemeAttributes { index = 0, voiceColor = "CV", toneShift = shift } } };
            var previous = new Phonemizer.Note { lyric = "maa" };
            var result = plugin.Process(new[] { note }, previous, null, previous, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal(expected, Assert.Single(result.phonemes).phoneme);
            Assert.Null(result.phonemes[0].error);
        }, configuration);
    }

    [Fact]
    public void SelectedColorSupportsBothPrefixAndSuffix() {
        const string configuration = """
text_file_encoding: utf-8
subbanks:
- color: ""
  prefix: ""
  suffix: ""
  tone_ranges: [C1-B7]
- color: my-cv-color
  prefix: cv_
  suffix: _C4
  tone_ranges: [C1-B7]
""";
        WithDiskBank(new[] { "a ま", "cv_ま_C4" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var note = new Phonemizer.Note { lyric = "maa", duration = 480, tone = 60,
                phonemeAttributes = new[] { new Phonemizer.PhonemeAttributes { index = 0, voiceColor = "my-cv-color" } } };
            var previous = new Phonemizer.Note { lyric = "maa" };
            var result = plugin.Process(new[] { note }, previous, null, previous, null, Array.Empty<Phonemizer.Note>());
            Assert.Equal("cv_ま_C4", Assert.Single(result.phonemes).phoneme);
            Assert.Null(result.phonemes[0].error);
        }, configuration);
    }

    [Theory]
    [InlineData("gwaa", "a ぐ|u わ", "-60|0")]
    [InlineData("kwaa", "a く|u わ", "-60|0")]
    [InlineData("gwong", "a ぐ|u うぉ|o ん", "-60|0|360")]
    [InlineData("kwik", "a く|u うぇ|e い|i k", "-60|0|180|360")]
    public void DiskSplitOnsetOccupiesPreviousTailAndVowelStartsCurrentNote(string lyric, string aliasList, string positions) {
        var expected = aliasList.Split('|');
        WithDiskBank(expected, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = 480, tone = 60 };
            var current = new Phonemizer.Note { lyric = lyric, position = 480, duration = 480, tone = 60 };
            var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous });
            Assert.Equal(expected, result.phonemes.Select(p => p.phoneme));
            Assert.Equal(positions.Split('|').Select(int.Parse), result.phonemes.Select(p => p.position));
            Assert.Equal(420, current.position + result.phonemes[0].position);
            Assert.Equal(480, current.position + result.phonemes[1].position);
            foreach (var phoneme in result.phonemes) {
                Assert.Null(phoneme.error);
                Assert.True(singer.TryGetMappedOto(phoneme.phoneme, 60, "", out var oto));
                Assert.True(File.Exists(oto.File));
            }
        });
    }

    [Fact]
    public void SelectedColorAndIndexedAttributesRemainOnAnticipatedSplitOnset() {
        WithDiskBank(new[] { "ぐぉ", "a ぐ2_CV", "うぉ_CV", "ん_CV" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var current = new Phonemizer.Note { lyric = "gwong", tone = 60, position = 480, duration = 480,
                phonemeAttributes = new[] {
                    new Phonemizer.PhonemeAttributes { index = 0, voiceColor = "CV", alternate = 2, toneShift = 12 },
                    new Phonemizer.PhonemeAttributes { index = 1, voiceColor = "CV" },
                    new Phonemizer.PhonemeAttributes { index = 2, voiceColor = "CV" },
                } };
            var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = 480 };
            var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes;
            Assert.Equal(new[] { "a ぐ2_CV", "うぉ_CV", "ん_CV" }, result.Select(p => p.phoneme));
            Assert.Equal(new[] { -60, 0, 360 }, result.Select(p => p.position));
            Assert.Equal(new[] { 0, 1, 2 }, result.Select(p => p.index!.Value));
            Assert.All(result, p => Assert.Null(p.error));
        }, MixedColorConfiguration);
    }

    [Theory]
    [InlineData("sam", "さ|a m", "0|160")]
    [InlineData("sat", "さ|a t", "0|160")]
    [InlineData("sik", "せ|e い|i k", "0|180|360")]
    [InlineData("sing", "せ|e い|i ん", "0|180|360")]
    [InlineData("suk", "そ|o う|u k", "0|180|360")]
    [InlineData("sung", "そ|o う|u ん", "0|180|360")]
    public void DiskAliasSequencesUseRequestedRimeRatios(string lyric, string aliasList, string positions) {
        var expected = aliasList.Split('|');
        WithDiskBank(expected, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var result = plugin.Process(new[] { new Phonemizer.Note { lyric = lyric, tone = 60, duration = 480 } },
                null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes;
            Assert.Equal(expected, result.Select(p => p.phoneme));
            Assert.Equal(positions.Split('|').Select(int.Parse), result.Select(p => p.position));
            foreach (var phoneme in result) {
                Assert.Null(phoneme.error);
                Assert.True(singer.TryGetMappedOto(phoneme.phoneme, 60, "", out var oto));
                Assert.True(File.Exists(oto.File));
            }
        });
    }

    [Theory]
    [InlineData("ngaa", "a ん|n あ", "-60|0")]
    [InlineData("牙", "a ん|n あ", "-60|0")]
    [InlineData("nge", "a ん|n え", "-60|0")]
    [InlineData("ngo", "a ん|n お", "-60|0")]
    [InlineData("我", "a ん|n お", "-60|0")]
    [InlineData("ngit", "a ん|n い|i t", "-60|0|360")]
    [InlineData("ngat", "a ん|n あ|a t", "-60|0|160")]
    [InlineData("ngak", "a ん|n あ|a k", "-60|0|160")]
    [InlineData("ngaai", "a ん|n あ|a い", "-60|0|360")]
    public void DiskNgOnsetUsesNasalBeforeCurrentVowelInsteadOfNaRow(string lyric, string aliasList, string positions) {
        var expected = aliasList.Split('|');
        WithDiskBank(expected.Concat(new[] { "な", "に", "ね", "の" }), singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = 480, tone = 60 };
            var current = new Phonemizer.Note { lyric = lyric, position = 480, duration = 480, tone = 60 };
            var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes;
            Assert.Equal(expected, result.Select(p => p.phoneme));
            Assert.Equal(positions.Split('|').Select(int.Parse), result.Select(p => p.position));
            foreach (var phoneme in result) {
                Assert.Null(phoneme.error);
                Assert.True(singer.TryGetMappedOto(phoneme.phoneme, 60, "", out var oto));
                Assert.True(File.Exists(oto.File));
            }
        });
    }

    [Fact]
    public void NgOnsetRetainsVoiceColorAndIndependentNasalVowelAndCodaAttributes() {
        WithDiskBank(new[] { "a ん", "n あ", "a t", "な_CV", "a ん2_CV", "あ_CV", "a t3_CV" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var previous = new Phonemizer.Note { lyric = "maa", position = 0, duration = 480, tone = 60 };
            var current = new Phonemizer.Note { lyric = "ngat", position = 480, duration = 480, tone = 60,
                phonemeAttributes = new[] {
                    new Phonemizer.PhonemeAttributes { index = 0, voiceColor = "CV", alternate = 2, toneShift = 12 },
                    new Phonemizer.PhonemeAttributes { index = 1, voiceColor = "CV" },
                    new Phonemizer.PhonemeAttributes { index = 2, voiceColor = "CV", alternate = 3, toneShift = -12 },
                } };
            var result = plugin.Process(new[] { current }, previous, null, previous, null, new[] { previous }).phonemes;
            Assert.Equal(new[] { "a ん2_CV", "あ_CV", "a t3_CV" }, result.Select(p => p.phoneme));
            Assert.Equal(new[] { -60, 0, 160 }, result.Select(p => p.position));
            Assert.All(result, p => Assert.Null(p.error));
        }, MixedColorConfiguration);
    }

    [Theory]
    [InlineData("m")] [InlineData("- m")]
    [InlineData("a m")] [InlineData("i m")] [InlineData("u m")]
    [InlineData("e m")] [InlineData("o m")]
    public void DiskSyllabicMNativeAndVcRecordingsPrecedeNasalFallback(string alias) {
        WithDiskBank(new[] { alias, "ん" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var phoneme = Assert.Single(plugin.Process(new[] { new Phonemizer.Note { lyric = "m4", tone = 60, duration = 480 } },
                null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes);
            Assert.Equal(alias, phoneme.phoneme);
            Assert.Equal(0, phoneme.position);
            Assert.Null(phoneme.error);
            Assert.True(singer.TryGetMappedOto(phoneme.phoneme, 60, "", out var oto));
            Assert.True(File.Exists(oto.File));
        });
    }

    [Theory]
    [InlineData("CV", "ん_CV")]
    [InlineData("CVVC", "m_CVVC")]
    [InlineData("VCV", "o m_VCV")]
    public void SyllabicMRetainsSelectedColorPriority(string color, string expected) {
        WithDiskBank(new[] { "m", "ん_CV", "m_CVVC", "o m_VCV" }, singer => {
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var note = new Phonemizer.Note { lyric = "m4", tone = 60, duration = 480,
                phonemeAttributes = new[] { new Phonemizer.PhonemeAttributes { index = 0, voiceColor = color } } };
            var phoneme = Assert.Single(plugin.Process(new[] { note }, null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes);
            Assert.Equal(expected, phoneme.phoneme);
            Assert.Null(phoneme.error);
        }, MixedColorConfiguration);
    }

    [Theory]
    [InlineData("a_m")]
    [InlineData("-_m")]
    [InlineData("-~m")]
    public void SyllabicMHonorsPresampVcAndInitialSeparators(string alias) {
        const string configuration = "text_file_encoding: utf-8\n";
        WithDiskBank(new[] { alias, "ん" }, singer => {
            File.WriteAllText(Path.Combine(singer.Location, "presamp.ini"), "[ALIAS]\nVCPAD=_\nVCVPAD=~\n", new UTF8Encoding(false));
            var plugin = new CantoneseToJapanesePhonemizer();
            plugin.SetSinger(singer);
            var phoneme = Assert.Single(plugin.Process(new[] { new Phonemizer.Note { lyric = "m4", duration = 480, tone = 60 } },
                null, null, null, null, Array.Empty<Phonemizer.Note>()).phonemes);
            Assert.Equal(alias, phoneme.phoneme);
            Assert.Null(phoneme.error);
        }, configuration);
    }
    private static void WithDiskBank(IEnumerable<string> aliases, Action<ClassicSinger> test, string? configuration = null) {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string directory = Path.Combine(Path.GetTempPath(), "Yue2Ja-restart-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            File.WriteAllText(Path.Combine(directory, "character.txt"), "name=restart and split fixture\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(directory, "character.yaml"), configuration ?? "text_file_encoding: utf-8\n", new UTF8Encoding(false));
            WritePcmFixture(Path.Combine(directory, "sample.wav"));
            File.WriteAllLines(Path.Combine(directory, "oto.ini"),
                aliases.Distinct().Select(a => $"sample.wav={a},0,100,-400,50,20"), new UTF8Encoding(false));
            var bank = new Voicebank { File = Path.Combine(directory, "character.txt"), BasePath = directory };
            VoicebankLoader.LoadVoicebank(bank);
            using var singer = new ClassicSinger(bank);
            singer.EnsureLoaded();
            Assert.True(singer.Loaded);
            test(singer);
        } finally {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static void WritePcmFixture(string path) {
        using var writer = new BinaryWriter(File.Create(path));
        const int sampleRate = 44100;
        const int samples = sampleRate / 2;
        writer.Write(Encoding.ASCII.GetBytes("RIFF")); writer.Write(36 + samples * 2);
        writer.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16);
        writer.Write((short)1); writer.Write((short)1); writer.Write(sampleRate);
        writer.Write(sampleRate * 2); writer.Write((short)2); writer.Write((short)16);
        writer.Write(Encoding.ASCII.GetBytes("data")); writer.Write(samples * 2);
        for (int i = 0; i < samples; i++) writer.Write((short)(1000 * Math.Sin(2 * Math.PI * 220 * i / sampleRate)));
    }
}
