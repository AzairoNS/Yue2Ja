using OpenUtau.Api;

namespace Yue2Ja;

// Basic tick placement only; not KOtoJA-style consonant/OTO timing.
internal static class CantoneseTiming {
    // Start with legacy placement for untargeted rimes and any in-note split onset.
    // Process ensures enough ticks for every in-note segment.
    public static Phonemizer.Result Place(IReadOnlyList<string> aliases, int duration,
        string rime, bool splitOnset, int splitOnsetLead = 0) {
        int nucleusIndex = splitOnsetLead > 0 ? 1 : 0;
        int inNoteSegments = aliases.Count - nucleusIndex;
        int legacyTailLength = Math.Max(1, Math.Min(120, duration / Math.Max(3, inNoteSegments)));
        var positions = Enumerable.Range(0, aliases.Count).Select(i => i < nucleusIndex ? -splitOnsetLead
            : i == nucleusIndex ? 0 : duration - legacyTailLength * (aliases.Count - i)).ToArray();
        // Ratios apply to the rime after a split ぐ/く/ん, not to that onset itself.
        int rimeIndex = splitOnset ? 1 : 0;
        int rimeStart = positions[rimeIndex];
        int rimeDuration = duration - rimeStart;
        int rimeSegments = aliases.Count - rimeIndex;
        if (rimeSegments == 2 && (rime is "ai" or "au" or "am" or "an" or "ang" or "ap" or "at" or "ak")) {
            positions[rimeIndex + 1] = rimeStart + Math.Clamp(rimeDuration / 3, 1, rimeDuration - 1);
        } else if (rimeSegments == 3 && (rime is "ik" or "ing" or "uk" or "ung")) {
            int codaLength = Math.Clamp(rimeDuration / 4, 1, rimeDuration - 2);
            int vowelLength = rimeDuration - codaLength;
            positions[rimeIndex + 1] = rimeStart + vowelLength / 2;
            positions[rimeIndex + 2] = rimeStart + vowelLength;
        }
        return new() {
            phonemes = aliases.Select((alias, i) => new Phonemizer.Phoneme {
                index = i, phoneme = alias, position = positions[i],
            }).ToArray(),
        };
    }

    // The anticipation remains owned by the current note, like JapanesePresamp's
    // negative-position consonant. Use the last extender, not the whole prior group.
    public static int GetSplitOnsetLead(Phonemizer.Note current, Phonemizer.Note? previousNeighbour,
        Phonemizer.Note[]? previousGroup) {
        if (previousNeighbour is null || current.position <= 0) return 0;
        var previous = previousGroup is { Length: > 0 } ? previousGroup[^1] : previousNeighbour.Value;
        long available = Math.Min(previous.duration, (long)current.position - previous.position);
        if (previous.duration <= 0 || available <= 0
            || (long)previous.position + previous.duration < current.position) return 0;
        return (int)Math.Min(60, available / 2);
    }

    // OpenUtau carries Phoneme.error into UPhoneme.ErrorException; this is not a successful alias.
    public static Phonemizer.Result Failure(string message) => new() {
        phonemes = new[] { new Phonemizer.Phoneme {
            index = 0, phoneme = "error", position = 0, error = new InvalidOperationException(message),
        } },
    };

    public static Phonemizer.Result Empty => new() { phonemes = Array.Empty<Phonemizer.Phoneme>() };
}
