using OpenUtau.Api;
using OpenUtau.Core.Ustx;

namespace Yue2Ja;

[Phonemizer("Cantonese to Japanese Phonemizer", "YUEtoJA", "AzairoNS", language: "ZH-YUE")]
public sealed class CantoneseToJapanesePhonemizer : Phonemizer {
    private USinger? singer;

    private JapaneseAliasSettings aliasSettings = JapaneseAliasSettings.Default;

    public override void SetSinger(USinger singer) {
        this.singer = singer;
        aliasSettings = JapaneseAliasSettings.FromSinger(singer);
    }

    public override void SetUp(Note[][] groups, UProject project, UTrack track) {
        base.SetUp(groups, project, track);
        CantoneseG2p.RomanizeNotes(groups);
    }

    public override Result Process(Note[] notes, Note? prev, Note? next,
        Note? prevNeighbour, Note? nextNeighbour, Note[] prevs) {
        if (singer is null || notes is null || notes.Length == 0) return CantoneseTiming.Empty;
        var note = notes[0];
        string input = string.IsNullOrWhiteSpace(note.phoneticHint) ? note.lyric : note.phoneticHint;
        if (!CantoneseG2p.TryParse(input, out var syllable)) return CantoneseTiming.Empty;
        var segments = BasicJapaneseMapper.GetSegments(syllable);
        long duration = notes.Sum(n => (long)n.duration);
        if (segments.Count == 0 || duration < segments.Count || duration > int.MaxValue
            || notes.Any(n => n.duration <= 0)) return CantoneseTiming.Empty;
        var aliases = new string[segments.Count];
        string? previousVowel = null;
        if (prevNeighbour is { } previous) {
            string previousInput = string.IsNullOrWhiteSpace(previous.phoneticHint) ? previous.lyric : previous.phoneticHint;
            if (CantoneseG2p.TryParse(previousInput, out var previousSyllable)) {
                var previousSegments = BasicJapaneseMapper.GetSegments(previousSyllable);
                string? lastCv = previousSegments.LastOrDefault()?.FirstOrDefault();
                if (lastCv is not null) previousVowel = JapaneseAliasResolver.GetEndingVowel(lastCv);
                if (previousSegments.Count >= 2 && (previousSyllable.Final is "m" or "p" or "t" or "k")) {
                    string? nucleusVowel = JapaneseAliasResolver.GetEndingVowel(previousSegments[^2][0]);
                    // Reconstruct the previous tail's actual choice, not its vowel-bearing fallback.
                    if (JapaneseAliasResolver.TryResolve(singer, previousSegments[^1], previous, previousSegments.Count - 1, false,
                        nucleusVowel, previousSyllable.Final, aliasSettings, out _, out var actualEnding, out _))
                        previousVowel = actualEnding;
                }
            }
        }
        for (int i = 0; i < segments.Count; i++) {
            if (!JapaneseAliasResolver.TryResolve(singer, segments[i], note, i,
                i == 0 && prevNeighbour is null, previousVowel, i == segments.Count - 1 ? syllable.Final : null,
                aliasSettings, out aliases[i], out var endingVowel, out var attempted)) {
                return CantoneseTiming.Failure($"Yue2Ja: '{input}', segment {i + 1}: no recording found. Tried {attempted}");
            }
            previousVowel = endingVowel;
        }
        return CantoneseTiming.Place(aliases, (int)duration);
    }
}
