using System;
using System.IO;
using UnityEngine;

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Runtime.InteropServices;
using System.Text;
#endif

internal static class PlayerAvatarFile
{
    internal const int Custom = -1;
    private const int MaxBytes = 8 * 1024 * 1024;
    private static string AvatarPath => Path.Combine(Application.persistentDataPath, "commander-avatar");

    internal static byte[] Pick(out string error)
    {
        error = "";
        string path = PickPath();
        if (string.IsNullOrEmpty(path)) return null;
        try
        {
            string extension = Path.GetExtension(path).ToLowerInvariant();
            if (extension != ".png" && extension != ".jpg" && extension != ".jpeg")
                error = "Chọn ảnh PNG hoặc JPG.";
            else if (new FileInfo(path).Length > MaxBytes)
                error = "Ảnh cần nhỏ hơn 8 MB.";
            else
            {
                var bytes = File.ReadAllBytes(path);
                if (bytes.Length <= MaxBytes) return bytes;
                error = "Ảnh cần nhỏ hơn 8 MB.";
            }
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            error = "Không đọc được ảnh đã chọn.";
        }
        return null;
    }

    internal static Texture2D Decode(byte[] bytes)
    {
        if (bytes == null) return null;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (texture.LoadImage(bytes, true) && texture.width <= 4096 && texture.height <= 4096)
            return texture;
        UnityEngine.Object.Destroy(texture);
        return null;
    }

    internal static Texture2D Load()
    {
        try
        {
            return File.Exists(AvatarPath) && new FileInfo(AvatarPath).Length <= MaxBytes
                ? Decode(File.ReadAllBytes(AvatarPath)) : null;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            return null;
        }
    }

    internal static bool Save(byte[] bytes)
    {
        try
        {
            string temporary = AvatarPath + ".tmp";
            File.WriteAllBytes(temporary, bytes);
            if (File.Exists(AvatarPath)) File.Replace(temporary, AvatarPath, null);
            else File.Move(temporary, AvatarPath);
            return true;
        }
        catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string PickPath()
    {
#if UNITY_EDITOR
        return UnityEditor.EditorUtility.OpenFilePanelWithFilters("Chọn ảnh đại diện", "", new[] { "Ảnh PNG hoặc JPG", "png,jpg,jpeg" });
#elif UNITY_STANDALONE_WIN
        var dialog = new OpenFileDialog
        {
            size = Marshal.SizeOf<OpenFileDialog>(),
            owner = GetActiveWindow(),
            filter = "Ảnh PNG hoặc JPG\0*.png;*.jpg;*.jpeg\0\0",
            file = new StringBuilder(32768),
            fileCapacity = 32768,
            title = "Chọn ảnh đại diện",
            flags = 0x00080000 | 0x00001000 | 0x00000800 | 0x00000008
        };
        return GetOpenFileName(dialog) ? dialog.file.ToString() : "";
#else
        return "";
#endif
    }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private sealed class OpenFileDialog
    {
        public int size;
        public IntPtr owner, instance;
        public string filter, customFilter;
        public int customFilterCapacity, filterIndex;
        public StringBuilder file;
        public int fileCapacity;
        public string fileTitle;
        public int fileTitleCapacity;
        public string initialDirectory, title;
        public int flags;
        public ushort fileOffset, fileExtension;
        public string defaultExtension;
        public IntPtr customData, hook;
        public string template;
        public IntPtr reserved;
        public int reservedFlags, flagsEx;
    }

    [DllImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetOpenFileName([In, Out] OpenFileDialog dialog);

    [DllImport("user32.dll")]
    private static extern IntPtr GetActiveWindow();
#endif
}
