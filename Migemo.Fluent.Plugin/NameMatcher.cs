using System.Text;
using System.Text.RegularExpressions;

namespace Migemo.Fluent.Plugin;

/// <summary>空白区切りの入力を、すべての語を含む名前の判定に変換する。</summary>
public sealed class NameMatcher
{
    public const int MinLetters = 3;
    private readonly List<(string Raw, Regex? Pattern, Regex? Split)> _words;

    private NameMatcher(List<(string, Regex?, Regex?)> words) => _words = words;

    /// <summary>ローマ字とみなせる語がなければ null。</summary>
    /// <param name="ignoreVoicing">濁点・半濁点を取り除いた名前と照合する場合は true。</param>
    /// <param name="split">続けて入力した語を区切った一致も対象にする場合は true。区切れる語がなければ null を返す。</param>
    public static NameMatcher? Create(string input, Func<string, string> migemo, bool ignoreVoicing = false, bool split = false)
    {
        var words = new List<(string, Regex?, Regex?)>();
        foreach (string w in input.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            Regex? re = null, splitRe = null;
            if (IsRomaji(w))
            {
                string romaji = w.ToLowerInvariant();
                re = WordSplitter.ToRegex(Voicing(migemo(romaji)));
                if (split && WordSplitter.CanSplit(romaji)) splitRe = WordSplitter.ToRegex(Voicing(WordSplitter.Pattern(romaji, migemo)));
            }
            words.Add((w, re, splitRe));
        }
        return words.Any(x => (split ? x.Item3 : x.Item2) != null) ? new NameMatcher(words) : null;

        string Voicing(string pattern) => ignoreVoicing ? RemoveVoicing(pattern) : pattern;
    }

    public static string RemoveVoicing(string s) =>
        s.Normalize(NormalizationForm.FormD).Replace("\u3099", "").Replace("\u309A", "").Normalize(NormalizationForm.FormC);

    internal static bool IsRomaji(string w) =>
        w.Length >= MinLetters && char.IsAsciiLetter(w[0]) && w.All(c => char.IsAsciiLetter(c) || c is '-' or '\'');

    /// <summary>
    /// 一致しなければ 0。先頭からの一致ほど高く、区切って見つけた一致は 3 以下。
    /// 入力どおりの一致だけなら標準の検索で出るため 0。
    /// </summary>
    public double Score(string name)
    {
        if (Ascii.IsValid(name)) return 0; // 日本語を含まない
        // 濁点・半濁点が分解された名前にも一致させる
        name = name.Normalize(NormalizationForm.FormC);
        bool viaMigemo = false, viaSplit = false;
        string? letters = null;
        double score = 0;
        foreach (var (raw, re, split) in _words)
        {
            int at = name.IndexOf(raw, StringComparison.OrdinalIgnoreCase);
            if (at < 0)
            {
                if (re == null) return 0;
                Match m = re.Match(name);
                viaMigemo = true;
                if (!m.Success)
                {
                    letters ??= WordSplitter.RemoveSymbols(name);
                    if (split?.Match(letters) is not { Success: true } s) return 0;
                    viaSplit = true;
                    score += s.Index == 0 ? 3 : 2;
                    continue;
                }
                at = m.Index;
            }
            score += at == 0 ? 6 : 4;
        }
        if (!viaMigemo) return 0;
        score /= _words.Count;
        return viaSplit ? Math.Min(score, 3) : score; // 区切らない一致より必ず下にする
    }
}

/// <summary>
/// タブのタイトルの判定。日本語版ブラウザのタブは標準の検索で出ないため、入力どおりの一致も対象にする。
/// 続けて入力した語は WordSplitter で区切る。
/// </summary>
public sealed class TitleMatcher
{
    public const int MinLength = 2;
    private readonly List<(string Raw, Regex? Pattern, Regex? Split)> _words;

    private TitleMatcher(List<(string, Regex?, Regex?)> words) => _words = words;

    /// <summary>検索できる長さの語がなければ null。英字は3文字、日本語などは2文字から。</summary>
    public static TitleMatcher? Create(string input, Func<string, string> migemo)
    {
        string[] words = input.Normalize(NormalizationForm.FormC).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (!words.Any(w => w.Length >= (Ascii.IsValid(w) ? NameMatcher.MinLetters : MinLength))) return null;
        return new TitleMatcher(words.Select(w =>
        {
            if (!NameMatcher.IsRomaji(w)) return (w, (Regex?)null, (Regex?)null);
            string romaji = w.ToLowerInvariant();
            return (w, WordSplitter.ToRegex(migemo(romaji)), WordSplitter.ToRegex(WordSplitter.Pattern(romaji, migemo)));
        }).ToList());
    }

    /// <summary>一致しなければ 0。先頭からの一致ほど高く、区切って見つけた一致は低い。</summary>
    public double Score(string title)
    {
        title = title.Normalize(NormalizationForm.FormC);
        string? letters = null;
        double score = 0;
        foreach (var (raw, pattern, split) in _words)
        {
            int at = title.IndexOf(raw, StringComparison.OrdinalIgnoreCase);
            if (at < 0 && pattern?.Match(title) is { Success: true } m) at = m.Index;
            if (at >= 0)
            {
                score += at == 0 ? 6 : 4;
                continue;
            }
            // 「ですが、なにか」のような語の途中の記号や空白は無視する
            letters ??= WordSplitter.RemoveSymbols(title);
            if (split?.Match(letters) is not { Success: true } s) return 0;
            score += s.Index == 0 ? 3 : 2;
        }
        return score / _words.Count;
    }
}

/// <summary>「kumodesuga」のように続けて入力したローマ字を、辞書の語に区切って「蜘蛛ですが」に一致させる。</summary>
internal static partial class WordSplitter
{
    private const int MaxParts = 3;
    private const int MaxLength = 24; // 長い入力で区切り方が増えすぎないようにする
    // 辞書の展開は「蜘蛛」を「蜘」のように短縮することがあるため、残りの漢字を2文字まで許す
    private const string RestOfWord = @"[\u4E00-\u9FFF\u3005]{0,2}";

    public static bool CanSplit(string word) => word.Length <= MaxLength && CutPoints(word, 0).Any();

    // 日本語の音は母音か「ん」で終わるため、その後ろだけで区切る
    private static IEnumerable<int> CutPoints(string word, int from)
    {
        for (int i = from + NameMatcher.MinLetters; i <= word.Length - NameMatcher.MinLetters; i++)
            if ("aiueon".Contains(word[i - 1])) yield return i;
    }

    public static string Pattern(string word, Func<string, string> migemo)
    {
        var cache = new Dictionary<string, string>();
        return From(0, 1);

        string Expand(string s) => cache.TryGetValue(s, out string? p) ? p : cache[s] = $"(?:{migemo(s)}){RestOfWord}";

        // 先頭が同じ区切り方をまとめ、同じ語を何度も照合しないようにする
        string From(int start, int parts)
        {
            var patterns = new List<string> { Expand(word[start..]) };
            if (parts < MaxParts && word.Length <= MaxLength)
                foreach (int i in CutPoints(word, start)) patterns.Add(Expand(word[start..i]) + From(i, parts + 1));
            return $"(?:{string.Join('|', patterns)})";
        }
    }

    public static Regex? ToRegex(string pattern)
    {
        try { return new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); }
        catch (ArgumentException) { return null; } // 正規表現として読めない場合は文字どおりの照合だけにする
    }

    public static string RemoveSymbols(string s) => Symbols().Replace(s, "");

    [GeneratedRegex(@"[\s\p{P}\p{S}]")]
    private static partial Regex Symbols();
}
