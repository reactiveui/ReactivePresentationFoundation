// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Navigation;

namespace RPF.Media.Tests;

/// <summary>Verifies that every source scheme reaches the provider the way WPF's media player resolves it, and fails the way it fails.</summary>
[NotInParallel]
public sealed class MediaSourceResolutionTests
{
    /// <summary>The bounded dispatcher polling deadline.</summary>
    private const int WaitSeconds = 5;

    /// <summary>The time a failure that must not happen is given to show up.</summary>
    private const int QuietMilliseconds = 300;

    /// <summary>The media directory below the application directory.</summary>
    private const string MediaDirectory = "media";

    /// <summary>The media file name.</summary>
    private const string ClipName = "clip.mp4";

    /// <summary>A relative media file path.</summary>
    private const string RelativeName = "media/clip.mp4";

    /// <summary>A site-of-origin pack URI of the same file.</summary>
    private const string SiteOfOriginPack = "pack://siteoforigin:,,,/media/clip.mp4";

    /// <summary>An application pack URI.</summary>
    private const string ApplicationPack = "pack://application:,,,/media/clip.mp4";

    /// <summary>Registers the pack URI scheme, which application code normally does by touching any base URI type.</summary>
    static MediaSourceResolutionTests() => _ = BaseUriHelper.BaseUriProperty;

    /// <summary>A relative source resolves against the application directory and is not rejected by Open.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task RelativeSourceResolvesAgainstTheApplicationDirectory()
    {
        var request = OpenAndCapture(new(RelativeName, UriKind.Relative), out var source, out var failure);
        await Assert.That(failure).IsNull();
        await Assert.That(request!.Source).IsEqualTo(AppFile(MediaDirectory, ClipName));
        await Assert.That(source!.IsAbsoluteUri).IsFalse();
    }

    /// <summary>A site-of-origin pack URI resolves to the file below the application directory.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task SiteOfOriginPackResolvesBelowTheApplicationDirectory()
    {
        var request = OpenAndCapture(new(SiteOfOriginPack), out _, out var failure);
        await Assert.That(failure).IsNull();
        await Assert.That(request!.Source).IsEqualTo(AppFile(MediaDirectory, ClipName));
    }

    /// <summary>An application pack URI, resource or content, raises MediaFailed with NotSupportedException and never reaches the provider.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ApplicationPackFailsWithNotSupportedAndNoProviderCall()
    {
        var request = OpenAndCapture(new(ApplicationPack), out var source, out var failure);
        await Assert.That(request).IsNull();
        await Assert.That(failure is NotSupportedException).IsTrue();
        await Assert.That(source).IsEqualTo(Absolute(ApplicationPack));
    }

    /// <summary>The set of absolute schemes that pass through untouched.</summary>
    /// <param name="text">The absolute URI text.</param>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    [Arguments("http://example.test/clip.mp4")]
    [Arguments("https://example.test/clip.mp4?token=1")]
    [Arguments("file:///media/clip.mp4")]
    public async Task AbsoluteSourcesReachTheProviderUnchanged(string text)
    {
        Uri uri = new(text);
        var request = OpenAndCapture(uri, out _, out var failure);
        await Assert.That(failure).IsNull();
        await Assert.That(request!.Source).IsEqualTo(uri);
    }

    /// <summary>A media element resolves a relative source against a file or network base URI.</summary>
    /// <param name="baseText">The base URI.</param>
    /// <param name="expected">The expected provider source.</param>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    [Arguments("file:///media/view.xaml", "file:///media/clip.mp4")]
    [Arguments("https://example.test/app/view.xaml", "https://example.test/app/clip.mp4")]
    public async Task ElementResolvesRelativeSourceAgainstItsBase(string baseText, string expected)
    {
        var request = OpenElementSource(new(baseText), new(ClipName, UriKind.Relative), out var failure);
        await Assert.That(failure).IsNull();
        await Assert.That(request!.Source).IsEqualTo(Absolute(expected));
    }

    /// <summary>A media element ignores a pack base URI, as WPF does, and so resolves against the application directory.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ElementIgnoresPackBaseUri()
    {
        var request = OpenElementSource(new("pack://application:,,,/view.xaml"), new(ClipName, UriKind.Relative), out var failure);
        await Assert.That(failure).IsNull();
        await Assert.That(request!.Source).IsEqualTo(AppFile(ClipName));
    }

    /// <summary>A media element without a base URI resolves a relative source against the application directory instead of failing.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ElementWithoutBaseResolvesAgainstTheApplicationDirectory()
    {
        var request = OpenElementSource(null, new(ClipName, UriKind.Relative), out var failure);
        await Assert.That(failure).IsNull();
        await Assert.That(request!.Source).IsEqualTo(AppFile(ClipName));
    }

    /// <summary>A media element given an application pack source raises MediaFailed with NotSupportedException.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ElementWithApplicationPackSourceRaisesMediaFailed()
    {
        var request = OpenElementSource(null, new(ApplicationPack), out var failure);
        await Assert.That(request).IsNull();
        await Assert.That(failure is NotSupportedException).IsTrue();
    }

