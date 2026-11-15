using System.Collections.Generic;
using System.Linq;
using OpenUtau.Api;
using OpenUtau.Core.Ustx;
using Pinyin;

namespace Yue2Ja;

[Phonemizer("Cantonese to Japanese Phonemizer", "YUEtoJA", "AzairoNS", language: "ZH-YUE")]
public sealed class CantoneseToJapanesePhonemizer : Phonemizer {
    private USinger? singer;

    public override void SetSinger(USinger singer) => this.singer = singer;

    public override Result Process(Note[] notes, Note? prev, Note? next,
        Note? prevNeighbour, Note? nextNeighbour, Note[] prevs) {
        if (singer is null || notes is null || notes.Length == 0) return CantoneseTiming.Empty;
        var note = notes[0];
        string input = string.IsNullOrWhiteSpace(note.phoneticHint) ? note.lyric : note.phoneticHint;
        if (!CantoneseJyutpingParser.TryParse(input, out var syllable)) return CantoneseTiming.Empty;
        return JapaneseAliasResolver.TryResolve(singer, BasicJapaneseMapper.GetCandidates(syllable), note, out var alias)
            ? CantoneseTiming.AtNoteStart(alias) : CantoneseTiming.Empty;
    }
}
