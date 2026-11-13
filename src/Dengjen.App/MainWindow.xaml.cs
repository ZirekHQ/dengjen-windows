using Dengjen.Core;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage.Pickers;

namespace Dengjen.App;

public sealed partial class MainWindow : Window, IDisposable
{
    private const string VoiceDownloads = "https://github.com/ZirekHQ/dengjen/releases";

    private static readonly string[] OpenTypes = [".txt", ".text", ".md", ".markdown", ".htm", ".html", ".xhtml"];

    private readonly SapiSpeaker speaker = new();
    private readonly ReadAloudSession session;

    public MainWindow()
    {
        InitializeComponent();
        AppWindow.Resize(new Windows.Graphics.SizeInt32(900, 640));
        session = new ReadAloudSession(speaker);
        session.SentenceStarted += (_, range) => OnUiThread(() => Highlight(range));
        session.Finished += (_, _) => OnUiThread(ShowStopped);
        session.Failed += (_, error) => OnUiThread(() =>
        {
            ShowStopped();
            Show(InfoBarSeverity.Error, "Speech failed", error.Message);
        });
        Closed += (_, _) => Dispose();
        LoadVoices();
    }

    public void Dispose()
    {
        session.Dispose();
        speaker.Dispose();
    }

    private void OnUiThread(Action action) => DispatcherQueue.TryEnqueue(() => action());

    private void LoadVoices()
    {
        var voices = SapiSpeaker.InstalledVoices();
        foreach (var voice in voices)
        {
            Voices.Items.Add(voice);
        }
        if (voices.Count > 0)
        {
            Voices.SelectedIndex = 0;
        }
        if (!voices.Any(SapiSpeaker.IsDengjen))
        {
            Show(
                InfoBarSeverity.Informational,
                "The Dengjen Kurmanji voice is not installed",
                $"Install Dengjen from {VoiceDownloads} to hear Kurmanji. Other installed voices still work.");
        }
    }

    private void Show(InfoBarSeverity severity, string title, string message)
    {
        Message.Severity = severity;
        Message.Title = title;
        Message.Message = message;
        Message.IsOpen = true;
    }

    private void Highlight(SentenceRange range)
    {
        if (range.End <= Editor.Text.Length)
        {
            Editor.Select(range.Start, range.Length);
        }
    }

    private void ShowPlaying(bool playing)
    {
        PlayIcon.Symbol = playing ? Symbol.Pause : Symbol.Play;
        var name = playing ? "Pause" : "Play";
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(PlayButton, name);
        ToolTipService.SetToolTip(PlayButton, $"{name} (F5)");
        Editor.IsReadOnly = session.State != ReadAloudState.Stopped;
    }

    private void ShowStopped()
    {
        ShowPlaying(false);
        Editor.IsReadOnly = false;
    }

    private async Task StartReadingAsync(int caret)
    {
        var text = Editor.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            Show(InfoBarSeverity.Informational, "Nothing to read", "Type, paste or open some text first.");
            return;
        }
        // A caret at the very end means "read it all", not "read nothing".
        await session.PlayAsync(text, caret >= text.Length ? 0 : caret);
        ShowPlaying(session.State == ReadAloudState.Playing);
    }

    private async void Play_Click(object sender, RoutedEventArgs e)
    {
        switch (session.State)
        {
            case ReadAloudState.Playing:
                await session.PauseAsync();
                ShowPlaying(false);
                break;
            case ReadAloudState.Paused:
                session.Resume();
                ShowPlaying(true);
                break;
            default:
                await StartReadingAsync(Editor.SelectionStart);
                break;
        }
    }

    private async void Stop_Click(object sender, RoutedEventArgs e)
    {
        await session.StopAsync();
        ShowStopped();
    }

    private async void Previous_Click(object sender, RoutedEventArgs e) => await session.PreviousAsync();

    private async void Next_Click(object sender, RoutedEventArgs e) => await session.NextAsync();

    private void Voices_SelectionChanged(object sender, SelectionChangedEventArgs e) =>
        speaker.Voice = Voices.SelectedItem as string;

    private void Speed_ValueChanged(object sender, RangeBaseValueChangedEventArgs e) =>
        speaker.Rate = (int)Math.Round(e.NewValue);

    private async Task SetTextAsync(string text)
    {
        await session.StopAsync();
        ShowStopped();
        Editor.Text = text;
        Editor.Select(0, 0);
    }

    private T Picker<T>(T picker)
        where T : notnull
    {
        WinRT.Interop.InitializeWithWindow.Initialize(picker, WinRT.Interop.WindowNative.GetWindowHandle(this));
        return picker;
    }

    private async void Open_Click(object sender, RoutedEventArgs e)
    {
        var picker = Picker(new FileOpenPicker());
        foreach (var type in OpenTypes)
        {
            picker.FileTypeFilter.Add(type);
        }
        var file = await picker.PickSingleFileAsync();
        if (file is null)
        {
            return;
        }
        try
        {
            await SetTextAsync(TextTools.ReadFile(file.Path));
        }
        catch (Exception error) when (error is DengjenException or IOException or UnauthorizedAccessException)
        {
            Show(InfoBarSeverity.Error, $"Could not open {file.Name}", error.Message);
        }
    }

    private async void ReadClipboard_Click(object sender, RoutedEventArgs e)
    {
        var content = Clipboard.GetContent();
        var text = content.Contains(StandardDataFormats.Text) ? await content.GetTextAsync() : null;
        if (string.IsNullOrWhiteSpace(text))
        {
            Show(InfoBarSeverity.Informational, "The clipboard has no text", "Copy some text and try again.");
            return;
        }
        await SetTextAsync(text);
        await StartReadingAsync(0);
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        var text = Editor.Text;
        if (string.IsNullOrWhiteSpace(text))
        {
            Show(InfoBarSeverity.Informational, "Nothing to save", "Type, paste or open some text first.");
            return;
        }
        var picker = Picker(new FileSavePicker { SuggestedFileName = "dengjen" });
        picker.FileTypeChoices.Add("WAV audio", [".wav"]);
        var file = await picker.PickSaveFileAsync();
        if (file is null)
        {
            return;
        }
        Show(InfoBarSeverity.Informational, "Saving", file.Name);
        try
        {
            await SapiSpeaker.SaveAsync(text, speaker.Voice, speaker.Rate, file.Path);
            Show(InfoBarSeverity.Success, "Saved", file.Path);
        }
#pragma warning disable CA1031 // SAPI throws assorted exception types; every one is shown, none ends the app.
        catch (Exception error)
#pragma warning restore CA1031
        {
            Show(InfoBarSeverity.Error, $"Could not save {file.Name}", error.Message);
        }
    }
}
