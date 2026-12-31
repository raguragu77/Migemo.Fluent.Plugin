using System.Text;

namespace Migemo.Fluent.Plugin;

/// <summary>
/// 「読み TAB 語 TAB 語…」を読みの順に並べた UTF-8 の辞書。
/// メモリを節約するため、ファイルの内容をそのまま持ち、必要な行だけを文字列にする。
/// </summary>
public sealed class ReadingDictionary
{
    private readonly byte[] _data;
    private readonly int[] _lines; // 各行の先頭。末尾にデータの終わりを加える

    public ReadingDictionary(string path)
    {
        _data = File.ReadAllBytes(path);
        var lines = new List<int>(300_000) { 0 };
        for (int at = 0, n; (n = _data.AsSpan(at).IndexOf((byte)'\n')) >= 0;) lines.Add(at += n + 1);
        if (lines[^1] != _data.Length) throw new InvalidDataException("辞書が途中で切れています");
        _lines = lines.ToArray();
    }

    /// <summary>読みが一致する語を加える。exact でなければ、その読みで始まる語をすべて加える。</summary>
    public void Find(string reading, bool exact, List<string> words)
    {
        byte[] key = Encoding.UTF8.GetBytes(exact ? reading + "\t" : reading);
        int low = 0, high = _lines.Length - 1;
        while (low < high)
        {
            int middle = (low + high) / 2;
            if (Line(middle).SequenceCompareTo(key) < 0) low = middle + 1;
            else high = middle;
        }
        for (; low < _lines.Length - 1 && Line(low).StartsWith(key); low++)
        {
            ReadOnlySpan<byte> rest = Line(low);
            for (int tab; (tab = rest.IndexOf((byte)'\t')) >= 0;)
            {
                rest = rest[(tab + 1)..];
                int end = rest.IndexOf((byte)'\t');
                words.Add(Encoding.UTF8.GetString(end < 0 ? rest : rest[..end]));
            }
        }
    }

    private ReadOnlySpan<byte> Line(int i) => _data.AsSpan(_lines[i], _lines[i + 1] - 1 - _lines[i]);
}
