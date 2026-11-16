using OpenUtau.Api;

namespace Yue2Ja;

// Basic tick placement only; not KOtoJA-style consonant/OTO timing.
internal static class CantoneseTiming {
    // Reserve up to 120 ticks per trailing segment (glide/final), normally at most
    // one third of the group each. Process ensures at least one tick per segment.
    public static Phonemizer.Result Place(IReadOnlyList<string> aliases, int duration, int splitOnsetLead = 0) {
        int nucleusIndex = splitOnsetLead > 0 ? 1 : 0;
        int inNoteSegments = aliases.Count - nucleusIndex;
        int finalLength = Math.Max(1, Math.Min(120, duration / Math.Max(3, inNoteSegments)));
        return new() {
            phonemes = aliases.Select((alias, i) => new Phonemizer.Phoneme {
                index = i, phoneme = alias,
                position = i < nucleusIndex ? -splitOnsetLead
                    : i == nucleusIndex ? 0 : duration - finalLength * (aliases.Count - i),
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
