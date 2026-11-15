namespace Yue2Ja;

/// <summary>Small Japanese approximation: a CV nucleus followed by a glide or coda segment.</summary>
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

    public static IReadOnlyList<string[]> GetSegments(CantoneseSyllable syllable) {
        string? splitNucleus = syllable.Rime switch {
            "ik" or "ing" => "e", "uk" or "ung" => "o", _ => null,
        };
        var cv = GetCvCandidates(syllable, splitNucleus).ToArray();
        if (cv.Length == 0) return Array.Empty<string[]>();
        if (syllable.Final.Length == 0) return new[] { cv };
        string? final = syllable.Final switch {
            "i" => "い", "u" => "う", "m" or "n" or "ng" => "ん",
            "p" => "ぷ", "t" => "と", "k" => "く", _ => null,
        };
        // Never silently drop an unsupported final.
        if (final is null) return Array.Empty<string[]>();
        if (splitNucleus is not null) {
            string glide = splitNucleus == "e" ? "い" : "う";
            return new[] { cv, new[] { glide }, new[] { final } };
        }
        return new[] { cv, new[] { final } };
    }

    private static IEnumerable<string> GetCvCandidates(CantoneseSyllable syllable, string? medialOverride = null) {
        if (syllable.IsSyllabicNasal) { yield return "ん"; yield break; }
        string initial = syllable.Initial;
        if (initial is "gw" or "kw") initial = initial[..1];
        if (!Rows.TryGetValue(initial, out var row)) yield break;
        string medial = medialOverride ?? syllable.Medial;
        if (medial == "yu" && initial == "s") { yield return "しゅ"; yield break; }
        int vowel = medial switch {
            "aa" or "a" => 0, "i" => 1, "u" or "yu" => 2,
            "e" => 3, "o" or "oe" or "eo" => 4, _ => -1,
        };
        if (vowel < 0) yield break;
        if (syllable.Initial is "gw" or "kw") {
            string[] preferred = syllable.Initial == "gw"
                ? new[] { "ぐぁ", "ぐぃ", "ぐ", "ぐぇ", "ぐぉ" }
                : new[] { "くぁ", "くぃ", "く", "くぇ", "くぉ" };
            if (preferred[vowel] != row[vowel]) yield return preferred[vowel];
        }
        yield return row[vowel];
    }
}
