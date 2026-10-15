// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace RPF.Media.Tests;

/// <summary>Exercises deferred presentation retirement through real media controller/session ownership.</summary>
[NotInParallel]
public sealed class PendingUnloadShutdownTests
{
    /// <summary>The finite asynchronous provider transition deadline.</summary>
    private const int ProviderSeconds = 5;

    /// <summary>The longer deadline allowing fixture cleanup to complete after an old-source failure.</summary>
    private const int OwnerSeconds = 15;

    /// <summary>The actual media sessions expected in the two-child callback failure case.</summary>
    private const int TwoSessions = 2;

    /// <summary>Deferred normal close must unload before owner queue cancellation even when Closed requests immediate shutdown.</summary>
    /// <param name="shutdownInsideClosed">Whether the real Closed callback invokes owner shutdown before Close returns.</param>
    /// <returns>Completion of the observed public assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CloseBeforeShutdownRetiresLoadedTreeAndActualMediaSession(bool shutdownInsideClosed)
    {
        var result = await OnUiThread(() =>
        {
            var provider = new FixtureProvider();
            MediaServices.Provider = provider;
            var media = CreateMedia();
            var window = new Window { Content = media };
            var counts = new LifetimeCounts();
            window.Unloaded += counts.RootUnloaded;
            media.Unloaded += counts.MediaUnloaded;
            var deferred = false;
            window.Closed += (_, _) =>
            {
                deferred = window.IsLoaded && media.IsLoaded && counts.Root == 0 && counts.Media == 0;
                if (!shutdownInsideClosed)
                {
                    return;
                }

                window.Dispatcher.InvokeShutdown();
            };
            ShowAndOpen(window, provider, 1);
            window.Close();
            if (!shutdownInsideClosed)
            {
                window.Dispatcher.InvokeShutdown();
            }

            var sessionClosed = !window.IsLoaded && !media.IsLoaded && AwaitSessionsClosed(provider, 1);
            return (deferred, counts.Root, counts.Media, sessionClosed,
                Retired: !window.IsLoaded && !media.IsLoaded && !window.IsVisible && window.NativeHost is null,
                Finished: window.Dispatcher.HasShutdownFinished);
        });
        await Assert.That(result.deferred).IsTrue();
        await Assert.That(result.Root).IsEqualTo(1);
        await Assert.That(result.Media).IsEqualTo(1);
        await Assert.That(result.sessionClosed).IsTrue();
        await Assert.That(result.Retired).IsTrue();
        await Assert.That(result.Finished).IsTrue();
    }

    /// <summary>A detached actual loaded media subtree remains owned by its pending unload when the root retires first.</summary>
    /// <returns>Completion of the observed public assertions.</returns>
    [Test]
    public async Task DetachedPendingMediaSubtreeUnloadsAtOwnerShutdown()
    {
        var result = await OnUiThread(static () =>
        {
            var provider = new FixtureProvider();
            MediaServices.Provider = provider;
            var media = CreateMedia();
            var window = new Window { Content = media };
            var counts = new LifetimeCounts();
            media.Unloaded += counts.MediaUnloaded;
            ShowAndOpen(window, provider, 1);
            window.Content = null;
            var deferred = media.IsLoaded && counts.Media == 0;
            window.Dispatcher.InvokeShutdown();
            return (deferred, counts.Media, SessionClosed: !media.IsLoaded && AwaitSessionsClosed(provider, 1), Retired: !media.IsLoaded);
        });
        await Assert.That(result.deferred).IsTrue();
        await Assert.That(result.Media).IsEqualTo(1);
        await Assert.That(result.SessionClosed).IsTrue();
        await Assert.That(result.Retired).IsTrue();
    }

