using System.Globalization;
using System.Speech.Synthesis;
using Dengjen.Core;

namespace Dengjen.App;

/// <summary>
/// Speaks sentences with an installed SAPI5 voice: the Dengjen voice the installer registers, or
/// any other the person picks.
/// </summary>
internal sealed class SapiSpeaker : ISentenceSpeaker, IDisposable
{
    private const string DengjenPrefix = "Dengjen";

    private readonly SpeechSynthesizer synthesizer = new();

    public SapiSpeaker()
    {
        synthesizer.SetOutputToDefaultAudioDevice();
    }

    /// <summary>The voice to speak with, or <c>null</c> for the system default.</summary>
    public string? Voice { get; set; }

    /// <summary>SAPI's rate, from -10 to 10; 0 is the voice's own speed.</summary>
    public int Rate { get; set; }

    /// <summary>Enabled voice names, Dengjen's first.</summary>
    public static IReadOnlyList<string> InstalledVoices()
    {
        using var synthesizer = new SpeechSynthesizer();
        // Every language's voices, not only those for the current culture.
#pragma warning disable CA1304
        return synthesizer.GetInstalledVoices()
#pragma warning restore CA1304
            .Where(voice => voice.Enabled)
            .Select(voice => voice.VoiceInfo.Name)
            .OrderBy(name => name.StartsWith(DengjenPrefix, StringComparison.Ordinal) ? 0 : 1)
            .ThenBy(name => name, StringComparer.Create(CultureInfo.CurrentCulture, ignoreCase: true))
            .ToList();
    }

    public static bool IsDengjen(string voice) =>
        voice.StartsWith(DengjenPrefix, StringComparison.Ordinal);

    public async Task SpeakAsync(string sentence, CancellationToken cancellationToken)
    {
        Configure(synthesizer, Voice, Rate);
        var prompt = new Prompt(sentence);
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        void OnCompleted(object? sender, SpeakCompletedEventArgs e)
        {
            if (e.Prompt != prompt)
            {
                return;
            }
            synthesizer.SpeakCompleted -= OnCompleted;
            if (e.Cancelled)
            {
                done.TrySetCanceled(cancellationToken);
            }
            else if (e.Error is not null)
            {
                done.TrySetException(e.Error);
            }
            else
            {
                done.TrySetResult();
            }
        }

        synthesizer.SpeakCompleted += OnCompleted;
        using var registration = cancellationToken.Register(() => synthesizer.SpeakAsyncCancel(prompt));
        synthesizer.SpeakAsync(prompt);
        await done.Task.ConfigureAwait(false);
    }

    /// <summary>Writes all of <paramref name="text"/> to a WAV file, off the UI thread.</summary>
    public static Task SaveAsync(string text, string? voice, int rate, string path) =>
        Task.Run(() =>
        {
            using var synthesizer = new SpeechSynthesizer();
            Configure(synthesizer, voice, rate);
            synthesizer.SetOutputToWaveFile(path);
            synthesizer.Speak(text);
            synthesizer.SetOutputToNull();
        });

    public void Dispose()
    {
        synthesizer.SpeakAsyncCancelAll();
        synthesizer.Dispose();
    }

    private static void Configure(SpeechSynthesizer synthesizer, string? voice, int rate)
    {
        if (voice is not null && synthesizer.Voice.Name != voice)
        {
            synthesizer.SelectVoice(voice);
        }
        synthesizer.Rate = Math.Clamp(rate, -10, 10);
    }
}
