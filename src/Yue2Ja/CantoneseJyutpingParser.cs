using System.Diagnostics.CodeAnalysis;

namespace Yue2Ja;

public static class CantoneseJyutpingParser {
    // Longest onset first; no Hangul/Unicode syllable decomposition.
    private static readonly string[] Initials = {
        "gw", "kw", "ng", "b", "p", "m", "f", "d", "t", "n", "l", "g", "k", "h", "w", "z", "c", "s", "j",
    };

    // Explicit attested onset/rime inventory, rather than a Cartesian product.
    // See docs/compatibility.md for source and limits of this validation policy.
    private static readonly IReadOnlyDictionary<string, HashSet<string>> RimesByInitial = CreateInventory();

    public static bool TryParse(string? input, [NotNullWhen(true)] out CantoneseSyllable? syllable) {
        syllable = null;
        if (input is null || input.Length > 16) return false;
        string text = input.Trim().ToLowerInvariant();
        if (text.Length == 0) return false;
        bool hasTone = text[^1] is >= '0' and <= '9';
        string body = hasTone ? text[..^1] : text;
        if (body.Length == 0) return false;
        foreach (char c in body) if (c < 'a' || c > 'z') return false;
        // Tone is metadata only: never reject a valid syllable for its lexical tone.
        int tone = hasTone ? text[^1] - '0' : 0;
        tone = tone switch { 7 => 1, 8 => 3, 9 => 6, _ => tone };
        if (body is "m" or "ng") {
            syllable = new("", body, "", tone, input);
            return true;
        }
        string initial = Initials.FirstOrDefault(i => body.StartsWith(i, StringComparison.Ordinal)) ?? "";
        string rime = body[initial.Length..];
        if (!RimesByInitial.TryGetValue(initial, out var allowed) || !allowed.Contains(rime)) return false;
        string final = rime.EndsWith("ng", StringComparison.Ordinal) ? "ng"
            : rime.Length > 1 && rime != "yu" && "imnptku".Contains(rime[^1]) ? rime[^1].ToString() : "";
        string medial = rime[..(rime.Length - final.Length)];
        syllable = new(initial, medial, final, tone, input);
        return true;
    }

    private static IReadOnlyDictionary<string, HashSet<string>> CreateInventory() {
        var result = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (string row in Inventory.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)) {
            var fields = row.Split(':');
            result.Add(fields[0], new HashSet<string>(fields[1].Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal));
        }
        return result;
    }

    private const string Inventory = """
:aa aai aak aam aan aang aap aat aau ai ak am an ang ap at au e ei o oi ok on ong ou uk ung
b:aa aai aak aan aang aat aau ai ak am an ang at au e ei ek eng i ik in ing it iu o ok on ong ou ui uk un ung ut
c:aa aai aak aam aan aang aap aat aau ai ak am an ang ap at au e ek eng eoi eon eot i ik im in ing ip it iu o oek oeng oi ok ong ou uk ung yu yun yut
d:aa aai aak aam aan aap aat ai ak am an ang ap at au e ei ek eng eoi eon eot eu i ik im in ing ip it iu o oe oek oeng oi ok ong ou uk ung yun yut
f:aa aai aak aan aat ai an ang at au e ei ik ing it iu o ok ong u ui uk un ung ut
g:aa aai aak aam aan aang aap aat aau ai ak am an ang ap at au e ei eng eoi ep i ik im in ing ip it iu o oe oek oeng oi ok on ong ot ou u ui uk un ung ut yun yut
gw:aa aai aak aan aang aat ai ak an ang at e ei i ik ing it o ok ong
h:aa aai aak aam aan aang aap aau ai ak am an ang ap at au e ei ek eng eoi i ik im in ing ip it iu o oe oeng oi ok on ong ot ou uk ung yun yut
j:aa aai aak aang aap aau ai am an ap at au e eng eoi eon i ik im in ing ip it iu o oek oeng uk ung yu yun yut
k:aa aai aak aam aat aau ai ak am an ang ap at au e ei ek eoi ep eu ik im in ing ip it iu o oe oek oeng oi ok ong u ui uk ung ut yun yut
kw:aa aai aak aang ai an ang ik ok ong
l:aa aai aak aam aan aang aap aat aau ai ak am an ang ap at au e ei ek em eng eoi eon eot eu i ik im in ing ip it iu o oe oek oeng oi ok ong ou u uk ung yun yut
m:aa aai aak aan aang aat aau ai ak am an ang at au e ei eng eu i ik in ing it iu o ok ong ou ui uk un ung ut
n:aa aai aam aan aap aat aau ai ak am an ang ap at au e ei eng eoi eot i ik im in ing ip it iu o oek oeng oi ok ong ou uk ung yun
ng:aa aai aak aam aan aang aap aat aau ai ak am an ang ap at au e it o oi ok on ong ot ou
p:aa aai aak aan aang aat aau ai an ang at au e ei ek eng et ik in ing it iu o oi ok ong ou ui uk un ung ut
s:aa aai aak aam aan aang aap aat aau ai ak am an ang ap at au e ei ek eng eoi eon eot i ik im in ing ip it iu o oe oek oeng oi ok ong ou uk ung yu yun yut
t:aa aai aam aan aap aat ai am an ang ap au ek eng eoi eon eot i ik im in ing ip it iu o oe oi ok ong ou uk ung yun yut
w:aa aai aak aan aang aat ai ak an ang at e et i ik ing o ok ong u ui un ut
z:aa aai aak aam aan aang aap aat aau ai ak am an ang ap at au e ek em eng eoi eon eot ep i ik im in ing ip it iu o oe oek oeng oi ok ong ou uk ung yu yun yut
""";
}