    /// <summary>An earlier real root Unloaded failure cannot skip either child's actual media close callback.</summary>
    /// <returns>Completion of the observed public assertions.</returns>
    [Test]
    public async Task PendingRootUnloadedFailureStillClosesAllMediaSessions()
    {
        var result = await OnUiThread(static () =>
        {
            var provider = new FixtureProvider();
            MediaServices.Provider = provider;
            var first = new InvalidOperationException("original deferred root unload failure");
            var firstMedia = CreateMedia();
            var secondMedia = CreateMedia();
            var panel = new StackPanel();
            _ = panel.Children.Add(firstMedia);
            _ = panel.Children.Add(secondMedia);
            var window = new Window { Content = panel };
            var counts = new LifetimeCounts();
            window.Unloaded += (_, _) =>
            {
                counts.RootUnloaded(window, new(FrameworkElement.UnloadedEvent));
                throw first;
            };
            firstMedia.Unloaded += counts.MediaUnloaded;
            secondMedia.Unloaded += counts.MediaUnloaded;
            ShowAndOpen(window, provider, TwoSessions);
            window.Close();
            var failure = CaptureFailure(window.Dispatcher.InvokeShutdown);
            return (First: ReferenceEquals(failure, first), counts.Root, counts.Media,
                SessionClosed: !firstMedia.IsLoaded && !secondMedia.IsLoaded && AwaitSessionsClosed(provider, TwoSessions),
                Retired: !window.IsLoaded && !panel.IsLoaded && !firstMedia.IsLoaded && !secondMedia.IsLoaded);
        });
        await Assert.That(result.First).IsTrue();
        await Assert.That(result.Root).IsEqualTo(1);
        await Assert.That(result.Media).IsEqualTo(TwoSessions);
        await Assert.That(result.SessionClosed).IsTrue();
        await Assert.That(result.Retired).IsTrue();
    }

    /// <summary>Shutdown and a throw within the already executing deferred Unloaded route must still reach the media child close callbacks.</summary>
    /// <returns>Completion of the observed public assertions.</returns>
    [Test]
    public async Task ShutdownInsideDeferredRootUnloadedPreservesFailureAndClosesMediaSession()
    {
        var result = await OnUiThread(static () =>
        {
            var provider = new FixtureProvider();
            MediaServices.Provider = provider;
            var media = CreateMedia();
            var window = new Window { Content = media };
            var first = new InvalidOperationException("executing deferred unload first failure");
            var counts = new LifetimeCounts();
            window.Unloaded += (_, _) =>
            {
                counts.RootUnloaded(window, new(FrameworkElement.UnloadedEvent));
                window.Dispatcher.InvokeShutdown();
                throw first;
            };
            media.Unloaded += counts.MediaUnloaded;
            ShowAndOpen(window, provider, 1);
            window.Close();
            var deferred = window.IsLoaded && media.IsLoaded && counts.Root == 0 && counts.Media == 0;
            var failure = CaptureFailure(window.Dispatcher.Pump);
            return (deferred, First: ReferenceEquals(failure, first), counts.Root, counts.Media,
                SessionClosed: counts.Media == 1 && !media.IsLoaded && AwaitSessionsClosed(provider, 1),
                Retired: !window.IsLoaded && !media.IsLoaded, Finished: window.Dispatcher.HasShutdownFinished);
        });
        await Assert.That(result.deferred).IsTrue();
        await Assert.That(result.First).IsTrue();
        await Assert.That(result.Root).IsEqualTo(1);
        await Assert.That(result.Media).IsEqualTo(1);
        await Assert.That(result.SessionClosed).IsTrue();
        await Assert.That(result.Retired).IsTrue();
        await Assert.That(result.Finished).IsTrue();
    }

