namespace Yue2Ja;

/// <summary>Small Japanese approximation: a CV nucleus followed by a glide or coda segment.</summary>
internal static class BasicJapaneseMapper {
    private static readonly IReadOnlyDictionary<string, string[]> Rows = new Dictionary<string, string[]> {
        [""] = new[] { "あ", "い", "う", "え", "お" },
        ["b"] = new[] { "ば", "び", "ぶ", "べ", "ぼ" },
        ["p"] = new[] { "ぱ", "ぴ", "ぷ", "ぺ", "ぽ" },
        ["m"] = new[] { "ま", "み", "む", "め", "も" },
        ["f"] = new[] { "ふぁ", "ふぃ", "ふ", "ふぇ", "ふぉ" },
        ["d"] = new[] { "だ", "でぃ", "どぅ", "で", "ど" },
        ["t"] = new[] { "た", "てぃ", "とぅ", "て", "と" },
        ["n"] = new[] { "な", "に", "ぬ", "ね", "の" },
        ["l"] = new[] { "ら", "り", "る", "れ", "ろ" },
        ["g"] = new[] { "が", "ぎ", "ぐ", "げ", "ご" },
        ["k"] = new[] { "か", "き", "く", "け", "こ" },
        ["h"] = new[] { "は", "ひ", "ふ", "へ", "ほ" },
        ["w"] = new[] { "わ", "うぃ", "う", "うぇ", "うぉ" },
        ["z"] = new[] { "ざ", "じ", "ず", "ぜ", "ぞ" },
        ["c"] = new[] { "ちゃ", "ち", "ちゅ", "ちぇ", "ちょ" },
        ["s"] = new[] { "さ", "し", "す", "せ", "そ" },
        ["j"] = new[] { "や", "い", "ゆ", "いぇ", "よ" },
    };

    public static IReadOnlyList<string[]> GetSegments(CantoneseSyllable syllable, bool splitLabialized = false) {
        string? splitNucleus = GetSplitNucleus(syllable);
        var cv = GetCvCandidates(syllable, splitNucleus).ToArray();
        if (cv.Length == 0) return Array.Empty<string[]>();
        var segments = new List<string[]>();
        if (HasNasalOnset(syllable)) {
            segments.Add(new[] { "ん" });
            segments.Add(cv);
        } else if (splitLabialized && CanSplitLabialized(syllable)) {
            segments.Add(new[] { syllable.Initial == "gw" ? "ぐ" : "く" });
            string vowel = cv[0][^1] switch {
                'ぁ' => "わ", 'ぃ' => "うぃ", 'ぇ' => "うぇ", 'ぉ' => "うぉ", _ => "",
            };
            segments.Add(new[] { vowel });
        } else {
            segments.Add(cv);
        }
        if (syllable.Final.Length == 0) return segments;
        string? final = syllable.Final switch {
            "i" => "い", "u" => "う", "m" or "n" or "ng" => "ん",
            "p" => "ぷ", "t" => "と", "k" => "く", _ => null,
        };
        // Never silently drop an unsupported final.
        if (final is null) return Array.Empty<string[]>();
        if (splitNucleus is not null) {
            string glide = splitNucleus == "e" ? "い" : "う";
            segments.Add(new[] { glide });
        }
        segments.Add(new[] { final });
        return segments;
    }

    public static bool HasNasalOnset(CantoneseSyllable syllable) => syllable.Initial == "ng";

    public static bool CanSplitLabialized(CantoneseSyllable syllable) =>
        (syllable.Initial is "gw" or "kw")
        && GetCvCandidates(syllable, GetSplitNucleus(syllable)).FirstOrDefault()?.Length > 1;

    private static string? GetSplitNucleus(CantoneseSyllable syllable) => syllable.Rime switch {
        "ik" or "ing" => "e", "uk" or "ung" => "o", _ => null,
    };

    private static IEnumerable<string> GetCvCandidates(CantoneseSyllable syllable, string? medialOverride = null) {
        if (syllable.IsSyllabicNasal) {
            if (syllable.Medial == "m") yield return "m";
            yield return "ん";
            yield break;
        }
        string initial = HasNasalOnset(syllable) ? "" : syllable.Initial;
        if (initial is "gw" or "kw") initial = initial[..1];
        if (!Rows.TryGetValue(initial, out var row)) yield break;
        string medial = medialOverride ?? syllable.Medial;
        if (medial == "yu" && initial == "s") { yield return "す"; yield break; }
        int vowel = medial switch {
            "aa" or "a" => 0, "i" => 1, "u" or "yu" => 2,
            "e" => 3, "o" or "oe" or "eo" => 4, _ => -1,
        };
        if (vowel < 0) yield break;
        if (syllable.Initial is "gw" or "kw") {
            string[] preferred = syllable.Initial == "gw"
                ? new[] { "ぐぁ", "ぐぃ", "ぐ", "ぐぇ", "ぐぉ" }
                : new[] { "くぁ", "くぃ", "く", "くぇ", "くぉ" };
            yield return preferred[vowel];
            yield break;
        }
        // si/zi can use dedicated Japanese small-i recordings when the bank has
        // them. Keep the ordinary shi/ji mapping as a compatible fallback.
        if (medial == "i" && (initial is "s" or "z")) {
            yield return initial == "s" ? "すぃ" : "ずぃ";
        }
        yield return row[vowel];
    }
}