    /// <summary>A timeline source under a clock goes through the same resolution as MediaPlayer.Open.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ClockedTimelineSourceUsesTheSameResolution()
    {
        var provider = new RecordingProvider();
        using var scope = new ProviderScope(provider);
        var dispatcher = Dispatcher.CurrentDispatcher;
        var player = new MediaPlayer { Clock = new MediaTimeline(Absolute(SiteOfOriginPack)).CreateClock() };
        PumpUntil(dispatcher, () => provider.Request is not null);
        var resolved = provider.Request!.Source;
        player.Close();
        await Assert.That(resolved).IsEqualTo(AppFile(MediaDirectory, ClipName));
    }

    /// <summary>A relative timeline source without a base URI resolves against the application directory (MediaPlayerState.OpenMedia).</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ClockedRelativeTimelineSourceWithoutABaseResolvesAgainstTheApplicationDirectory()
    {
        var provider = new RecordingProvider();
        using var scope = new ProviderScope(provider);
        var dispatcher = Dispatcher.CurrentDispatcher;
        var player = new MediaPlayer { Clock = new MediaTimeline(new Uri(RelativeName, UriKind.Relative)).CreateClock() };
        PumpUntil(dispatcher, () => provider.Request is not null);
        var resolved = provider.Request!.Source;
        player.Close();
        await Assert.That(resolved).IsEqualTo(AppFile(MediaDirectory, ClipName));
    }

    /// <summary>A clocked timeline with an application pack source reports MediaFailed.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ClockedTimelineWithApplicationPackFails()
    {
        var provider = new RecordingProvider();
        using var scope = new ProviderScope(provider);
        var dispatcher = Dispatcher.CurrentDispatcher;
        Exception? failure = null;
        var player = new MediaPlayer();
        player.MediaFailed += (_, e) => failure = e.ErrorException;
        player.Clock = new MediaTimeline(Absolute(ApplicationPack)).CreateClock();
        PumpUntil(dispatcher, () => failure is not null);
        player.Close();
        await Assert.That(failure is NotSupportedException).IsTrue();
        await Assert.That(provider.Request).IsNull();
    }

    /// <summary>A provider that cannot find the source makes the player raise MediaFailed with its exception, and the player opens the next source.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task MissingSourceRaisesMediaFailedAndThePlayerOpensTheNextSource()
    {
        var missing = new FileNotFoundException("The media file does not exist.");
        var recording = new RecordingProvider();
        using var scope = new ProviderScope(new FailingProvider(missing, recording));
        var dispatcher = Dispatcher.CurrentDispatcher;
        Exception? failure = null;
        var player = new MediaPlayer();
        player.MediaFailed += (_, e) => failure = e.ErrorException;
        player.Open(AppFile(MediaDirectory, "missing.mp4"));
        PumpUntil(dispatcher, () => failure is not null);
        player.Open(AppFile(MediaDirectory, ClipName));
        PumpUntil(dispatcher, () => recording.Request is not null);
        player.Close();
        await Assert.That(failure).IsSameReferenceAs(missing);
        await Assert.That(recording.Request!.Source).IsEqualTo(AppFile(MediaDirectory, ClipName));
    }

    /// <summary>Parses an absolute URI.</summary>
    /// <param name="text">The URI text.</param>
    /// <returns>The URI.</returns>
    private static Uri Absolute(string text) => new(text);

    /// <summary>Gets the absolute file URI of a file below the application directory.</summary>
    /// <param name="parts">The path segments.</param>
    /// <returns>The file URI.</returns>
    private static Uri AppFile(params string[] parts) => new(Path.Combine([AppContext.BaseDirectory, .. parts]));

    /// <summary>Opens a source on a player and waits for the provider request or the failure.</summary>
    /// <param name="uri">The source.</param>
    /// <param name="source">The player's Source after Open.</param>
    /// <param name="failure">The MediaFailed exception, or null.</param>
    /// <returns>The request the provider saw, or null.</returns>
    private static MediaOpenRequest? OpenAndCapture(Uri uri, out Uri? source, out Exception? failure)
    {
        var provider = new RecordingProvider();
        using var scope = new ProviderScope(provider);
        var dispatcher = Dispatcher.CurrentDispatcher;
        Exception? error = null;
        var player = new MediaPlayer();
        player.MediaFailed += (_, e) => error = e.ErrorException;
        player.Open(uri);
        source = player.Source;
        PumpUntilOrQuiet(dispatcher, () => provider.Request is not null || error is not null);
        var request = provider.Request;
        player.Close();
        failure = error;
        return request;
    }

