// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using RPF.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a sound player action plays its source through the registered media provider when its trigger fires.</summary>
[NotInParallel]
public sealed class SoundPlayerActionPlaybackTests
{
    /// <summary>The longest time in seconds a test waits for the provider.</summary>
    private const int WaitSeconds = 5;

    /// <summary>The number of milliseconds in a second.</summary>
    private const long MillisecondsPerSecond = 1000;

    /// <summary>The interval in milliseconds at which a test checks the condition it waits for.</summary>
    private const int PollMilliseconds = 10;

    /// <summary>The time in milliseconds a test lets the dispatcher run to see that nothing happens.</summary>
    private const int QuietMilliseconds = 200;

    /// <summary>The number of sources the test sets.</summary>
    private const int SourceCount = 2;

    /// <summary>The location of the test sound.</summary>
    private const string Ding = "file:///tmp/ding.wav";

    /// <summary>The location of the first test sound.</summary>
    private const string First = "file:///tmp/first.wav";

    /// <summary>The location of the second test sound.</summary>
    private const string Second = "file:///tmp/second.wav";

    /// <summary>Verifies the source is opened when it is set, and played when the trigger fires.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TriggerPlaysTheSource()
    {
        var provider = new RecordingProvider();
        var source = new Uri(Ding);
        var result = await PopupTests.OnUiThread(_ =>
        {
            var previous = MediaServices.Provider;
            MediaServices.Provider = provider;
            try
            {
                using var action = new SoundPlayerAction { Source = source };
                var button = CreateTriggered(action);
                PumpUntil(() => !provider.Sessions.IsEmpty);
                button.RaiseEvent(new(ButtonBase.ClickEvent));
                PumpUntil(() => provider.Sessions.TryPeek(out var session) && session.PlayRequests > 0);
                var opened = FirstSession(provider);
                return (Sources: provider.Sources.ToArray(), PlayRequests: opened?.PlayRequests ?? 0);
            }
            finally
            {
                MediaServices.Provider = previous;
            }
        });

        await Assert.That(result.Sources.Length).IsEqualTo(1);
        await Assert.That(result.Sources[0]).IsEqualTo(source);
        await Assert.That(result.PlayRequests).IsGreaterThanOrEqualTo(1);
    }

    /// <summary>Verifies a new source replaces the sound that was held, which is released.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangingTheSourceReplacesTheSound()
    {
        var provider = new RecordingProvider();
        var first = new Uri(First);
        var second = new Uri(Second);
        var result = await PopupTests.OnUiThread(_ =>
        {
            var previous = MediaServices.Provider;
            MediaServices.Provider = provider;
            try
            {
                using var action = new SoundPlayerAction { Source = first };
                PumpUntil(() => !provider.Sessions.IsEmpty);
                action.Source = second;
                PumpUntil(() => provider.Sessions.Count > 1);
                var button = CreateTriggered(action);
                button.RaiseEvent(new(ButtonBase.ClickEvent));
                PumpUntil(() => provider.Sessions.Count > 1 && provider.Sessions.ToArray()[1].PlayRequests > 0);
                var sessions = provider.Sessions.ToArray();
                return (Sources: provider.Sources.ToArray(), FirstPlays: sessions[0].PlayRequests, SecondPlayed: sessions[1].PlayRequests > 0);
            }
            finally
            {
                MediaServices.Provider = previous;
            }
        });

        await Assert.That(result.Sources.Length).IsEqualTo(SourceCount);
        await Assert.That(result.Sources[0]).IsEqualTo(first);
        await Assert.That(result.Sources[1]).IsEqualTo(second);
        await Assert.That(result.FirstPlays).IsEqualTo(0);
        await Assert.That(result.SecondPlayed).IsTrue();
    }

    /// <summary>Verifies Dispose releases the sound that is held, and that a trigger after it does nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DisposeReleasesTheSound()
    {
        var provider = new RecordingProvider();
        var result = await PopupTests.OnUiThread(_ =>
        {
            var previous = MediaServices.Provider;
            MediaServices.Provider = provider;
            try
            {
                var action = new SoundPlayerAction { Source = new(Ding) };
                PumpUntil(() => !provider.Sessions.IsEmpty);
                var button = CreateTriggered(action);
                action.Dispose();
                PumpUntil(() => provider.Sessions.TryPeek(out var session) && session.Closed);
                button.RaiseEvent(new(ButtonBase.ClickEvent));
                PumpFor(QuietMilliseconds);
                var opened = FirstSession(provider);
                return (Closed: opened?.Closed ?? false, PlayRequests: opened?.PlayRequests ?? -1);
            }
            finally
            {
                MediaServices.Provider = previous;
            }
        });

        await Assert.That(result.Closed).IsTrue();
        await Assert.That(result.PlayRequests).IsEqualTo(0);
    }

