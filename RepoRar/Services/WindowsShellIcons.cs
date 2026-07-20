using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace RepoRar.Services;

/// <summary>Нативные иконки оболочки Windows (жёлтая папка и т.д.).</summary>
public static class WindowsShellIcons
{
    private const uint ShgfiIcon = 0x000000100;
    private const uint ShgfiSmallicon = 0x000000001;
    private const uint ShgfiUsefileattributes = 0x000000010;
    private const uint FileAttributeDirectory = 0x00000010;

    private static ImageSource? _folderSmall;

    public static ImageSource FolderSmall => _folderSmall ??= LoadFolderSmall();

    private static ImageSource LoadFolderSmall()
    {
        var path = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        if (string.IsNullOrEmpty(path) || !Directory.Exists(path))
        {
            path = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
        }

        var shfi = new SHFILEINFO();
        var flags = ShgfiIcon | ShgfiSmallicon;
        var res = SHGetFileInfo(path, 0, ref shfi, (uint)Marshal.SizeOf<SHFILEINFO>(), flags);
        if (res == IntPtr.Zero || shfi.hIcon == IntPtr.Zero)
        {
            flags = ShgfiIcon | ShgfiSmallicon | ShgfiUsefileattributes;
            SHGetFileInfo("Folder", FileAttributeDirectory, ref shfi, (uint)Marshal.SizeOf<SHFILEINFO>(), flags);
        }

        if (shfi.hIcon == IntPtr.Zero)
        {
            return DrawingImage(System.Windows.Media.Color.FromRgb(255, 220, 60));
        }

        try
        {
            var src = Imaging.CreateBitmapSourceFromHIcon(
                shfi.hIcon,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            src.Freeze();
            return src;
        }
        finally
        {
            DestroyIcon(shfi.hIcon);
        }
    }

    private static ImageSource DrawingImage(Color fill)
    {
        var dv = new DrawingVisual();
        using (var dc = dv.RenderOpen())
        {
            dc.DrawRectangle(new SolidColorBrush(fill), null, new Rect(0, 0, 16, 16));
        }

        var rtb = new RenderTargetBitmap(16, 16, 96, 96, PixelFormats.Pbgra32);
        rtb.Render(dv);
        rtb.Freeze();
        return rtb;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szDisplayName;

        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
        public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(nint hIcon);
}
