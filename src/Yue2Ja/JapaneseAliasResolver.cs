using System.Globalization;
using OpenUtau.Api;
using OpenUtau.Core.Ustx;

namespace Yue2Ja;

internal enum VoiceColorSearch { PreferSelected, SelectedOnly, Fallback }

internal static class JapaneseAliasResolver {
    public static bool TryResolve(USinger singer, IEnumerable<string> candidates,
        Phonemizer.Note note, int index, bool phraseStart, string? previousVowel,
        string? coda, JapaneseAliasSettings settings, bool restartAfterCoda,
        string parentVoiceColor, VoiceColorSearch colorSearch,
        out string alias, out string? endingVowel, out string attempted) {
        var attributes = note.phonemeAttributes?.FirstOrDefault(a => a.index == index) ?? default;
        int tone = note.tone + (attributes.toneShift ?? 0);
        string color = attributes.voiceColor ?? parentVoiceColor;
        var attempts = new List<string>();
        bool hasSelectedColor = !string.IsNullOrEmpty(color);
        // Try every candidate in the selected color before accepting singer fallback.
        bool[] passes = hasSelectedColor && colorSearch != VoiceColorSearch.Fallback
            ? colorSearch == VoiceColorSearch.SelectedOnly ? new[] { true } : new[] { true, false }
            : new[] { false };
        foreach (bool exactColor in passes) {
            if (previousVowel is not null && (coda is "m" or "p" or "t" or "k")) {
                string vc = previousVowel + settings.VcPad + coda;
                if (TryAlias(vc, exactColor, out alias)) {
                    endingVowel = coda == "m" ? "n" : null;
                    attempted = "";
                    return true;
                }
            }
            foreach (string cv in candidates) {
                foreach (string candidate in GetAliases(cv, phraseStart, previousVowel, settings, restartAfterCoda)) {
                    if (TryAlias(candidate, exactColor, out alias)) {
                        endingVowel = GetEndingVowel(cv);
                        attempted = "";
                        return true;
                    }
                }
            }
        }
        alias = "";
        endingVowel = null;
        attempted = $"[{string.Join(", ", attempts)}], tone={tone}, color='{color}'";
        return false;

        bool TryAlias(string candidate, bool exactColor, out string mapped) {
            if (attributes.alternate.HasValue) {
                string alternateAlias = candidate + attributes.alternate.Value.ToString(CultureInfo.InvariantCulture);
                attempts.Add(exactColor ? alternateAlias + " [selected color]" : alternateAlias);
                if (singer.TryGetMappedOto(alternateAlias, tone, color, out var alternate)
                    && (!exactColor || MatchesSelectedColor(alternate, alternateAlias))) {
                    mapped = alternate.Alias;
                    return true;
                }
            }
            attempts.Add(exactColor ? candidate + " [selected color]" : candidate);
            if (singer.TryGetMappedOto(candidate, tone, color, out var oto)
                && (!exactColor || MatchesSelectedColor(oto, candidate))) {
                mapped = oto.Alias;
                return true;
            }
            mapped = "";
            return false;
        }

        bool MatchesSelectedColor(UOto oto, string candidate) => oto.Subbanks is not null
            && oto.Subbanks.Any(bank => bank.Color == color && bank.toneSet.Contains(tone)
                && oto.Alias == bank.Prefix + candidate + bank.Suffix);
    }

    private static IEnumerable<string> GetAliases(string cv, bool phraseStart, string? previousVowel, JapaneseAliasSettings settings, bool restartAfterCoda) {
        if (cv == "m") {
            // Native syllabic m, then contextual VC, then the remaining VC recordings.
            yield return "m";
            bool hasVowel = previousVowel is "a" or "i" or "u" or "e" or "o";
            if (hasVowel) yield return previousVowel + settings.VcPad + "m";
            yield return "-" + settings.VcvPad + "m";
            if (settings.VcPad != settings.VcvPad) yield return "-" + settings.VcPad + "m";
            foreach (string vowel in new[] { "a", "i", "u", "e", "o" }) {
                if (!hasVowel || vowel != previousVowel) yield return vowel + settings.VcPad + "m";
            }
            yield break;
        }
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

    // Derive context from the unmapped CV/syllabic m, never from a pitch/color suffix.
    public static string? GetEndingVowel(string cv) => cv == "m" ? "n" : cv.Length == 0 ? null : cv[^1] switch {
        // Every basic Japanese row is listed here. This must follow the mapper,
        // because the value is used to construct the following VCV/VC alias.
        'あ' or 'か' or 'が' or 'さ' or 'ざ' or 'た' or 'だ' or 'な' or 'は' or 'ば' or 'ぱ'
            or 'ま' or 'や' or 'ら' or 'わ' or 'ゃ' or 'ぁ' => "a",
        'い' or 'き' or 'ぎ' or 'し' or 'じ' or 'ち' or 'ぢ' or 'に' or 'ひ' or 'び' or 'ぴ'
            or 'み' or 'り' or 'ぃ' => "i",
        'う' or 'く' or 'ぐ' or 'す' or 'ず' or 'つ' or 'づ' or 'ぬ' or 'ふ' or 'ぶ' or 'ぷ'
            or 'む' or 'ゆ' or 'る' or 'ゅ' or 'ぅ' => "u",
        'え' or 'け' or 'げ' or 'せ' or 'ぜ' or 'て' or 'で' or 'ね' or 'へ' or 'べ' or 'ぺ'
            or 'め' or 'れ' or 'ぇ' => "e",
        'お' or 'こ' or 'ご' or 'そ' or 'ぞ' or 'と' or 'ど' or 'の' or 'ほ' or 'ぼ' or 'ぽ'
            or 'も' or 'よ' or 'ろ' or 'を' or 'ょ' or 'ぉ' => "o",
        'ん' => "n", _ => null,
    };
}