    /// <summary>Verifies a trigger plays nothing, and fails nothing, when no media provider is registered.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task WithoutAProviderNothingPlays()
    {
        var failure = await PopupTests.OnUiThread(static _ =>
        {
            var previous = MediaServices.Provider;
            MediaServices.Provider = null;
            try
            {
                using var action = new SoundPlayerAction { Source = new(Ding) };
                var button = CreateTriggered(action);
                button.RaiseEvent(new(ButtonBase.ClickEvent));
                PumpFor(QuietMilliseconds);
                return (Exception?)null;
            }
            catch (Exception exception)
            {
                return exception;
            }
            finally
            {
                MediaServices.Provider = previous;
            }
        });

        await Assert.That(failure).IsNull();
    }

    /// <summary>Gets the first session a provider opened.</summary>
    /// <param name="provider">The provider.</param>
    /// <returns>The session, or null when none was opened.</returns>
    private static RecordingSession? FirstSession(RecordingProvider provider) => provider.Sessions.TryPeek(out var session) ? session : null;

    /// <summary>Creates a button whose click event runs an action.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The button.</returns>
    private static Button CreateTriggered(SoundPlayerAction action)
    {
        var trigger = new EventTrigger(ButtonBase.ClickEvent);
        trigger.Actions.Add(action);
        var style = new Style(typeof(Button));
        style.Triggers.Add(trigger);
        return new() { Style = style };
    }

    /// <summary>Runs the dispatcher of the calling thread until a condition holds, for at most a few seconds.</summary>
    /// <param name="condition">The condition.</param>
    private static void PumpUntil(Func<bool> condition)
    {
        var frame = new DispatcherFrame();
        var poll = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(PollMilliseconds) };
        var deadline = Environment.TickCount64 + (WaitSeconds * MillisecondsPerSecond);
        poll.Tick += (_, _) =>
        {
            if (!condition() && Environment.TickCount64 < deadline)
            {
                return;
            }

            poll.Stop();
            frame.Continue = false;
        };
        poll.Start();
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Runs the dispatcher of the calling thread for a while.</summary>
    /// <param name="milliseconds">The time to run.</param>
    private static void PumpFor(int milliseconds)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Records the sources it is asked to open and gives each a session that records what it is asked to play.</summary>
    private sealed class RecordingProvider : IMediaProvider
    {
        /// <summary>Gets the sources that were opened, in order.</summary>
        internal ConcurrentQueue<Uri> Sources { get; } = new();

        /// <summary>Gets the sessions that were opened, in order.</summary>
        internal ConcurrentQueue<RecordingSession> Sessions { get; } = new();

        /// <inheritdoc/>
        public ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken)
        {
            Sources.Enqueue(request.Source);
            var session = new RecordingSession(request.SourceGeneration);
            Sessions.Enqueue(session);
            return ValueTask.FromResult<IMediaSession>(session);
        }
    }

    /// <summary>A session that counts the play requests.</summary>
    /// <param name="generation">The generation of the source.</param>
    private sealed class RecordingSession(ulong generation) : IMediaSession
    {
        /// <summary>Stores the finite event channel.</summary>
        private readonly Channel<MediaEvent> _events = Channel.CreateBounded<MediaEvent>(1);

        /// <summary>Stores the number of play requests.</summary>
        private int _playRequests;

        /// <summary>Stores whether the session was disposed.</summary>
        private int _closed;

        /// <inheritdoc/>
        public MediaMetadata Metadata { get; } = new(new(TimeSpan.FromSeconds(1)), 0, 0, true, false, true, true);

        /// <inheritdoc/>
        public MediaSnapshot InitialSnapshot { get; } = new(generation, 0, 1, MediaPlaybackState.Paused, TimeSpan.Zero, false, null, null);

        /// <summary>Gets the number of play requests the session accepted.</summary>
        internal int PlayRequests => Volatile.Read(ref _playRequests);

        /// <summary>Gets a value indicating whether the session was released.</summary>
        internal bool Closed => Volatile.Read(ref _closed) != 0;

        /// <inheritdoc/>
        public MediaCommandResult TryCommand(MediaCommand command)
        {
            if (command.Kind == MediaCommandKind.Transport && command.Transport == MediaTransport.Play)
            {
                _ = Interlocked.Increment(ref _playRequests);
            }

            return MediaCommandResult.Accepted;
        }

        /// <inheritdoc/>
        public async IAsyncEnumerable<MediaEvent> ReadEventsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var record in _events.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                yield return record;
            }
        }

        /// <inheritdoc/>
        public IMediaFrameLease? TryAcquireFrame() => null;

        /// <inheritdoc/>
        public void Cancel() => _ = _events.Writer.TryComplete();

        /// <inheritdoc/>
        public ValueTask DisposeAsync()
        {
            _ = _events.Writer.TryComplete();
            Volatile.Write(ref _closed, 1);
            return ValueTask.CompletedTask;
        }
    }
}
