using System.Collections.Concurrent;
using Dengjen.Core;

namespace Dengjen.Core.Tests;

public class ReadAloudSessionTests
{
    private const string Text = "Yek. Du. Sê.";

    // Splits on ". " so these tests do not need the native library.
    private static IReadOnlyList<SentenceRange> Split(string text)
    {
        var ranges = new List<SentenceRange>();
        var start = 0;
        while (start < text.Length)
        {
            var end = text.IndexOf(". ", start, StringComparison.Ordinal);
            end = end < 0 ? text.Length : end + 1;
            ranges.Add(new SentenceRange(start, end - start));
            start = end + 1;
        }
        return ranges;
    }

    /// <summary>Holds each sentence until the test releases it.</summary>
    private sealed class GatedSpeaker : ISentenceSpeaker
    {
        private readonly ConcurrentQueue<TaskCompletionSource> gates = new();
        private readonly SemaphoreSlim started = new(0);

        public ConcurrentQueue<string> Spoken { get; } = new();

        public bool Gated { get; init; } = true;

        public async Task SpeakAsync(string sentence, CancellationToken cancellationToken)
        {
            Spoken.Enqueue(sentence);
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            gates.Enqueue(gate);
            started.Release();
            if (Gated)
            {
                await gate.Task.WaitAsync(cancellationToken);
            }
        }

        public async Task WaitForSentenceAsync() => Assert.True(await started.WaitAsync(TimeSpan.FromSeconds(5)));

        public void FinishSentence()
        {
            Assert.True(gates.TryDequeue(out var gate));
            gate.SetResult();
        }
    }

    [Fact]
    public async Task Plays_every_sentence_and_reports_each_one()
    {
        var speaker = new GatedSpeaker { Gated = false };
        using var session = new ReadAloudSession(speaker, Split);
        var highlighted = new ConcurrentQueue<SentenceRange>();
        var finished = 0;
        session.SentenceStarted += (_, range) => highlighted.Enqueue(range);
        session.Finished += (_, _) => finished++;

        await session.PlayAsync(Text);
        await session.Completion;

        Assert.Equal(["Yek.", "Du.", "Sê."], speaker.Spoken.ToArray());
        Assert.Equal(Split(Text), highlighted.ToArray());
        Assert.Equal(1, finished);
        Assert.Equal(ReadAloudState.Stopped, session.State);
    }

    [Fact]
    public async Task Starts_at_the_sentence_under_the_caret()
    {
        var speaker = new GatedSpeaker { Gated = false };
        using var session = new ReadAloudSession(speaker, Split);
        await session.PlayAsync(Text, caret: 6);
        await session.Completion;
        Assert.Equal(["Du.", "Sê."], speaker.Spoken.ToArray());
    }

    [Fact]
    public async Task Pause_and_resume_repeat_the_interrupted_sentence()
    {
        var speaker = new GatedSpeaker();
        using var session = new ReadAloudSession(speaker, Split);
        await session.PlayAsync(Text);
        await speaker.WaitForSentenceAsync();
        speaker.FinishSentence();
        await speaker.WaitForSentenceAsync();

        await session.PauseAsync();
        Assert.Equal(ReadAloudState.Paused, session.State);
        Assert.Equal(new SentenceRange(5, 3), session.Current);

        session.Resume();
        await speaker.WaitForSentenceAsync();
        Assert.Equal(["Yek.", "Du.", "Du."], speaker.Spoken.ToArray());
        await session.StopAsync();
        Assert.Null(session.Current);
    }

    [Fact]
    public async Task Next_and_previous_skip_and_stay_within_the_text()
    {
        var speaker = new GatedSpeaker();
        using var session = new ReadAloudSession(speaker, Split);
        await session.PlayAsync(Text);
        await speaker.WaitForSentenceAsync();

        await session.NextAsync();
        await speaker.WaitForSentenceAsync();
        await session.NextAsync();
        await speaker.WaitForSentenceAsync();
        await session.NextAsync();
        await speaker.WaitForSentenceAsync();
        await session.PreviousAsync();
        await speaker.WaitForSentenceAsync();

        Assert.Equal(["Yek.", "Du.", "Sê.", "Sê.", "Du."], speaker.Spoken.ToArray());
        await session.StopAsync();
    }

    [Fact]
    public async Task Skipping_while_paused_moves_where_resume_starts()
    {
        var speaker = new GatedSpeaker();
        using var session = new ReadAloudSession(speaker, Split);
        await session.PlayAsync(Text);
        await speaker.WaitForSentenceAsync();
        await session.PauseAsync();
        await session.NextAsync();
        session.Resume();
        await speaker.WaitForSentenceAsync();
        Assert.Equal(["Yek.", "Du."], speaker.Spoken.ToArray());
        await session.StopAsync();
    }

    [Fact]
    public async Task Text_with_no_sentences_finishes_at_once()
    {
        using var session = new ReadAloudSession(new GatedSpeaker(), _ => []);
        var finished = false;
        session.Finished += (_, _) => finished = true;
        await session.PlayAsync("   ");
        Assert.True(finished);
        Assert.Equal(ReadAloudState.Stopped, session.State);
    }

    private sealed class FailingSpeaker : ISentenceSpeaker
    {
        public Task SpeakAsync(string sentence, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("no audio device");
    }

    [Fact]
    public async Task A_speaker_failure_stops_the_session_and_is_reported()
    {
        using var session = new ReadAloudSession(new FailingSpeaker(), Split);
        Exception? reported = null;
        session.Failed += (_, error) => reported = error;
        await session.PlayAsync(Text);
        await session.Completion;
        Assert.IsType<InvalidOperationException>(reported);
        Assert.Equal(ReadAloudState.Stopped, session.State);
    }
}
