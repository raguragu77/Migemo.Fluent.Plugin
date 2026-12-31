using System.Numerics;
using System.Text;

namespace Migemo.Fluent.Plugin;

/// <summary>
/// ローマ字1語と名前の照合。名前の各位置から「かな」か「辞書の語」で入力の読みを進められるかを調べる。
/// 名前は Fold で表記をそろえてから渡す。
/// </summary>
public sealed class ReadingMatcher
{
    private const int MaxNodes = 62;   // 読みの木の節を ulong のビットで表す
    private const int End = 63;        // 読みを最後まで進めた状態
    private const int ShortReading = 4; // これより短い読みでは、漢字1文字の語を組み合わせない（無関係な一致が増えるため）
    private const int MaxCost = 2;      // 漢字1文字の語を組み合わせてよい量。読みが1文字なら2、それ以外は1と数える

    private readonly record struct Edge(string Word, byte From, byte To, byte Cost);

    private readonly Dictionary<char, string[]> _direct;
    private readonly Dictionary<char, Edge[]> _edges;

    /// <param name="combine">「異世界転生」のように、複数の語を続けた読みにも一致させる場合は true。</param>
    /// <param name="ignoreVoicing">濁点・半濁点を取り除いた名前と照合する場合は true。</param>
    public ReadingMatcher(string romaji, ReadingDictionary dictionary, bool combine, bool ignoreVoicing)
    {
        IReadOnlyCollection<string> readings = Romaji.ToHiragana(romaji);
        var words = new List<string> { romaji };
        words.AddRange(readings);
        dictionary.Find(romaji, false, words); // 英単語からカタカナ
        foreach (string reading in readings) dictionary.Find(reading, false, words);
        _direct = Shortest(words.Select(w => Fold(w, ignoreVoicing))).GroupBy(w => w[0]).ToDictionary(g => g.Key, g => g.ToArray());
        _edges = combine ? CreateEdges(readings, dictionary, ignoreVoicing) : [];
    }

    /// <summary>かなや辞書の1語に一致した位置。なければ -1。</summary>
    public int IndexOfWord(string name)
    {
        for (int i = 0; i < name.Length; i++)
            if (_direct.TryGetValue(name[i], out string[]? words))
                foreach (string word in words)
                    if (name.AsSpan(i).StartsWith(word, StringComparison.Ordinal)) return i;
        return -1;
    }

    /// <summary>複数の語を続けた読みに一致するか。語の間の記号や空白は無視する。</summary>
    public bool MatchCombined(string name, out bool atStart)
    {
        atStart = false;
        if (_edges.Count == 0) return false;
        int length = name.Length;
        bool small = length < 60;
        // 位置ごとに、進められた節の集合、そのうち名前の先頭から続くもの、節ごとの最小の量を持つ
        Span<ulong> reached = small ? stackalloc ulong[length + 1] : new ulong[length + 1];
        Span<ulong> fromStart = small ? stackalloc ulong[length + 1] : new ulong[length + 1];
        Span<byte> costs = small ? stackalloc byte[(length + 1) * 64] : new byte[(length + 1) * 64];
        reached.Clear();
        fromStart.Clear();
        costs.Fill(byte.MaxValue);
        fromStart[0] = 1;
        bool found = false;
        for (int i = 0; i < length; i++)
        {
            reached[i] |= 1;
            costs[i * 64] = 0;
            ulong nodes = reached[i];
            if (nodes != 1 && !char.IsLetterOrDigit(name[i]))
                for (ulong rest = nodes & ~1UL; rest != 0; rest &= rest - 1)
                    Reach(reached, fromStart, costs, i, i + 1, BitOperations.TrailingZeroCount(rest), BitOperations.TrailingZeroCount(rest), 0);
            if (!_edges.TryGetValue(name[i], out Edge[]? edges)) continue;
            foreach (Edge edge in edges)
            {
                if ((nodes >> edge.From & 1) == 0 || costs[i * 64 + edge.From] + edge.Cost > MaxCost) continue;
                if (edge.Word.Length > 1 && !name.AsSpan(i).StartsWith(edge.Word, StringComparison.Ordinal)) continue;
                if (edge.To != End) Reach(reached, fromStart, costs, i, i + edge.Word.Length, edge.From, edge.To, edge.Cost);
                else
                {
                    found = true;
                    if ((fromStart[i] >> edge.From & 1) == 0) continue;
                    atStart = true;
                    return true;
                }
            }
        }
        return found;

        static void Reach(Span<ulong> reached, Span<ulong> fromStart, Span<byte> costs, int at, int to, int fromNode, int toNode, int cost)
        {
            reached[to] |= 1UL << toNode;
            fromStart[to] |= (fromStart[at] >> fromNode & 1) << toNode;
            ref byte current = ref costs[to * 64 + toNode];
            current = (byte)Math.Min(current, costs[at * 64 + fromNode] + cost);
        }
    }

