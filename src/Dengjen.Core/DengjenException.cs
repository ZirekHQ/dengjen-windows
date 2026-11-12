namespace Dengjen.Core;

/// <summary>An error reported by a dengjen native library, with its numeric code.</summary>
public sealed class DengjenException : Exception
{
    public const int NullPointer = 22;
    public const int InvalidUtf8 = 20;
    public const int Io = 70;
    public const int UnsupportedFormat = 80;
    public const int NotText = 81;

    public DengjenException()
    {
    }

    public DengjenException(string message)
        : base(message)
    {
    }

    public DengjenException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public DengjenException(int code, string message)
        : base(message)
    {
        Code = code;
    }

    public int Code { get; }
}
