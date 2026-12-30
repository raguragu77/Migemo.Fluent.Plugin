using System.Runtime.InteropServices;
using System.Text;

namespace Migemo.Fluent.Plugin;

/// <summary>C/Migemo の呼び出し。DLL はスレッドセーフではないため lock する。</summary>
public sealed class MigemoEngine
{
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate IntPtr OpenFn(byte[] dict);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate IntPtr QueryFn(IntPtr m, byte[] query);
    [UnmanagedFunctionPointer(CallingConvention.StdCall)] private delegate void ReleaseFn(IntPtr m, IntPtr p);

    private readonly object _lock = new();
    private readonly IntPtr _handle;
    private readonly QueryFn _query;
    private readonly ReleaseFn _release;

    public MigemoEngine(string baseDir)
    {
        IntPtr lib = NativeLibrary.Load(Path.Combine(baseDir, "migemo.dll"));
        T Fn<T>(string n) where T : Delegate => Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(lib, n));
        _query = Fn<QueryFn>("migemo_query");
        _release = Fn<ReleaseFn>("migemo_release");
        // 辞書のパスは ANSI で渡す必要がある
        byte[] path = Ansi(Path.Combine(baseDir, "dict", "migemo-dict"));
        _handle = Fn<OpenFn>("migemo_open")(path);
        if (_handle == IntPtr.Zero) throw new FileNotFoundException("migemo-dict を読み込めません");
    }

    private static byte[] Ansi(string s)
    {
        IntPtr p = Marshal.StringToHGlobalAnsi(s);
        try
        {
            int n = 0;
            while (Marshal.ReadByte(p, n) != 0) n++;
            var b = new byte[n + 1];
            Marshal.Copy(p, b, 0, n);
            return b;
        }
        finally { Marshal.FreeHGlobal(p); }
    }

    public string Query(string romaji)
    {
        lock (_lock)
        {
            IntPtr p = _query(_handle, Encoding.UTF8.GetBytes(romaji + "\0"));
            if (p == IntPtr.Zero) return "";
            try { return Marshal.PtrToStringUTF8(p) ?? ""; }
            finally { _release(_handle, p); }
        }
    }
}
