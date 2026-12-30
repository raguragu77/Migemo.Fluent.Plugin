using System.Collections.Concurrent;
using System.Drawing;
using System.Runtime.InteropServices;

namespace Migemo.Fluent.Plugin;

/// <summary>
/// クラウドやネットワークのドライブにあるファイル用のアイコン。
/// 標準のサムネイル作成はファイルの中身を読むため、ダウンロードが終わるまで結果が表示されない。
/// </summary>
public static class SlowDriveIcon
{
    private static readonly ConcurrentDictionary<string, bool> Slow = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>rclone などの FUSE ドライブかネットワークドライブなら true。</summary>
    public static bool IsSlow(string path)
    {
        string root = Path.GetPathRoot(path) ?? "";
        if (root.StartsWith(@"\\")) return true;
        return root.Length > 0 && Slow.GetOrAdd(root, static r =>
        {
            try
            {
                var drive = new DriveInfo(r);
                return drive.DriveType == DriveType.Network || drive.DriveFormat.StartsWith("FUSE", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return false; }
        });
    }

    /// <summary>ファイルを開かず、拡張子だけから標準のアイコンを取得する。取得できなければ null。</summary>
    public static Bitmap? Get(string fileName, bool isDirectory)
    {
        var info = new SHFILEINFO();
        // 実在しない名前と属性を渡すと、シェルはファイルを参照しない
        string name = isDirectory ? "folder" : "file" + Path.GetExtension(fileName);
        uint attributes = isDirectory ? 0x10u : 0x80u; // DIRECTORY : NORMAL
        if (SHGetFileInfo(name, attributes, ref info, (uint)Marshal.SizeOf<SHFILEINFO>(), 0x4000 | 0x10) == IntPtr.Zero) return null; // SYSICONINDEX | USEFILEATTRIBUTES
        Guid iid = new("46EB5926-582E-4017-9FDF-E8998DAA0950"); // IImageList
        if (SHGetImageList(2, ref iid, out IntPtr list) != 0) return null; // 48px
        IntPtr icon = IntPtr.Zero;
        try
        {
            icon = ImageList_GetIcon(list, info.iIcon, 1); // TRANSPARENT
            if (icon == IntPtr.Zero) return null;
            using Icon managed = Icon.FromHandle(icon);
            return managed.ToBitmap();
        }
        finally
        {
            if (icon != IntPtr.Zero) DestroyIcon(icon);
            Marshal.Release(list);
        }
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr SHGetFileInfo(string path, uint attributes, ref SHFILEINFO info, uint size, uint flags);
    [DllImport("shell32.dll")] private static extern int SHGetImageList(int size, ref Guid iid, out IntPtr list);
    [DllImport("comctl32.dll")] private static extern IntPtr ImageList_GetIcon(IntPtr list, int index, uint flags);
    [DllImport("user32.dll")] private static extern bool DestroyIcon(IntPtr icon);
}