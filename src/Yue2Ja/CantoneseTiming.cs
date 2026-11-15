using OpenUtau.Api;

namespace Yue2Ja;

// Separate seam for future KOtoJA-style coda timing.
internal static class CantoneseTiming {
    public static Phonemizer.Result AtNoteStart(string alias) => new() {
        phonemes = new[] { new Phonemizer.Phoneme { index = 0, phoneme = alias, position = 0 } },
    };
    public static Phonemizer.Result Empty => new() { phonemes = Array.Empty<Phonemizer.Phoneme>() };
}
