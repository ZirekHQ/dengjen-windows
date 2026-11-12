using System.Runtime.InteropServices;
using System.Text;

namespace Dengjen.Core;

/// <summary>P/Invoke declarations for libdengjen_app (ZirekHQ/dengjen, crates/frontends/capi-app).</summary>
internal static partial class NativeApp
{
    private const string Library = "libdengjen_app";

    public const uint AbiVersion = 1;

    [StructLayout(LayoutKind.Sequential)]
    public struct ExternError
    {
        public int Code;
        public IntPtr Message;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct AppSentence
    {
        public nuint ByteStart;
        public nuint ByteEnd;
        public nuint Utf16Start;
        public nuint Utf16End;
    }

    [LibraryImport(Library)]
    public static partial uint libdengjenAppAbiVersion();

    [LibraryImport(Library)]
    public static unsafe partial AppSentence* libdengjenAppSentences(byte* text, out nuint length, ref ExternError error);

    [LibraryImport(Library)]
    public static unsafe partial void libdengjenAppFreeSentences(AppSentence* sentences, nuint length);

    [LibraryImport(Library)]
    public static unsafe partial IntPtr libdengjenAppTextFromFile(byte* path, ref ExternError error);

    [LibraryImport(Library)]
    public static partial void libdengjenAppFreeString(IntPtr text);

    /// <summary>NUL-terminated UTF-8, with any NUL inside replaced by a space so UTF-16 offsets stay valid.</summary>
    public static byte[] ToCString(string text)
    {
        var withoutNul = text.Replace('\0', ' ');
        var bytes = new byte[Encoding.UTF8.GetByteCount(withoutNul) + 1];
        Encoding.UTF8.GetBytes(withoutNul, bytes);
        return bytes;
    }

    /// <summary>Throws for a failed call and releases the library-owned message.</summary>
    public static void ThrowIfFailed(ref ExternError error)
    {
        if (error.Code == 0)
        {
            return;
        }
        var message = Marshal.PtrToStringUTF8(error.Message) ?? "unknown error";
        libdengjenAppFreeString(error.Message);
        var code = error.Code;
        error = default;
        throw new DengjenException(code, message);
    }

    public static string TakeString(IntPtr text)
    {
        try
        {
            return Marshal.PtrToStringUTF8(text) ?? string.Empty;
        }
        finally
        {
            libdengjenAppFreeString(text);
        }
    }
}