    /// <summary>全角と半角、大文字と小文字、カタカナとひらがなの違いをなくす。</summary>
    public static string Fold(string s, bool ignoreVoicing)
    {
        s = s.Normalize(NormalizationForm.FormKC).ToLowerInvariant();
        if (ignoreVoicing) s = NameMatcher.RemoveVoicing(s);
        return string.Create(s.Length, s, static (to, from) =>
        {
            for (int i = 0; i < from.Length; i++) to[i] = from[i] is >= 'ァ' and <= 'ヶ' ? (char)(from[i] - 0x60) : from[i];
        });
    }

    private static Dictionary<char, Edge[]> CreateEdges(IReadOnlyCollection<string> readings, ReadingDictionary dictionary, bool ignoreVoicing)
    {
        // 入力の途中では読みが複数あるため、共通の先頭をまとめた木にする
        var children = new List<Dictionary<char, int>> { new() };
        var leaves = new HashSet<int>();
        foreach (string reading in readings)
        {
            int node = 0;
            foreach (char c in reading)
            {
                if (!children[node].TryGetValue(c, out int child))
                {
                    child = children[node][c] = children.Count;
                    children.Add([]);
                }
                node = child;
            }
            leaves.Add(node);
        }
        if (children.Count > MaxNodes || readings.Count == 0) return [];
        bool isShort = readings.Min(r => r.Count(c => !"ゃゅょぁぃぅぇぉ".Contains(c))) < ShortReading;

        var edges = new Dictionary<(int From, int To, string Word), int>();
        var found = new List<string>();
        for (int node = 0; node < children.Count; node++)
        {
            foreach (var (c, child) in children[node])
            {
                AddEdge(node, child, c.ToString(), 0);
                if (leaves.Contains(child)) AddEdge(node, End, c.ToString(), 0);
            }
            Walk(node, node, "");
        }
        return edges.Select(e => new Edge(e.Key.Word, (byte)e.Key.From, (byte)e.Key.To, (byte)e.Value))
            .GroupBy(e => e.Word[0]).ToDictionary(g => g.Key, g => g.ToArray());

        void Walk(int from, int node, string reading)
        {
            if (reading != "")
            {
                AddWords(from, node, reading, true);
                // 最後の語は途中まででもよい。ただし読みが1文字では候補が多すぎるため、ちょうどの語だけにする
                if (from != 0 && leaves.Contains(node)) AddWords(from, End, reading, reading.Length == 1);
            }
            foreach (var (c, child) in children[node]) Walk(from, child, reading + c);
        }

        void AddWords(int from, int to, string reading, bool exact)
        {
            found.Clear();
            dictionary.Find(reading, exact, found);
            foreach (string word in found)
                if (word.Length > 1) AddEdge(from, to, word, 0);
                else if (!isShort) AddEdge(from, to, word, reading.Length == 1 ? 2 : 1);
        }

        void AddEdge(int from, int to, string word, int cost)
        {
            word = Fold(word, ignoreVoicing);
            if (word == "") return;
            if (!edges.TryGetValue((from, to, word), out int current) || cost < current) edges[(from, to, word)] = cost;
        }
    }

    /// <summary>「写」があれば「写真」は要らないため、ほかの語で始まる語を省く。</summary>
    private static IEnumerable<string> Shortest(IEnumerable<string> words)
    {
        string? last = null;
        foreach (string word in words.Where(w => w != "").Order(StringComparer.Ordinal))
            if (last == null || !word.StartsWith(last, StringComparison.Ordinal)) yield return last = word;
    }
}
