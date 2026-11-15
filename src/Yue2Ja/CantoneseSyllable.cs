namespace Yue2Ja;

/// <summary>
/// IMF uses Initial = onset, Medial = nucleus, Final = coda (including i/u glides).
/// Syllabic nasals have an empty Initial/Final and Medial m or ng.
/// Tone is Jyutping 1–6, independent of the note's musical pitch.
/// </summary>
public sealed record CantoneseSyllable(
    string Initial, string Medial, string Final, int Tone, string OriginalJyutping) {
    public string Rime => Medial + Final;
    public bool IsSyllabicNasal => Initial.Length == 0 && Medial is "m" or "ng";
}
