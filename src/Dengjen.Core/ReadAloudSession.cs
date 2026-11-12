namespace Dengjen.Core;

/// <summary>Speaks one sentence and completes when its audio has finished playing.</summary>
public interface ISentenceSpeaker
{
    Task SpeakAsync(string sentence, CancellationToken cancellationToken);
}

public enum ReadAloudState
{
    Stopped,
    Playing,
    Paused,
}

/// <summary>
/// Reads a text aloud sentence by sentence, with pause, resume, skip and "read from here".
/// Call it from one thread (the UI thread); events are raised on whatever thread the speaker
/// completes on, so a UI marshals them to its dispatcher.
/// </summary>
public sealed class ReadAloudSession : IDisposable
{
    private readonly ISentenceSpeaker speaker;
    private readonly Func<string, IReadOnlyList<SentenceRange>> split;
    private string text = string.Empty;
    private IReadOnlyList<SentenceRange> sentences = [];
    private int index;
    private CancellationTokenSource? playing;
    private Task loop = Task.CompletedTask;

    public ReadAloudSession(ISentenceSpeaker speaker)
        : this(speaker, TextTools.Sentences)
    {
    }

    public ReadAloudSession(ISentenceSpeaker speaker, Func<string, IReadOnlyList<SentenceRange>> split)
    {
        ArgumentNullException.ThrowIfNull(speaker);
        ArgumentNullException.ThrowIfNull(split);
        this.speaker = speaker;
        this.split = split;
    }

    /// <summary>Raised as each sentence starts, with its range in the text, for highlighting.</summary>
    public event EventHandler<SentenceRange>? SentenceStarted;

    /// <summary>Raised when the last sentence has been spoken.</summary>
    public event EventHandler? Finished;

    /// <summary>Raised when the speaker fails; the session stops.</summary>
    public event EventHandler<Exception>? Failed;

    public ReadAloudState State { get; private set; }

    /// <summary>The sentence being spoken, or the one a resume starts from.</summary>
    public SentenceRange? Current => State == ReadAloudState.Stopped ? null : sentences[index];

    /// <summary>Completes when the current run of sentences ends, however it ends.</summary>
    public Task Completion => loop;

    /// <summary>Starts reading <paramref name="newText"/> from the sentence under <paramref name="caret"/>.</summary>
    public async Task PlayAsync(string newText, int caret = 0)
    {
        ArgumentNullException.ThrowIfNull(newText);
        await StopAsync().ConfigureAwait(false);
        text = newText;
        sentences = split(newText);
        var start = TextTools.SentenceAt(sentences, caret);
        if (start < 0)
        {
            Finished?.Invoke(this, EventArgs.Empty);
            return;
        }
        Start(start);
    }

    public async Task PauseAsync()
    {
        if (State != ReadAloudState.Playing)
        {
            return;
        }
        await CancelLoopAsync().ConfigureAwait(false);
        State = ReadAloudState.Paused;
    }

    public void Resume()
    {
        if (State == ReadAloudState.Paused)
        {
            Start(index);
        }
    }

    public Task NextAsync() => MoveAsync(+1);

    public Task PreviousAsync() => MoveAsync(-1);

    public async Task StopAsync()
    {
        await CancelLoopAsync().ConfigureAwait(false);
        State = ReadAloudState.Stopped;
        index = 0;
    }

    /// <summary>Stops speech without waiting for the speaker to return.</summary>
    public void Dispose()
    {
        playing?.Cancel();
        playing?.Dispose();
        playing = null;
        State = ReadAloudState.Stopped;
    }

    private async Task MoveAsync(int step)
    {
        if (State == ReadAloudState.Stopped)
        {
            return;
        }
        var target = Math.Clamp(index + step, 0, sentences.Count - 1);
        if (State == ReadAloudState.Paused)
        {
            index = target;
            return;
        }
        await CancelLoopAsync().ConfigureAwait(false);
        Start(target);
    }

    private void Start(int from)
    {
        playing = new CancellationTokenSource();
        State = ReadAloudState.Playing;
        index = from;
        loop = RunAsync(playing.Token);
    }

    private async Task CancelLoopAsync()
    {
        if (playing is null)
        {
            return;
        }
        await playing.CancelAsync().ConfigureAwait(false);
        await loop.ConfigureAwait(false);
        playing.Dispose();
        playing = null;
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        await Task.Yield();
        for (; index < sentences.Count; index++)
        {
            var sentence = sentences[index];
            SentenceStarted?.Invoke(this, sentence);
            try
            {
                await speaker.SpeakAsync(sentence.TextOf(text), cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
#pragma warning disable CA1031 // A speaker failure ends the session and is reported, not thrown on a background task.
            catch (Exception error)
#pragma warning restore CA1031
            {
                State = ReadAloudState.Stopped;
                index = 0;
                Failed?.Invoke(this, error);
                return;
            }
            if (cancellationToken.IsCancellationRequested)
            {
                return;
            }
        }
        State = ReadAloudState.Stopped;
        index = 0;
        Finished?.Invoke(this, EventArgs.Empty);
    }
}
