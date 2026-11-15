using Classic;
using OpenUtau.Core.Ustx;

namespace Yue2Ja;

// Reuse the same official presamp parser as JapanesePresampPhonemizer.
internal sealed record JapaneseAliasSettings(string VcPad, string VcvPad) {
    public static JapaneseAliasSettings Default { get; } = new(" ", " ");

    public static JapaneseAliasSettings FromSinger(USinger? singer) {
        if (singer is null || string.IsNullOrEmpty(singer.Location)) return Default;
        var presamp = new Presamp();
        presamp.ReadPresampIni(singer.Location, singer.TextFileEncoding);
        return new(presamp.AliasRules.VCPAD, presamp.AliasRules.VCVPAD);
    }
}
