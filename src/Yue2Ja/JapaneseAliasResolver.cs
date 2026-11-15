using System.Globalization;
using OpenUtau.Api;
using OpenUtau.Core.Ustx;

namespace Yue2Ja;

internal static class JapaneseAliasResolver {
    public static bool TryResolve(USinger singer, IEnumerable<string> candidates,
        Phonemizer.Note note, int index, bool phraseStart, out string alias) {
        var attributes = note.phonemeAttributes?.FirstOrDefault(a => a.index == index) ?? default;
        int tone = note.tone + (attributes.toneShift ?? 0);
        string color = attributes.voiceColor ?? "";
        foreach (string cv in candidates) {
            // A small phrase-start fallback, not a full VCV/CVVC search engine.
            foreach (string candidate in phraseStart ? new[] { cv, "- " + cv } : new[] { cv }) {
                if (attributes.alternate.HasValue && singer.TryGetMappedOto(
                    candidate + attributes.alternate.Value.ToString(CultureInfo.InvariantCulture), tone, color, out var alternate)) {
                    alias = alternate.Alias;
                    return true;
                }
                if (singer.TryGetMappedOto(candidate, tone, color, out var oto)) {
                    alias = oto.Alias;
                    return true;
                }
            }
        }
        alias = "";
        return false;
    }
}
