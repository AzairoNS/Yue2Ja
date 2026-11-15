using System.Diagnostics.CodeAnalysis;
using OpenUtau.Api;
using Pinyin;

namespace Yue2Ja;

/// <summary>Hanzi to toneless Jyutping, following the built-in Cantonese phonemizers.</summary>
internal static class CantoneseG2p {
    public static bool TryParse(string? input, [NotNullWhen(true)] out CantoneseSyllable? syllable) {
        if (CantoneseJyutpingParser.TryParse(input, out syllable)) return true;
        string text = input?.Trim() ?? "";
        // One character/syllable per note. Do not silently truncate multi-character lyrics.
        if (!IsKnownHanzi(text)) return false;
        var converted = Romanize(new List<string> { text });
        return converted.Length == 1 && CantoneseJyutpingParser.TryParse(converted[0], out syllable);
    }

    public static void RomanizeNotes(Phonemizer.Note[][] groups) {
        // Batch the Hanzi for phrase-aware pronunciation, as CantoneseSyoPhonemizer does.
        var selected = groups.Where(g => g is { Length: > 0 }
            && string.IsNullOrWhiteSpace(g[0].phoneticHint)
            && IsKnownHanzi(g[0].lyric?.Trim() ?? "")).ToArray();
        if (selected.Length == 0) return;
        var lyrics = Romanize(selected.Select(g => g[0].lyric.Trim()).ToList());
        if (lyrics.Length != selected.Length) return;
        for (int i = 0; i < selected.Length; i++) {
            if (!CantoneseJyutpingParser.TryParse(lyrics[i], out _)) continue;
            var note = selected[i][0];
            note.lyric = lyrics[i];
            selected[i][0] = note; // Preserve hint, pitch, attributes, position and duration.
        }
    }

    private static bool IsKnownHanzi(string text) => text.Length == 1 && text[0] > 127
        && Jyutping.Instance.IsHanzi(text);

    private static string[] Romanize(List<string> lyrics) => Jyutping.Instance
        .HanziToPinyin(lyrics, CanTone.Style.NORMAL, Pinyin.Error.Default)
        .Select(result => result.pinyin).ToArray();
}