    /// <summary>Gives a media element a base URI and a source, plays manually and waits for the provider request or the failure.</summary>
    /// <param name="baseUri">The base URI, or null.</param>
    /// <param name="source">The source.</param>
    /// <param name="failure">The MediaFailed exception, or null.</param>
    /// <returns>The request the provider saw, or null.</returns>
    private static MediaOpenRequest? OpenElementSource(Uri? baseUri, Uri source, out Exception? failure)
    {
        var provider = new RecordingProvider();
        using var scope = new ProviderScope(provider);
        var dispatcher = Dispatcher.CurrentDispatcher;
        Exception? error = null;
        var element = new MediaElement { LoadedBehavior = MediaState.Manual, UnloadedBehavior = MediaState.Manual };
        if (baseUri is not null)
        {
            ((IUriContext)element).BaseUri = baseUri;
        }

        element.MediaFailed += (_, e) => error = e.ErrorException;
        element.Source = source;
        element.Play();
        PumpUntilOrQuiet(dispatcher, () => provider.Request is not null || error is not null);
        var request = provider.Request;
        element.Close();
        failure = error;
        return request;
    }

    /// <summary>Pumps until the condition holds, failing after the deadline.</summary>
    /// <param name="dispatcher">The dispatcher to pump.</param>
    /// <param name="condition">The expected state.</param>
    private static void PumpUntil(Dispatcher dispatcher, Func<bool> condition)
    {
        var started = Stopwatch.GetTimestamp();
        while (!condition())
        {
            if (Stopwatch.GetElapsedTime(started) > TimeSpan.FromSeconds(WaitSeconds))
            {
                throw new TimeoutException("The media source was neither opened nor rejected.");
            }

            dispatcher.Pump();
            _ = Thread.Yield();
        }
    }

    /// <summary>Pumps until the condition holds, then a little longer so a late callback would show up.</summary>
    /// <param name="dispatcher">The dispatcher to pump.</param>
    /// <param name="condition">The expected state.</param>
    private static void PumpUntilOrQuiet(Dispatcher dispatcher, Func<bool> condition)
    {
        PumpUntil(dispatcher, condition);
        var started = Stopwatch.GetTimestamp();
        while (Stopwatch.GetElapsedTime(started) < TimeSpan.FromMilliseconds(QuietMilliseconds))
        {
            dispatcher.Pump();
            _ = Thread.Yield();
        }
    }

    /// <summary>Installs a provider for the duration of one test.</summary>
    private sealed class ProviderScope : IDisposable
    {
        /// <summary>The provider to restore.</summary>
        private readonly IMediaProvider? _previous;

        /// <summary>Initializes a new instance of the <see cref="ProviderScope"/> class.</summary>
        /// <param name="provider">The provider used while the scope lives.</param>
        internal ProviderScope(IMediaProvider? provider)
        {
            _previous = MediaServices.Provider;
            MediaServices.Provider = provider;
        }

        /// <inheritdoc/>
        public void Dispose() => MediaServices.Provider = _previous;
    }

    /// <summary>Records the request it is asked to open and serves a session that never publishes events.</summary>
    private sealed class RecordingProvider : IMediaProvider
    {
        /// <summary>The request, published across the worker and owner threads.</summary>
        private MediaOpenRequest? _request;

        /// <summary>Gets the request the provider was asked to open, or null.</summary>
        internal MediaOpenRequest? Request => Volatile.Read(ref _request);

        /// <inheritdoc/>
        public ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken)
        {
            Volatile.Write(ref _request, request);
            return ValueTask.FromResult<IMediaSession>(new QuietSession(request.SourceGeneration));
        }
    }

    /// <summary>Fails the first open with a given exception and serves the later ones with another provider.</summary>
    /// <param name="failure">The exception.</param>
    /// <param name="next">The provider of the later opens.</param>
    private sealed class FailingProvider(Exception failure, IMediaProvider next) : IMediaProvider
    {
        /// <summary>Whether the failure was delivered.</summary>
        private int _failed;

        /// <inheritdoc/>
        public ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken) =>
            Interlocked.Exchange(ref _failed, 1) == 0 ? ValueTask.FromException<IMediaSession>(failure) : next.OpenAsync(request, cancellationToken);
    }

    /// <summary>A paused session with fixed metadata and no events.</summary>
    /// <param name="generation">The source generation.</param>
    private sealed class QuietSession(ulong generation) : IMediaSession
    {
        /// <summary>The natural width of the video.</summary>
        private const int QuietWidth = 2;

        /// <inheritdoc/>
        public MediaMetadata Metadata { get; } = new(new(TimeSpan.FromSeconds(1)), QuietWidth, 1, false, true, true, true);

        /// <inheritdoc/>
        public MediaSnapshot InitialSnapshot { get; } = new(generation, 0, 1, MediaPlaybackState.Paused, TimeSpan.Zero, false, null, null);

        /// <inheritdoc/>
        public MediaCommandResult TryCommand(MediaCommand command) => MediaCommandResult.Accepted;

        /// <inheritdoc/>
        public async IAsyncEnumerable<MediaEvent> ReadEventsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken).ConfigureAwait(false);
            yield break;
        }

        /// <inheritdoc/>
        public IMediaFrameLease? TryAcquireFrame() => null;

        /// <inheritdoc/>
        public void Cancel()
        {
        }

        /// <inheritdoc/>
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
