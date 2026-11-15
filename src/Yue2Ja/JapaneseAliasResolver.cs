using System.Globalization;
using OpenUtau.Api;
using OpenUtau.Core.Ustx;

namespace Yue2Ja;

internal static class JapaneseAliasResolver {
    public static bool TryResolve(USinger singer, IEnumerable<string> candidates,
        Phonemizer.Note note, int index, bool phraseStart, string? previousVowel,
        string? coda, JapaneseAliasSettings settings, bool restartAfterCoda,
        out string alias, out string? endingVowel, out string attempted) {
        var attributes = note.phonemeAttributes?.FirstOrDefault(a => a.index == index) ?? default;
        int tone = note.tone + (attributes.toneShift ?? 0);
        string color = attributes.voiceColor ?? "";
        var attempts = new List<string>();
        // Like JapanesePresampPhonemizer: VC = vowel + VCPAD + consonant.
        // Exhaust this preferred VC tier (including alternate) before Japanese VCV/CV.
        if (previousVowel is not null && (coda is "m" or "p" or "t" or "k")) {
            string vc = previousVowel + settings.VcPad + coda;
            if (TryAlias(vc, out alias)) {
                endingVowel = coda == "m" ? "n" : null; // A stop VC introduces no Japanese vowel.
                attempted = "";
                return true;
            }
        }
        foreach (string cv in candidates) {
            foreach (string candidate in GetAliases(cv, phraseStart, previousVowel, settings, restartAfterCoda)) {
                if (TryAlias(candidate, out alias)) {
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

        bool TryAlias(string candidate, out string mapped) {
            if (attributes.alternate.HasValue) {
                string alternateAlias = candidate + attributes.alternate.Value.ToString(CultureInfo.InvariantCulture);
                attempts.Add(alternateAlias);
                if (singer.TryGetMappedOto(alternateAlias, tone, color, out var alternate)) {
                    mapped = alternate.Alias;
                    return true;
                }
            }
            attempts.Add(candidate);
            if (singer.TryGetMappedOto(candidate, tone, color, out var oto)) {
                mapped = oto.Alias;
                return true;
            }
            mapped = "";
            return false;
        }
    }

    private static IEnumerable<string> GetAliases(string cv, bool phraseStart, string? previousVowel, JapaneseAliasSettings settings, bool restartAfterCoda) {
        if (phraseStart || restartAfterCoda) {
            yield return cv;
            yield return "-" + settings.VcvPad + cv;
            if (restartAfterCoda) yield return "*" + settings.VcPad + cv;
        } else {
            if (previousVowel is not null) yield return previousVowel + settings.VcvPad + cv;
            yield return "*" + settings.VcPad + cv;
            yield return cv;
        }
    }

    // Derive context from the unmapped Japanese CV, never from a pitch/color-suffixed OTO alias.
    public static string? GetEndingVowel(string cv) => cv.Length == 0 ? null : cv[^1] switch {
        'あ' or 'か' or 'が' or 'さ' or 'ざ' or 'な' or 'ま' or 'や' or 'ゃ' or 'ぁ' => "a",
        'い' or 'き' or 'ぎ' or 'し' or 'じ' or 'に' or 'み' or 'ぃ' or 'ち' => "i",
        'う' or 'く' or 'ぐ' or 'す' or 'ず' or 'ぬ' or 'む' or 'ゆ' or 'ゅ' or 'ぷ' or 'ぅ' => "u",
        'え' or 'け' or 'げ' or 'せ' or 'ぜ' or 'ね' or 'め' or 'ぇ' => "e",
        'お' or 'こ' or 'ご' or 'そ' or 'ぞ' or 'の' or 'も' or 'よ' or 'ょ' or 'と' or 'ぉ' => "o",
        'ん' => "n", _ => null,
    };
}
