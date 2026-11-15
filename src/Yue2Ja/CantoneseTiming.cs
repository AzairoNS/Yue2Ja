using OpenUtau.Api;

namespace Yue2Ja;

// Basic tick placement only; not KOtoJA-style consonant/OTO timing.
internal static class CantoneseTiming {
    // The mapper currently produces at most two segments. Reserve up to 120 ticks
    // (normally at most one third of the group) for the final, including extenders.
    // A two-tick group needs the minimum one tick per segment.
    public static Phonemizer.Result Place(IReadOnlyList<string> aliases, int duration) {
        int finalLength = Math.Max(1, Math.Min(120, duration / 3));
        return new() {
            phonemes = aliases.Select((alias, i) => new Phonemizer.Phoneme {
                index = i, phoneme = alias, position = i == 0 ? 0 : duration - finalLength,
            }).ToArray(),
        };
    }

    // OpenUtau carries Phoneme.error into UPhoneme.ErrorException; this is not a successful alias.
    public static Phonemizer.Result Failure(string message) => new() {
        phonemes = new[] { new Phonemizer.Phoneme {
            index = 0, phoneme = "error", position = 0, error = new InvalidOperationException(message),
        } },
    };

    public static Phonemizer.Result Empty => new() { phonemes = Array.Empty<Phonemizer.Phoneme>() };
}
