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
        long duration = notes.Sum(n => (long)n.duration);
        if (duration <= 0 || duration > int.MaxValue || notes.Any(n => n.duration <= 0)) return CantoneseTiming.Empty;
        bool restartAfterCoda = false;
        string? previousVowel = null;
        if (prevNeighbour is { } previous) {
            string previousInput = string.IsNullOrWhiteSpace(previous.phoneticHint) ? previous.lyric : previous.phoneticHint;
            if (CantoneseG2p.TryParse(previousInput, out var previousSyllable)) {
                restartAfterCoda = previousSyllable.Final is "m" or "p" or "t" or "k";
                if (!restartAfterCoda) {
                    string? lastCv = BasicJapaneseMapper.GetSegments(previousSyllable).LastOrDefault()?.FirstOrDefault();
                    if (lastCv is not null) previousVowel = JapaneseAliasResolver.GetEndingVowel(lastCv);
                }
            }
        }
        string parentVoiceColor = GetParentVoiceColor();
        bool nasalOnset = BasicJapaneseMapper.HasNasalOnset(syllable);
        int availableOnsetLead = CantoneseTiming.GetSplitOnsetLead(note, prevNeighbour, prevs);
        var segments = BasicJapaneseMapper.GetSegments(syllable);
        int minimumInNoteSegments = segments.Count - (nasalOnset && availableOnsetLead > 0 ? 1 : 0);
        if (segments.Count == 0 || duration < minimumInNoteSegments) return CantoneseTiming.Empty;
        string firstAlias = "";
        string? firstEnding = null;
        string attempted = "";
        bool foundFirst = false;
        bool splitOnset = nasalOnset;
        string selectedColor = note.phonemeAttributes?.FirstOrDefault(a => a.index == 0).voiceColor ?? parentVoiceColor;
        var onsetPasses = string.IsNullOrEmpty(selectedColor)
            ? new[] { VoiceColorSearch.Fallback }
            : new[] { VoiceColorSearch.SelectedOnly, VoiceColorSearch.Fallback };
        foreach (var colorSearch in onsetPasses) {
            splitOnset = nasalOnset;
            segments = BasicJapaneseMapper.GetSegments(syllable);
            foundFirst = JapaneseAliasResolver.TryResolve(singer, segments[0], note, 0,
                prevNeighbour is null, previousVowel, null, aliasSettings, restartAfterCoda,
                parentVoiceColor, colorSearch, out firstAlias, out firstEnding, out attempted);
            if (foundFirst) break;
            if (BasicJapaneseMapper.CanSplitLabialized(syllable)) {
                string preferredAttempts = attempted;
                var splitSegments = BasicJapaneseMapper.GetSegments(syllable, splitLabialized: true);
                if (duration >= splitSegments.Count - (availableOnsetLead > 0 ? 1 : 0)) {
                    foundFirst = JapaneseAliasResolver.TryResolve(singer, splitSegments[0], note, 0,
                        prevNeighbour is null, previousVowel, null, aliasSettings, restartAfterCoda,
                        parentVoiceColor, colorSearch, out firstAlias, out firstEnding, out attempted);
                    if (foundFirst) {
                        segments = splitSegments;
                        splitOnset = true;
                    }
                }
                attempted = preferredAttempts + "; split onset: " + attempted;
                if (foundFirst) break;
            }
        }
        if (!foundFirst) return CantoneseTiming.Failure($"Yue2Ja: '{input}', segment 1: no recording found. Tried {attempted}");
        var aliases = new string[segments.Count];
        aliases[0] = firstAlias;
        previousVowel = firstEnding;
        for (int i = 1; i < segments.Count; i++) {
            if (!JapaneseAliasResolver.TryResolve(singer, segments[i], note, i, false, previousVowel,
                i == segments.Count - 1 ? syllable.Final : null, aliasSettings, false,
                parentVoiceColor, VoiceColorSearch.PreferSelected, out aliases[i], out var endingVowel, out attempted)) {
                return CantoneseTiming.Failure($"Yue2Ja: '{input}', segment {i + 1}: no recording found. Tried {attempted}");
            }
            previousVowel = endingVowel;
        }
        return CantoneseTiming.Place(aliases, (int)duration, syllable.Rime, splitOnset, splitOnset ? availableOnsetLead : 0);
    }
}