    /// <summary>Reconnect cancellation invalidates even a weak handler already captured in the owner's shutdown invocation list.</summary>
    /// <returns>Completion of the observed public assertions.</returns>
    [Test]
    public async Task SameParentReconnectCancelsCapturedPendingUnloadBeforeShutdownRoute()
    {
        var result = await OnUiThread(static () =>
        {
            var provider = new FixtureProvider();
            MediaServices.Provider = provider;
            var media = CreateMedia();
            var panel = new StackPanel();
            _ = panel.Children.Add(media);
            var window = new Window { Content = panel };
            var counts = new LifetimeCounts();
            media.Unloaded += counts.MediaUnloaded;
            var canceledBeforeWindowShutdown = false;
            window.Dispatcher.ShutdownStarted += (_, _) =>
            {
                _ = panel.Children.Add(media);
                canceledBeforeWindowShutdown = media.IsLoaded && counts.Media == 0;
            };
            ShowAndOpen(window, provider, 1);
            _ = panel.Children.Remove(media);
            var deferred = media.IsLoaded && counts.Media == 0;
            var failure = CaptureFailure(window.Dispatcher.InvokeShutdown);
            return (deferred, canceledBeforeWindowShutdown, Clean: failure is null, counts.Media,
                SessionClosed: !media.IsLoaded && AwaitSessionsClosed(provider, 1), Retired: !media.IsLoaded);
        });
        await Assert.That(result.deferred).IsTrue();
        await Assert.That(result.canceledBeforeWindowShutdown).IsTrue();
        await Assert.That(result.Clean).IsTrue();
        await Assert.That(result.Media).IsEqualTo(1);
        await Assert.That(result.SessionClosed).IsTrue();
        await Assert.That(result.Retired).IsTrue();
    }

    /// <summary>Actual detachment after shutdown begins retires loaded state immediately without rejected queue scheduling.</summary>
    /// <returns>Completion of the observed public assertions.</returns>
    [Test]
    public async Task DetachmentDuringShutdownDoesNotQueueOntoStoppedOwner()
    {
        var result = await OnUiThread(static () =>
        {
            var provider = new FixtureProvider();
            MediaServices.Provider = provider;
            var media = CreateMedia();
            var window = new Window { Content = media };
            var counts = new LifetimeCounts();
            media.Unloaded += counts.MediaUnloaded;
            window.Dispatcher.ShutdownStarted += (_, _) => window.Content = null;
            ShowAndOpen(window, provider, 1);
            var failure = CaptureFailure(window.Dispatcher.InvokeShutdown);
            return (Clean: failure is null, counts.Media, SessionClosed: !media.IsLoaded && AwaitSessionsClosed(provider, 1), Retired: !media.IsLoaded);
        });
        await Assert.That(result.Clean).IsTrue();
        await Assert.That(result.Media).IsEqualTo(1);
        await Assert.That(result.SessionClosed).IsTrue();
        await Assert.That(result.Retired).IsTrue();
    }

    /// <summary>Creates a deterministic media element using manual loaded transport and mandatory unloaded close.</summary>
    /// <returns>The genuine configured media element.</returns>
    private static MediaElement CreateMedia() => new()
    {
        LoadedBehavior = MediaState.Manual,
        UnloadedBehavior = MediaState.Close,
        Source = new("file:///pending-unload.wav"),
    };

    /// <summary>Shows actual media and pumps only until the real provider sessions have opened.</summary>
    /// <param name="window">The genuine shown root.</param>
    /// <param name="provider">The independent public provider.</param>
    /// <param name="expected">The actual expected session count.</param>
    private static void ShowAndOpen(Window window, FixtureProvider provider, int expected)
    {
        window.Show();
        WaitUntil(() => provider.Sessions.Count == expected && provider.AllCommandsAccepted, window.Dispatcher.Pump);
    }

    /// <summary>Waits for actual controller release without trying to pump a stopped owner dispatcher.</summary>
    /// <param name="provider">The independent provider.</param>
    /// <param name="expected">The actual session count whose ownership must close.</param>
    /// <returns>Whether all admitted sessions have actually completed disposal.</returns>
    private static bool AwaitSessionsClosed(FixtureProvider provider, int expected)
    {
        WaitUntil(() => provider.Sessions.Count == expected && provider.AllSessionsClosed, static () => _ = Thread.Yield());
        return true;
    }

