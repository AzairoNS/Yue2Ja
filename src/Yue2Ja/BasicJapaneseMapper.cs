namespace Yue2Ja;

/// <summary>Deliberately small CV bootstrap. Codas and tone are not rendered in v0.1.</summary>
internal static class BasicJapaneseMapper {
    private static readonly IReadOnlyDictionary<string, string[]> Rows = new Dictionary<string, string[]> {
        [""] = new[] { "あ", "い", "う", "え", "お" },
        ["m"] = new[] { "ま", "み", "む", "め", "も" },
        ["n"] = new[] { "な", "に", "ぬ", "ね", "の" },
        ["s"] = new[] { "さ", "し", "す", "せ", "そ" },
        ["z"] = new[] { "ざ", "じ", "ず", "ぜ", "ぞ" },
        ["j"] = new[] { "や", "い", "ゆ", "いぇ", "よ" },
        ["g"] = new[] { "が", "ぎ", "ぐ", "げ", "ご" },
        ["k"] = new[] { "か", "き", "く", "け", "こ" },
    };

    public static IEnumerable<string> GetCandidates(CantoneseSyllable syllable) {
        if (syllable.IsSyllabicNasal) { yield return "ん"; yield break; }
        string initial = syllable.Initial;
        if (initial is "gw" or "kw") initial = initial[..1];
        if (!Rows.TryGetValue(initial, out var row)) yield break;
        if (syllable.Medial == "yu" && initial == "s") { yield return "しゅ"; yield break; }
        int vowel = syllable.Medial switch {
            "aa" or "a" => 0, "i" => 1, "u" or "yu" => 2,
            "e" or "eo" => 3, "o" or "oe" => 4, _ => -1,
        };
        if (vowel >= 0) yield return row[vowel];
    }
}
