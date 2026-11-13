namespace Dengjen.Core;

/// <summary>A sentence's place in a .NET string, in UTF-16 code units.</summary>
public readonly record struct SentenceRange(int Start, int Length)
{
    public int End => Start + Length;

    public string TextOf(string text) => text.Substring(Start, Length);
}

/// <summary>Sentence splitting and file reading from libdengjen_app.</summary>
public static class TextTools
{
    /// <summary>The sentences a read-aloud session speaks one at a time.</summary>
    public static IReadOnlyList<SentenceRange> Sentences(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var bytes = NativeApp.ToCString(text);
        var error = default(NativeApp.ExternError);
        unsafe
        {
            fixed (byte* pointer = bytes)
            {
                var sentences = NativeApp.libdengjenAppSentences(pointer, out var length, ref error);
                NativeApp.ThrowIfFailed(ref error);
                try
                {
                    var result = new SentenceRange[(int)length];
                    for (var i = 0; i < result.Length; i++)
                    {
                        var start = (int)sentences[i].Utf16Start;
                        result[i] = new SentenceRange(start, (int)sentences[i].Utf16End - start);
                    }
                    return result;
                }
                finally
                {
                    NativeApp.libdengjenAppFreeSentences(sentences, length);
                }
            }
        }
    }

    /// <summary>The index of the sentence under the caret, or of the next one; -1 past the last.</summary>
    public static int SentenceAt(IReadOnlyList<SentenceRange> sentences, int caret)
    {
        ArgumentNullException.ThrowIfNull(sentences);
        for (var i = 0; i < sentences.Count; i++)
        {
            if (caret < sentences[i].End)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>The plain text of a .txt, .md or .html file.</summary>
    /// <exception cref="DengjenException">The file is missing, unreadable, not text, or of another type.</exception>
    public static string ReadFile(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        var bytes = NativeApp.ToCString(path);
        var error = default(NativeApp.ExternError);
        unsafe
        {
            fixed (byte* pointer = bytes)
            {
                var text = NativeApp.libdengjenAppTextFromFile(pointer, ref error);
                NativeApp.ThrowIfFailed(ref error);
                return NativeApp.TakeString(text);
            }
        }
    }

    /// <summary>Whether the loaded libdengjen_app matches the ABI this app was built against.</summary>
    public static bool NativeLibraryMatches() => NativeApp.libdengjenAppAbiVersion() == NativeApp.AbiVersion;
}
