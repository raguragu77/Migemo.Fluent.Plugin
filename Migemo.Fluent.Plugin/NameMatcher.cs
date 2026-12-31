using System.Text;

namespace Migemo.Fluent.Plugin;

/// <summary>空白区切りの入力を、すべての語を含む名前の判定に変換する。</summary>
public sealed class NameMatcher
{
    public const int MinLetters = 3;
    private readonly List<(string Raw, ReadingMatcher? Reading)> _words;
    private readonly bool _ignoreVoicing;

    private NameMatcher(List<(string, ReadingMatcher?)> words, bool ignoreVoicing) => (_words, _ignoreVoicing) = (words, ignoreVoicing);

    /// <summary>ローマ字とみなせる語がなければ null。</summary>
    /// <param name="ignoreVoicing">濁点・半濁点を取り除いた名前と照合する場合は true。</param>
    /// <param name="combine">「isekaitensei」のように、複数の語を続けて入力した場合も対象にするなら true。</param>
    public static NameMatcher? Create(string input, ReadingDictionary dictionary, bool ignoreVoicing = false, bool combine = false)
    {
        var words = input.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(w => (w, IsRomaji(w) ? new ReadingMatcher(w.ToLowerInvariant(), dictionary, combine, ignoreVoicing) : null)).ToList();
        return words.Any(x => x.Item2 != null) ? new NameMatcher(words, ignoreVoicing) : null;
    }

    public static string RemoveVoicing(string s) =>
        s.Normalize(NormalizationForm.FormD).Replace("\u3099", "").Replace("\u309A", "").Normalize(NormalizationForm.FormC);

    internal static bool IsRomaji(string w) =>
        w.Length >= MinLetters && char.IsAsciiLetter(w[0]) && w.All(c => char.IsAsciiLetter(c) || c is '-' or '\'');

    /// <summary>
    /// 一致しなければ 0。先頭からの一致ほど高く、複数の語を続けた一致は 3 以下。
    /// 入力どおりの一致だけなら標準の検索で出るため 0。
    /// </summary>
    public double Score(string name)
    {
        if (Ascii.IsValid(name)) return 0; // 日本語を含まない
        // 濁点・半濁点が分解された名前にも一致させる
        name = name.Normalize(NormalizationForm.FormC);
        string? folded = null;
        bool viaReading = false, viaCombined = false;
        double score = 0;
        foreach (var (raw, reading) in _words)
        {
            int at = name.IndexOf(raw, StringComparison.OrdinalIgnoreCase);
            if (at < 0)
            {
                if (reading == null) return 0;
                viaReading = true;
                folded ??= ReadingMatcher.Fold(name, _ignoreVoicing);
                at = reading.IndexOfWord(folded);
                if (at < 0)
                {
                    if (!reading.MatchCombined(folded, out bool atStart)) return 0;
                    viaCombined = true;
                    score += atStart ? 3 : 2;
                    continue;
                }
            }
            score += at == 0 ? 6 : 4;
        }
        if (!viaReading) return 0;
        score /= _words.Count;
        return viaCombined ? Math.Min(score, 3) : score; // 1語の一致より必ず下にする
    }
}

/// <summary>タブのタイトルの判定。日本語版ブラウザのタブは標準の検索で出ないため、入力どおりの一致も対象にする。</summary>
public sealed class TitleMatcher
{
    public const int MinLength = 2;
    private readonly List<(string Raw, ReadingMatcher? Reading)> _words;

    private TitleMatcher(List<(string, ReadingMatcher?)> words) => _words = words;

    /// <summary>検索できる長さの語がなければ null。英字は3文字、日本語などは2文字から。</summary>
    public static TitleMatcher? Create(string input, ReadingDictionary dictionary)
    {
        string[] words = input.Normalize(NormalizationForm.FormC).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (!words.Any(w => w.Length >= (Ascii.IsValid(w) ? NameMatcher.MinLetters : MinLength))) return null;
        return new TitleMatcher(words.Select(w => (w, NameMatcher.IsRomaji(w) ? new ReadingMatcher(w.ToLowerInvariant(), dictionary, true, false) : null)).ToList());
    }

    /// <summary>一致しなければ 0。先頭からの一致ほど高く、複数の語を続けた一致は低い。</summary>
    public double Score(string title)
    {
        title = title.Normalize(NormalizationForm.FormC);
        string? folded = null;
        double score = 0;
        foreach (var (raw, reading) in _words)
        {
            int at = title.IndexOf(raw, StringComparison.OrdinalIgnoreCase);
            if (at < 0 && reading != null) at = reading.IndexOfWord(folded ??= ReadingMatcher.Fold(title, false));
            if (at >= 0) score += at == 0 ? 6 : 4;
            else if (reading != null && reading.MatchCombined(folded!, out bool atStart)) score += atStart ? 3 : 2;
            else return 0;
        }
        return score / _words.Count;
    }
}
