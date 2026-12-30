using System.Text;
using System.Text.RegularExpressions;

namespace Migemo.Fluent.Plugin;

/// <summary>空白区切りの入力を、すべての語を含む名前の判定に変換する。</summary>
public sealed class NameMatcher
{
    public const int MinLetters = 3;
    private readonly List<(string Raw, Regex? Pattern)> _words;

    private NameMatcher(List<(string, Regex?)> words) => _words = words;

    /// <summary>ローマ字とみなせる語がなければ null。</summary>
    /// <param name="ignoreVoicing">濁点・半濁点を取り除いた名前と照合する場合は true。</param>
    public static NameMatcher? Create(string input, Func<string, string> migemo, bool ignoreVoicing = false)
    {
        var words = new List<(string, Regex?)>();
        foreach (string w in input.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            Regex? re = null;
            if (IsRomaji(w))
            {
                string pattern = migemo(w.ToLowerInvariant());
                if (ignoreVoicing) pattern = RemoveVoicing(pattern);
                try { re = new Regex(pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant); }
                catch (ArgumentException) { } // 正規表現として読めない場合は文字どおりに照合する
            }
            words.Add((w, re));
        }
        return words.Any(x => x.Item2 != null) ? new NameMatcher(words) : null;
    }

    public static string RemoveVoicing(string s) =>
        s.Normalize(NormalizationForm.FormD).Replace("\u3099", "").Replace("\u309A", "").Normalize(NormalizationForm.FormC);

    private static bool IsRomaji(string w) =>
        w.Length >= MinLetters && char.IsAsciiLetter(w[0]) && w.All(c => char.IsAsciiLetter(c) || c is '-' or '\'');

    /// <summary>一致しなければ 0。先頭からの一致ほど高い。入力どおりの一致だけなら標準の検索で出るため 0。</summary>
    public double Score(string name)
    {
        if (Ascii.IsValid(name)) return 0; // 日本語を含まない
        // 濁点・半濁点が分解された名前にも一致させる
        name = name.Normalize(NormalizationForm.FormC);
        bool viaMigemo = false;
        double score = 0;
        foreach (var (raw, re) in _words)
        {
            int at = name.IndexOf(raw, StringComparison.OrdinalIgnoreCase);
            if (at < 0)
            {
                if (re == null) return 0;
                Match m = re.Match(name);
                if (!m.Success) return 0;
                at = m.Index;
                viaMigemo = true;
            }
            score += at == 0 ? 6 : 4;
        }
        return viaMigemo ? score / _words.Count : 0;
    }
}
