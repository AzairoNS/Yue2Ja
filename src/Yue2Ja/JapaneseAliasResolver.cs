using System.Globalization;
using OpenUtau.Api;
using OpenUtau.Core.Ustx;

namespace Yue2Ja;

internal static class JapaneseAliasResolver {
    public static bool TryResolve(USinger singer, IEnumerable<string> candidates,
        Phonemizer.Note note, int index, bool phraseStart, string? previousVowel,
        out string alias, out string? endingVowel, out string attempted) {
        var attributes = note.phonemeAttributes?.FirstOrDefault(a => a.index == index) ?? default;
        int tone = note.tone + (attributes.toneShift ?? 0);
        string color = attributes.voiceColor ?? "";
        var attempts = new List<string>();
        foreach (string cv in candidates) {
            foreach (string candidate in GetAliases(cv, phraseStart, previousVowel)) {
                if (attributes.alternate.HasValue) {
                    string alternateAlias = candidate + attributes.alternate.Value.ToString(CultureInfo.InvariantCulture);
                    attempts.Add(alternateAlias);
                    if (singer.TryGetMappedOto(alternateAlias, tone, color, out var alternate)) {
                        alias = alternate.Alias;
                        endingVowel = GetEndingVowel(cv);
                        attempted = "";
                        return true;
                    }
                }
                attempts.Add(candidate);
                if (singer.TryGetMappedOto(candidate, tone, color, out var oto)) {
                    alias = oto.Alias;
                    endingVowel = GetEndingVowel(cv);
                    attempted = "";
                    return true;
                }
            }
        }
        alias = "";
        endingVowel = null;
        attempted = $"[{string.Join(", ", attempts)}], tone={tone}, color='{color}'";
        return false;
    }

    private static IEnumerable<string> GetAliases(string cv, bool phraseStart, string? previousVowel) {
        if (phraseStart) {
            yield return cv;
            yield return "- " + cv;
        } else {
            if (previousVowel is not null) yield return previousVowel + " " + cv;
            yield return "* " + cv;
            yield return cv;
        }
    }

    // Derive context from the unmapped Japanese CV, never from a pitch/color-suffixed OTO alias.
    public static string? GetEndingVowel(string cv) => cv.Length == 0 ? null : cv[^1] switch {
        'あ' or 'か' or 'が' or 'さ' or 'ざ' or 'な' or 'ま' or 'や' or 'ゃ' => "a",
        'い' or 'き' or 'ぎ' or 'し' or 'じ' or 'に' or 'み' => "i",
        'う' or 'く' or 'ぐ' or 'す' or 'ず' or 'ぬ' or 'む' or 'ゆ' or 'ゅ' or 'ぷ' => "u",
        'え' or 'け' or 'げ' or 'せ' or 'ぜ' or 'ね' or 'め' or 'ぇ' => "e",
        'お' or 'こ' or 'ご' or 'そ' or 'ぞ' or 'の' or 'も' or 'よ' or 'ょ' or 'と' => "o",
        'ん' => "n", _ => null,
    };
}
