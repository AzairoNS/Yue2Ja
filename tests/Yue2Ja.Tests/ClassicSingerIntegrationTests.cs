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
            Assert.Equal(new[] { 0, 240, 360 }, result.phonemes.Select(p => p.position));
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
    [InlineData("gwaa", "ぐ|u あ")]
    [InlineData("gwi", "ぐ|u い")]
    [InlineData("gwe", "ぐ|u え")]
    [InlineData("gwong", "ぐ|u お|o ん")]
    [InlineData("kwaa", "く|u あ")]
    [InlineData("kwok", "く|u お|o k")]
    [InlineData("gwik", "ぐ|u え|e い|i k")]
    [InlineData("kwik", "く|u え|e い|i k")]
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

    private static void WithDiskBank(IEnumerable<string> aliases, Action<ClassicSinger> test) {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        string directory = Path.Combine(Path.GetTempPath(), "Yue2Ja-restart-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try {
            File.WriteAllText(Path.Combine(directory, "character.txt"), "name=restart and split fixture\n", new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(directory, "character.yaml"), "text_file_encoding: utf-8\n", new UTF8Encoding(false));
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