    /// <summary>Bounds an actual asynchronous provider transition while allowing its owner handoff to progress.</summary>
    /// <param name="condition">The actual transition condition.</param>
    /// <param name="advance">The finite owner or worker progress operation.</param>
    private static void WaitUntil(Func<bool> condition, Action advance)
    {
        var started = Stopwatch.GetTimestamp();
        while (!condition())
        {
            if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(ProviderSeconds))
            {
                throw new TimeoutException("The actual media session lifetime did not reach the expected state.");
            }

            advance();
            _ = Thread.Yield();
        }
    }

    /// <summary>Captures an actual public owner failure by identity.</summary>
    /// <param name="operation">The public owner operation.</param>
    /// <returns>The actual first failure, if any.</returns>
    private static Exception? CaptureFailure(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Runs actual owner operations with finite isolation and restores only existing test publication/global provider seams.</summary>
    /// <typeparam name="T">The value-only observations.</typeparam>
    /// <param name="operation">The actual public lifecycle scenario.</param>
    /// <returns>The result after owner cleanup.</returns>
    private static async Task<T> OnUiThread<T>(Func<T> operation)
    {
        var oldProvider = MediaServices.Provider;
        var oldFactory = RPF.Presentation.PresentationRuntime.HostFactory;
        var current = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("The established test application publication seam is missing.");
        var oldApplication = current.GetValue(null);
        current.SetValue(null, null);
        var completion = new TaskCompletionSource<OwnerResult<T>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() => RunOwnerScenario(operation, completion)) { IsBackground = true };
        owner.Start();
        try
        {
            var observed = await completion.Task.WaitAsync(TimeSpan.FromSeconds(OwnerSeconds));
            return await FinishFixtureCleanup(observed).ConfigureAwait(false);
        }
        finally
        {
            MediaServices.Provider = oldProvider;
            RPF.Presentation.PresentationRuntime.HostFactory = oldFactory;
            current.SetValue(null, oldApplication);
        }
    }

    /// <summary>Captures values and completes every owner-affine shutdown step before handing fixture resource cleanup to an asynchronous continuation.</summary>
    /// <typeparam name="T">The independently captured value observations.</typeparam>
    /// <param name="operation">The actual owner scenario.</param>
    /// <param name="completion">The result handoff after owner shutdown.</param>
    private static void RunOwnerScenario<T>(Func<T> operation, TaskCompletionSource<OwnerResult<T>> completion)
    {
        ExceptionDispatchInfo? failure = null;
        T result = default!;
        try
        {
            RPF.Presentation.PresentationRuntime.HostFactory = new HostFactory();
            result = operation();
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }

        try
        {
            Dispatcher.CurrentDispatcher.InvokeShutdown();
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }

        completion.SetResult(new(result, failure, MediaServices.Provider as FixtureProvider));
    }

    /// <summary>Awaits real fallback fixture disposal only after owner observations/retirement while retaining the first scenario failure.</summary>
    /// <typeparam name="T">The already captured scenario observations.</typeparam>
    /// <param name="observed">The completed owner handoff.</param>
    /// <returns>The original captured values after fixture cleanup.</returns>
    private static async Task<T> FinishFixtureCleanup<T>(OwnerResult<T> observed)
    {
        var failure = observed.Failure;
        try
        {
            if (observed.Provider is not null)
            {
                await observed.Provider.ReleaseRemainingFixtureSessionsAsync().ConfigureAwait(false);
            }
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }

        failure?.Throw();
        return observed.Value;
    }

    /// <summary>Counts actual public Unloaded callbacks independently of lifecycle storage.</summary>
    private sealed class LifetimeCounts
    {
        /// <summary>Gets actual root notifications.</summary>
        internal int Root { get; private set; }

        /// <summary>Gets actual media notifications.</summary>
        internal int Media { get; private set; }

        /// <summary>Counts a real root Unloaded callback.</summary>
        /// <param name="sender">The real root.</param>
        /// <param name="args">The event arguments.</param>
        internal void RootUnloaded(object sender, RoutedEventArgs args) => Root++;

        /// <summary>Counts a real media Unloaded callback.</summary>
        /// <param name="sender">The real media child.</param>
        /// <param name="args">The event arguments.</param>
        internal void MediaUnloaded(object sender, RoutedEventArgs args) => Media++;
    }

    /// <summary>Returns real independently owned sessions through the public provider path.</summary>
    private sealed class FixtureProvider : IMediaProvider
    {
        /// <summary>Gets the independently admitted sessions.</summary>
        internal ConcurrentQueue<FixtureSession> Sessions { get; } = new();

        /// <summary>Gets whether every session has actually accepted its initial owner command.</summary>
        internal bool AllCommandsAccepted
        {
            get
            {
                foreach (var session in Sessions)
                {
                    if (!session.CommandAccepted)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <summary>Gets whether every actual session has completed asynchronous release.</summary>
        internal bool AllSessionsClosed
        {
            get
            {
                foreach (var session in Sessions)
                {
                    if (!session.SessionClosed)
                    {
                        return false;
                    }
                }

                return true;
            }
        }

        /// <inheritdoc/>
        public ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var session = new FixtureSession(request.SourceGeneration);
            Sessions.Enqueue(session);
            return ValueTask.FromResult<IMediaSession>(session);
        }

        /// <summary>Awaits fixture resource release only after all observations were captured, including on intentionally failing old source.</summary>
        /// <returns>Completion of all remaining fixture-owned session disposal.</returns>
        internal async ValueTask ReleaseRemainingFixtureSessionsAsync()
        {
            foreach (var session in Sessions)
            {
                if (session.SessionClosed)
                {
                    continue;
                }

                session.Cancel();
                await session.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <summary>Provides a bounded cancelable real event stream and records actual command/disposal ownership.</summary>
    /// <param name="generation">The real controller's independently allocated generation.</param>
    private sealed class FixtureSession(ulong generation) : IMediaSession
    {
        /// <summary>The deterministic selected audio stream duration.</summary>
        private const int DurationSeconds = 1;

        /// <summary>The finite event channel capacity.</summary>
        private const int EventCapacity = 1;

        /// <summary>The actual independently owned provider event stream.</summary>
        private readonly Channel<MediaEvent> _events = Channel.CreateBounded<MediaEvent>(EventCapacity);

        /// <summary>The atomically observed actual command acceptance.</summary>
        private int _commandAccepted;

        /// <summary>The atomically observed actual release completion.</summary>
        private int _sessionClosed;

        /// <inheritdoc/>
        public MediaMetadata Metadata { get; } = new(new(TimeSpan.FromSeconds(DurationSeconds)), 0, 0, true, false, true, true);

        /// <inheritdoc/>
        public MediaSnapshot InitialSnapshot { get; } = new(generation, 0, 1, MediaPlaybackState.Paused, TimeSpan.Zero, false, null, null);

        /// <summary>Gets whether actual owner command delivery has happened.</summary>
        internal bool CommandAccepted => Volatile.Read(ref _commandAccepted) != 0;

        /// <summary>Gets whether actual controller/session disposal completed.</summary>
        internal bool SessionClosed => Volatile.Read(ref _sessionClosed) != 0;

        /// <inheritdoc/>
        public MediaCommandResult TryCommand(MediaCommand command)
        {
            Volatile.Write(ref _commandAccepted, 1);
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
            Volatile.Write(ref _sessionClosed, 1);
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Creates public host-boundary owners without native window claims.</summary>
    private sealed class HostFactory : RPF.Presentation.IPresentationHostFactory
    {
        /// <inheritdoc/>
        public RPF.Presentation.IWindowHost Create(Window window) => new Host();
    }

    /// <summary>Owns an actual observable public host lifetime.</summary>
    private sealed class Host : RPF.Presentation.IWindowHost
    {
        /// <inheritdoc/>
        public bool IsOpen { get; private set; }

        /// <inheritdoc/>
        public bool Topmost { get; set; }

        /// <inheritdoc/>
        public void Show() => IsOpen = true;

        /// <inheritdoc/>
        public void Pump() { }

        /// <inheritdoc/>
        public void Invalidate() { }

        /// <inheritdoc/>
        public void Dispose() => IsOpen = false;
    }

    /// <summary>Captures only owner values/errors and the fixture-owned provider after mandatory dispatcher retirement.</summary>
    /// <typeparam name="T">The immutable captured value observations.</typeparam>
    /// <param name="Value">The original scenario observations.</param>
    /// <param name="Failure">The first actual owner failure.</param>
    /// <param name="Provider">The fixture-owned session cleanup target.</param>
    private sealed record OwnerResult<T>(T Value, ExceptionDispatchInfo? Failure, FixtureProvider? Provider);
}
