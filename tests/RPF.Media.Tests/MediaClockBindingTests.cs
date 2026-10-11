// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Windows.Media.Animation;

namespace RPF.Media.Tests;

/// <summary>Observes genuine clock controls and independent provider requests/acknowledgements, never synthetic native playback state.</summary>
[NotInParallel]
public sealed partial class MediaClockBindingTests
{
    /// <summary>The deterministic known selected audio duration.</summary>
    private const int StreamSeconds = 4;

    /// <summary>The finite provider handoff deadline.</summary>
    private const int WaitSeconds = 5;

    /// <summary>The longer isolated owner completion deadline.</summary>
    private const int OwnerSeconds = 20;

    /// <summary>The actual animation scheduler cadence used for ordinary clock advances.</summary>
    private const int TickMilliseconds = 16;

    /// <summary>The number of ordinary advances in the command-coalescing regression.</summary>
    private const int OrdinaryTicks = 10;

    /// <summary>The expected count after a genuine second native source is opened.</summary>
    private const int SecondSourceCount = 2;

    /// <summary>The expected count after warm-up, original and replacement native sources are opened.</summary>
    private const int ThirdSourceCount = 3;

    /// <summary>The independently requested number of genuine timeline iterations.</summary>
    private const int RepeatIterations = 2;

    /// <summary>The independently assigned timeline rate.</summary>
    private const double TimelineRate = 2;

    /// <summary>The independently assigned interactive clock multiplier.</summary>
    private const double InteractiveRate = 3;

    /// <summary>The original independent player setting preserved after clock removal.</summary>
    private const double IndependentRate = 0.5;

    /// <summary>The immutable source selected by genuine timeline binding.</summary>
    private static readonly Uri ClockSource = new("file:///clock-source.wav");

    /// <summary>Source and rate come from the genuine frozen clock; ordinary animation ticks submit no redundant seek or transport requests.</summary>
    /// <returns>Completion of actual provider/clock assertions.</returns>
    [Test]
    public Task TimelineSourceAndRateDriveRealProviderWithoutPerTickSeeks() => Run(static (time, dispatcher) =>
    {
        var provider = InstallProvider();
        var timeline = new MediaTimeline(ClockSource) { SpeedRatio = TimelineRate };
        var clock = timeline.CreateClock();
        clock.Controller!.SpeedRatio = InteractiveRate;
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        var player = new MediaPlayer { SpeedRatio = IndependentRate, Clock = clock };
        AwaitOpened(provider, dispatcher);
        var session = provider.Last!;
        Check(provider.LastRequest!.Source == ClockSource, "Clock source must be the actual provider-open URI.");
        Check(SameRate(provider.LastRequest.SpeedRatio, TimelineRate * InteractiveRate), "Clock rate must configure actual provider opening.");
        Check(SameRate(player.SpeedRatio, TimelineRate * InteractiveRate), "Bound rate reports the desired timing request.");
        Check(clock.NaturalDuration == new Duration(TimeSpan.FromSeconds(StreamSeconds)), "Automatic media clock duration must resolve from accepted source metadata.");
        var before = session.Commands.Count;
        for (var index = 0; index < OrdinaryTicks; index++)
        {
            Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        }

        Check(session.Commands.Count == before, "Ordinary ticks must not submit repeated native seeks, transport or rate commands.");
        clock.Controller.Remove();
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        AwaitClosed(session);
        Check(player.Clock is null && player.Source is null, "Removal must retire this actual binding/source.");
        Check(SameRate(player.SpeedRatio, IndependentRate), "Independent configured rate must survive association retirement.");
    });

    /// <summary>Clock pause/resume/rate and seeking use public requests while position remains provider-acknowledged until an independent real event is consumed.</summary>
    /// <returns>Completion of actual command and event assertions.</returns>
    [Test]
    public Task ClockControlsAndSeekPreserveActualAcknowledgedPosition() => Run(static (time, dispatcher) =>
    {
        var provider = InstallProvider();
        var clock = CreateClock();
        var player = new MediaPlayer { ScrubbingEnabled = true, Clock = clock };
        AwaitOpened(provider, dispatcher);
        var session = provider.Last!;
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        clock.Controller!.Pause();
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        Check(session.Last(MediaCommandKind.Transport).Transport == MediaTransport.Pause, "Clock pause must request real provider pause.");
        clock.Controller.SpeedRatio = InteractiveRate;
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        Check(SameRate(session.Last(MediaCommandKind.Rate).SpeedRatio, InteractiveRate), "Clock interactive speed must request the actual forward rate.");
        var target = TimeSpan.FromSeconds(1);
        clock.Controller.SeekAlignedToLastTick(target, TimeSeekOrigin.BeginTime);
        var seek = session.Last(MediaCommandKind.Seek);
        Check(seek.Position == target && seek.ScrubbingEnabled, "Clock seek must carry the real target and configured paused-frame policy.");
        Check(player.Position == TimeSpan.Zero, "Accepted seek must not invent provider-acknowledged position.");
        session.PublishAcknowledgement(seek);
        PumpUntil(dispatcher, () => player.Position == target);
        clock.Controller.Resume();
        Check(session.Last(MediaCommandKind.Transport).Transport == MediaTransport.Pause, "Clock resume must preserve paused transport until its next timing tick.");
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        Check(session.Last(MediaCommandKind.Transport).Transport == MediaTransport.Play, "Clock resume must request actual playback.");
        clock.Controller.Begin();
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        var rewind = session.Last(MediaCommandKind.Seek);
        Check(rewind.Position == TimeSpan.Zero && player.Position == target, "Clock Begin must request a real rewind without pretending acknowledgement.");
        session.PublishAcknowledgement(rewind);
        PumpUntil(dispatcher, () => player.Position == TimeSpan.Zero);
        clock.Controller.Stop();
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        Check(
            clock.CurrentState == ClockState.Stopped && clock.CurrentTime is null &&
                session.Last(MediaCommandKind.Transport).Transport == MediaTransport.Stop && !session.Disposed,
            "Clock Stop must request actual stop while retaining its selected source until explicit retirement.");
        player.Close();
        AwaitClosed(session);
    });

    /// <summary>A real asynchronous provider admission publishes its selected session before its committed queue count can satisfy the opened wait.</summary>
    /// <returns>Completion of the bounded independent producer handoff assertions.</returns>
    [Test]
    public Task ProviderAdmissionPublishesSelectedSessionBeforeCommittedCount() => Run(static (ignoredTime, dispatcher) =>
    {
        var provider = InstallProvider();
        using var reached = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        FixtureSession? pending = null;
        provider.BeforeSessionAdmission = session =>
        {
            pending = session;
            reached.Set();
            if (release.Wait(TimeSpan.FromSeconds(WaitSeconds)))
            {
                return;
            }

            throw new TimeoutException("The independent provider admission barrier was not released.");
        };
        var player = new MediaPlayer();
        try
        {
            player.Clock = CreateClock();
            WaitUntil(() => reached.IsSet, static () => _ = Thread.Yield());
            var admitted = pending ?? throw new InvalidOperationException("The actual provider admission selected no session.");
            Check(
                ReferenceEquals(provider.Last, admitted) && provider.Sessions.IsEmpty,
                "Before final admission the actual selected session must be published while the committed count remains empty.");
            Check(admitted.CommandCount == 0, "A provider admission that has not returned cannot have received owner opened commands.");
            release.Set();
            AwaitOpened(provider, dispatcher);
            Check(
                ReferenceEquals(provider.Last, admitted) && provider.Sessions.Count == 1 && admitted.CommandCount >= FixtureSession.InitialCommands,
                "Opened wait must observe the same genuinely admitted session and its real owner commands after producer release.");
            player.Close();
            AwaitClosed(admitted);
        }
        finally
        {
            release.Set();
            player.Close();
        }
    });

    /// <summary>Finite natural duration drives real filling/pause and repeated iterations request a new acknowledged traversal only at the boundary.</summary>
    /// <returns>Completion of actual natural-fill and repeat assertions.</returns>
    [Test]
    public Task NaturalFillAndRepeatUseRealClockBoundaries() => Run(static (time, dispatcher) =>
    {
        var provider = InstallProvider();
        var clock = new MediaTimeline(ClockSource).CreateClock();
        var player = new MediaPlayer { Clock = clock };
        AwaitOpened(provider, dispatcher);
        var first = provider.Last!;
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        Advance(time, dispatcher, TimeSpan.FromSeconds(StreamSeconds));
        Check(clock.CurrentState == ClockState.Filling && clock.CurrentTime == TimeSpan.FromSeconds(StreamSeconds), "Natural metadata must produce the actual finite clock fill boundary.");
        Check(first.Last(MediaCommandKind.Transport).Transport == MediaTransport.Pause, "Filling must request actual provider pause.");
        Check(first.Last(MediaCommandKind.Seek).Position == TimeSpan.FromSeconds(StreamSeconds), "Finite fill must request its real endpoint without claiming acknowledgement.");
        player.Close();
        AwaitClosed(first);
        var repeat = new MediaTimeline(ClockSource)
        {
            Duration = new(TimeSpan.FromSeconds(1)),
            RepeatBehavior = new(RepeatIterations),
        }.CreateClock();
        player.Clock = repeat;
        AwaitOpened(provider, dispatcher, SecondSourceCount);
        var second = provider.Last!;
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        var before = second.Commands.Count;
        Advance(time, dispatcher, TimeSpan.FromSeconds(1));
        Check(repeat.CurrentIteration == RepeatIterations, "Genuine repeat timing must begin its second iteration.");
        Check(second.Commands.Count == before + 1 && second.Last(MediaCommandKind.Seek).Position == TimeSpan.Zero, "Repeat boundary must request exactly one genuine zero-position traversal seek.");
        repeat.Controller!.Remove();
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        AwaitClosed(second);
    });

    /// <summary>Documented manual controls reject a non-null clock before mutating native requests or configured source settings.</summary>
    /// <returns>Completion of actual public restriction assertions.</returns>
    [Test]
    public Task BoundPlayerAndElementRejectManualMutation() => Run(static (_, dispatcher) =>
    {
        var provider = InstallProvider();
        var clock = CreateClock();
        var player = new MediaPlayer { Clock = clock };
        AwaitOpened(provider, dispatcher);
        var session = provider.Last!;
        var before = session.Commands.Count;
        Check(Rejects(player.Play) && Rejects(player.Pause) && Rejects(player.Stop), "Documented player transport methods must reject clock mode.");
        Check(Rejects(() => player.Position = TimeSpan.FromSeconds(1)) && Rejects(() => player.SpeedRatio = TimelineRate), "Documented player seek/rate mutation must reject clock mode.");
        Check(session.Commands.Count == before && ReferenceEquals(player.Clock, clock), "Rejected controls must preserve actual binding and accepted provider requests.");
        player.Close();
        AwaitClosed(session);
        var element = new MediaElement { Source = new("file:///independent-source.wav"), Clock = CreateClock() };
        AwaitOpened(provider, dispatcher, SecondSourceCount);
        Check(Rejects(element.Play) && Rejects(element.Pause) && Rejects(element.Stop), "Element interactive restrictions must apply even with its default LoadedBehavior.");
        var source = element.Source;
        Check(Rejects(() => element.Source = new("file:///rejected-source.wav")) && element.Source == source, "CLR Source rejection must preserve configured independent Source.");
        Check(Rejects(() => element.Position = TimeSpan.FromSeconds(1)) && Rejects(() => element.SpeedRatio = TimelineRate), "Element seek/rate setters must reject clock mode.");
        element.Close();
        AwaitClosed(provider.Last!);
        Check(element.Clock is null, "RPF close policy must retire its actual clock source association.");
    });

    /// <summary>Unsupported source pause produces real failure/release while earlier clock callback errors remain first and later failure callbacks still run.</summary>
    /// <returns>Completion of actual first-error and ownership assertions.</returns>
    [Test]
    public Task ClockCapabilityFailureRetiresSessionAndPreservesFirstNotificationError() => Run(static (time, dispatcher) =>
    {
        var provider = InstallProvider(canPause: false);
        var clock = CreateClock();
        var first = new InvalidOperationException("earlier real clock state callback");
        var later = new InvalidOperationException("later actual media failure callback");
        clock.CurrentStateInvalidated += (_, _) =>
        {
            if (clock.CurrentState != ClockState.Filling)
            {
                return;
            }

            throw first;
        };
        var player = new MediaPlayer();
        Exception? reported = null;
        player.MediaFailed += (_, error) =>
        {
            reported = error.ErrorException;
            throw later;
        };
        player.Clock = clock;
        AwaitOpened(provider, dispatcher);
        var session = provider.Last!;
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        var observed = Capture(() => Advance(time, dispatcher, TimeSpan.FromSeconds(StreamSeconds)));
        Check(ReferenceEquals(observed, first), "First clock notification error must survive later source failure notification.");
        Check(reported is NotSupportedException, "Unsupported pause must be an actual terminal media capability failure.");
        AwaitClosed(session);
        player.Close();
    });

    /// <summary>Failure callback clock replacement opens only the new genuine URI and retires stale old callbacks without reopening the failed source.</summary>
    /// <returns>Completion of actual replacement/source ownership assertions.</returns>
    [Test]
    public Task FailureReentryKeepsReplacementClockAndExcludesStaleSourceRequests() => Run(static (time, dispatcher) =>
    {
        var provider = InstallProvider(canPause: false);
        var oldClock = CreateClock();
        var replacementSource = new Uri("file:///replacement-clock.wav");
        var replacement = new MediaTimeline(replacementSource).CreateClock();
        var player = new MediaPlayer { Clock = oldClock };
        AwaitOpened(provider, dispatcher);
        var oldSession = provider.Last!;
        player.MediaFailed += (_, _) => player.Clock = replacement;
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        oldClock.Controller!.Pause();
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        AwaitOpened(provider, dispatcher, SecondSourceCount);
        AwaitClosed(oldSession);
        Check(ReferenceEquals(player.Clock, replacement) && player.Source == replacementSource, "Reentrant failure replacement must retain actual new clock/source authority.");
        var before = provider.Last!.Commands.Count;
        oldClock.Controller.Resume();
        oldClock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
        Check(provider.Sessions.Count == 2 && provider.Last.Commands.Count == before, "Retired old clock callbacks must submit no replacement commands or old source opens.");
        player.Close();
        AwaitClosed(provider.Last!);
    });

    /// <summary>Foreign mutable clocks reject before retiring an existing owner source; mutable clock authority vetoes freeze and shared-session clone.</summary>
    /// <returns>Completion of actual dispatcher/freeze/clone assertions.</returns>
    [Test]
    public Task ForeignClockRejectionPreservesOldSourceAndBoundFreezeVeto() => Run(static (ignoredTime, dispatcher) =>
    {
        var provider = InstallProvider();
        var clock = CreateClock();
        var player = new MediaPlayer { Clock = clock };
        AwaitOpened(provider, dispatcher);
        var foreign = CreateForeignClock();
        Check(Rejects(() => player.Clock = foreign), "Foreign clock ownership must reject assignment.");
        Check(ReferenceEquals(player.Clock, clock) && player.Source == ClockSource && provider.Sessions.Count == 1, "Foreign rejection must preserve real old association/source ownership.");
        Check(!player.CanFreeze && Capture(() => _ = player.Clone()) is NotSupportedException, "Mutable clock/source ownership cannot freeze or shallow clone.");
        player.Close();
        AwaitClosed(provider.Last!);
        Check(player.CanFreeze && player.Clock is null, "Explicit retirement must restore genuine closed freezeability.");
        player.Freeze();
        Check(Rejects(() => player.Clock = clock), "A frozen player must reject clock mutation.");
    });

    /// <summary>Retaining a real clock cannot root its abandoned player; finalization releases its real session and a new association can prune stale natural metadata safely.</summary>
    /// <returns>Completion of real GC and subsequent provider association assertions.</returns>
    [Test]
    public Task RetainedClockDoesNotRootAbandonedPlayerOrStaleMetadata() => Run(static (_, dispatcher) =>
    {
        var provider = InstallProvider();
        var clock = CreateClock();
        var abandoned = MakeAbandonedPlayer(clock, provider, dispatcher);
        var oldSession = provider.Last!;
        Collect();
        Check(!abandoned.IsAlive, "Clock callbacks must not strongly retain the actual player.");
        AwaitClosed(oldSession);
        var next = new MediaPlayer { Clock = clock };
        AwaitOpened(provider, dispatcher, SecondSourceCount);
        Check(ReferenceEquals(next.Clock, clock) && next.Source == ClockSource, "A new association must safely prune actual abandoned metadata/subscriptions.");
        next.Close();
        AwaitClosed(provider.Last!);
    });

    /// <summary>A detached opening generation cannot later resolve natural duration or reopen through stale clock callbacks.</summary>
    /// <returns>Completion of actual stale opening/metadata assertions.</returns>
    [Test]
    public Task DetachedOpeningCannotPublishOldClockMetadata() => Run(static (ignoredTime, dispatcher) =>
    {
        var provider = InstallProvider();
        var oldClock = CreateClock();
        var player = new MediaPlayer { Clock = oldClock };
        WaitUntil(() => provider.Sessions.Count == 1, static () => _ = Thread.Yield());
        var old = provider.Last!;
        var source = new Uri("file:///new-clock-metadata.wav");
        var current = new MediaTimeline(source).CreateClock();
        player.Clock = current;
        AwaitOpened(provider, dispatcher, SecondSourceCount);
        AwaitClosed(old);
        Check(oldClock.NaturalDuration == Duration.Automatic, "Detached opening must not resolve old clock metadata after cancellation.");
        Check(current.NaturalDuration == player.NaturalDuration && player.Source == source, "Only current accepted metadata may resolve the actual associated duration.");
        oldClock.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
        Check(provider.Sessions.Count == 2 && ReferenceEquals(player.Clock, current), "Detached callbacks cannot reopen the old source.");
        player.Close();
        AwaitClosed(provider.Last!);
    });

    /// <summary>RPF's forward clock authority persists through normal element Loaded/Unloaded policies until explicit binding retirement.</summary>
    /// <returns>Completion of genuine Window/element/provider observations.</returns>
    [Test]
    public Task ClockAuthoritySurvivesNormalElementPresentationPolicyChanges() => Run(static (_, dispatcher) =>
    {
        var provider = InstallProvider();
        RPF.Presentation.PresentationRuntime.HostFactory = new HostFactory();
        var clock = CreateClock();
        var element = new MediaElement { Clock = clock };
        var window = new Window { Content = element };
        window.Show();
        AwaitOpened(provider, dispatcher);
        var session = provider.Last!;
        var before = session.Commands.Count;
        window.Close();
        dispatcher.Pump();
        Check(!window.IsLoaded && !element.IsLoaded, "Actual normal presentation must unload its real tree.");
        Check(
            ReferenceEquals(element.Clock, clock) && !session.Disposed && session.Commands.Count == before,
            "RPF clock authority must not issue independent UnloadedBehavior.Close while attached.");
        element.Clock = null;
        AwaitClosed(session);
        Check(element.Clock is null, "Explicit null binding must return this actual element to independent unloaded policy.");
    });

    /// <summary>Relative source selection uses the genuine frozen timeline BaseUri snapshot and natural duration reads actual associated player metadata.</summary>
    /// <returns>Completion of actual URI/snapshot/natural-duration assertions.</returns>
    [Test]
    public Task RelativeTimelineUsesFrozenBaseUriAndActualNaturalMetadata() => Run(static (_, dispatcher) =>
    {
        var provider = InstallProvider();
        var timeline = new MediaTimeline(new Uri("clip.wav", UriKind.Relative));
        ((IUriContext)timeline).BaseUri = new("file:///original-base/");
        var clock = timeline.CreateClock();
        timeline.Source = new("changed.wav", UriKind.Relative);
        ((IUriContext)timeline).BaseUri = new("file:///changed-base/");
        var player = new MediaPlayer { Clock = clock };
        AwaitOpened(provider, dispatcher);
        Check(provider.LastRequest!.Source == new Uri("file:///original-base/clip.wav"), "Binding must resolve its actual immutable timeline/base snapshot.");
        var probe = new NaturalDurationProbe();
        Check(probe.Read(clock) == player.NaturalDuration, "Documented natural-duration core must return its actual associated player's metadata.");
        player.Close();
        AwaitClosed(provider.Last!);
        Check(probe.Read(clock) == Duration.Automatic, "A detached clock has no current associated player metadata.");
    });

    /// <summary>A real unseekable source fails explicitly instead of publishing speculative clock target position.</summary>
    /// <returns>Completion of actual capability/release/position assertions.</returns>
    [Test]
    public Task UnsupportedClockSeekFailsWithoutInventingAcknowledgement() => Run(static (time, dispatcher) =>
    {
        var provider = InstallProvider(canSeek: false);
        var clock = CreateClock();
        var player = new MediaPlayer();
        Exception? reported = null;
        player.MediaFailed += (_, error) => reported = error.ErrorException;
        player.Clock = clock;
        AwaitOpened(provider, dispatcher);
        var session = provider.Last!;
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        var before = session.Commands.Count;
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
        Check(reported is NotSupportedException, "Known unsupported clock seek must publish the actual capability failure.");
        Check(player.Position == TimeSpan.Zero && session.Commands.Count == before, "Rejected seek must not synthesize provider position or an accepted native seek.");
        AwaitClosed(session);
        player.Close();
    });

    /// <summary>A source-less real clock still owns mutable timing authority until removal; genuinely closed frozen settings then support foreign reads.</summary>
    /// <returns>Completion of actual source-less/freeze/lifetime assertions.</returns>
    [Test]
    public Task SourceLessClockOwnsMutableAuthorityAndRemovalRestoresFrozenForeignReads() => Run(static (time, dispatcher) =>
    {
        var provider = InstallProvider();
        var clock = new MediaTimeline().CreateClock();
        var player = new MediaPlayer { SpeedRatio = IndependentRate, Clock = clock };
        Check(
            ReferenceEquals(player.Clock, clock) && player.Source is null && provider.Sessions.IsEmpty,
            "Source-less clock assignment must establish actual timing authority without opening a fabricated native source.");
        Check(
            !player.CanFreeze && Capture(() => _ = player.Clone()) is NotSupportedException,
            "Mutable clock authority alone must veto freeze/shallow clone even without a native controller.");
        clock.Controller!.Remove();
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        Check(player.CanFreeze && player.Clock is null, "Source-less binding removal must restore genuinely closed freezeability.");
        player.Freeze();
        var read = false;
        Exception? failure = null;
        var foreign = new Thread(() =>
        {
            try
            {
                read = player.IsFrozen && player.Clock is null && player.Source is null && SameRate(player.SpeedRatio, IndependentRate);
            }
            catch (Exception error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        foreign.Start();
        Check(foreign.Join(TimeSpan.FromSeconds(WaitSeconds)), "Foreign frozen read must finish finitely.");
        Check(read && failure is null, "Genuine closed frozen player configuration must permit actual foreign reads.");
    });

    /// <summary>Unknown genuine source duration stays Automatic and cannot invent a finite Duration-origin seek.</summary>
    /// <returns>Completion of actual unknown-metadata/seek assertions.</returns>
    [Test]
    public Task UnknownDurationStaysAutomaticWithoutFiniteSeekOrigin() => Run(static (_, dispatcher) =>
    {
        var provider = InstallProvider(duration: Duration.Automatic);
        var clock = CreateClock();
        var player = new MediaPlayer { Clock = clock };
        AwaitOpened(provider, dispatcher);
        var session = provider.Last!;
        var before = session.Commands.Count;
        Check(
            player.NaturalDuration == Duration.Automatic && clock.NaturalDuration == Duration.Automatic,
            "Accepted unknown metadata must not be replaced with a guessed duration.");
        Check(
            Rejects(() => clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.Duration)),
            "A genuinely unresolved natural iteration cannot supply a finite seek origin.");
        Check(session.Commands.Count == before && ReferenceEquals(player.Clock, clock), "Rejected duration-origin seek must preserve real source/command ownership.");
        player.Close();
        AwaitClosed(session);
    });

    /// <summary>A genuine reused-clock startup callback can replace the player and throw without allowing the stale proposed source or observers to publish afterward.</summary>
    /// <returns>Completion of actual reentrant startup failure/source exclusion assertions.</returns>
    [Test]
    public Task StartupCallbackFailurePreservesReplacementAndRetiresProposedObservers() => Run(static (_, dispatcher) =>
    {
        var provider = InstallProvider();
        var warmedSource = new Uri("file:///warmed-clock.wav");
        var warmed = new MediaTimeline(warmedSource).CreateClock();
        var warmPlayer = new MediaPlayer { Clock = warmed };
        AwaitOpened(provider, dispatcher);
        warmPlayer.Close();
        AwaitClosed(provider.Last!);
        var old = CreateClock();
        var player = new MediaPlayer { Clock = old };
        AwaitOpened(provider, dispatcher, SecondSourceCount);
        var oldSession = provider.Last!;
        var replacementSource = new Uri("file:///startup-replacement.wav");
        var replacement = new MediaTimeline(replacementSource).CreateClock();
        var first = new InvalidOperationException("genuine reused-clock startup notification failure");
        var armed = true;
        warmed.CurrentTimeInvalidated += (_, _) =>
        {
            if (!armed)
            {
                return;
            }

            armed = false;
            player.Clock = replacement;
            throw first;
        };
        var observed = Capture(() => player.Clock = warmed);
        Check(ReferenceEquals(observed, first), "Original actual startup notification error must remain first.");
        AwaitOpened(provider, dispatcher, ThirdSourceCount);
        AwaitClosed(oldSession);
        Check(
            ReferenceEquals(player.Clock, replacement) && player.Source == replacementSource,
            "Startup failure cleanup must preserve the genuinely reentrant replacement source.");
        Check(provider.CountRequests(warmedSource) == 1, "Failed proposed warmed source must not open a second native session.");
        var before = provider.Last!.Commands.Count;
        warmed.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
        Check(provider.Sessions.Count == 3 && provider.Last.Commands.Count == before, "Retired proposed observers must not command the retained replacement.");
        player.Close();
        AwaitClosed(provider.Last!);
    });

    /// <summary>Actual metadata fill still pauses/seeks the provider after clock callback failure, preserving the first error over later presentation failure.</summary>
    /// <returns>Completion of actual metadata, provider and operation-fault assertions.</returns>
    [Test]
    public Task MetadataCallbackFailureStillAlignsProviderAndPreservesFirstError() => Run(static (_, dispatcher) =>
    {
        var provider = InstallProvider();
        var clock = CreateClock();
        var endpoint = TimeSpan.FromSeconds(StreamSeconds);
        clock.Controller!.SeekAlignedToLastTick(endpoint, TimeSeekOrigin.BeginTime);
        var first = new InvalidOperationException("first actual duration notification failure");
        var later = new InvalidOperationException("later actual aligned presentation failure");
        var durationArmed = true;
        clock.CurrentTimeInvalidated += (_, _) =>
        {
            if (!durationArmed || clock.CurrentState != ClockState.Filling)
            {
                return;
            }

            durationArmed = false;
            throw first;
        };
        var player = new MediaPlayer { Clock = clock };
        var presentationArmed = true;
        var presentationFailed = false;
        player.Changed += (_, _) =>
        {
            if (!presentationArmed)
            {
                return;
            }

            presentationArmed = false;
            presentationFailed = true;
            throw later;
        };
        var metadata = AwaitMetadataOperation(dispatcher);
        dispatcher.Pump();
        var session = provider.Last ?? throw new InvalidOperationException("Actual provider session is absent.");
        Check(
            clock.CurrentState == ClockState.Filling && clock.CurrentTime == endpoint && !durationArmed,
            "Accepted metadata must commit the genuine finite fill and deliver its throwing callback.");
        Check(
            session.Last(MediaCommandKind.Transport).Transport == MediaTransport.Pause,
            "A duration callback error must not leave the actual provider playing after committed fill.");
        Check(
            session.Last(MediaCommandKind.Seek).Position == endpoint && player.Position == TimeSpan.Zero,
            "Committed fill must request its real endpoint without fabricating provider acknowledgement.");
        Check(presentationFailed, "Actual alignment must continue through the later presentation callback.");
        Check(metadata.Task.IsCompleted && metadata.Task.IsFaulted, "The genuine metadata operation must retain its actual callback fault.");
        Check(
            ReferenceEquals(metadata.Task.Exception?.InnerException, first),
            "The public completed operation must preserve the first original exception over later alignment notification failure.");
        player.Close();
        AwaitClosed(session);
    });

    /// <summary>Metadata callback replacement retires old authority without stale alignment and keeps the first callback fault.</summary>
    /// <returns>Completion of real replacement, source release and operation-fault assertions.</returns>
    [Test]
    public Task MetadataCallbackReplacementExcludesOldAlignmentAndPreservesFirstError() => Run(static (_, dispatcher) =>
    {
        const int ExpectedSessions = 2;
        var provider = InstallProvider();
        var oldClock = CreateClock();
        oldClock.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(StreamSeconds), TimeSeekOrigin.BeginTime);
        var player = new MediaPlayer { Clock = oldClock };
        var replacementSource = new Uri("file:///metadata-callback-replacement.wav");
        var replacement = new MediaTimeline(replacementSource).CreateClock();
        var first = new InvalidOperationException("first actual metadata replacement callback");
        var later = new InvalidOperationException("later actual clock metadata callback");
        var replaceArmed = true;
        var laterArmed = true;
        oldClock.CurrentTimeInvalidated += (_, _) =>
        {
            if (!replaceArmed || oldClock.CurrentState != ClockState.Filling)
            {
                return;
            }

            replaceArmed = false;
            player.Clock = replacement;
            throw first;
        };
        oldClock.CurrentTimeInvalidated += (_, _) =>
        {
            if (!laterArmed || oldClock.CurrentState != ClockState.Filling)
            {
                return;
            }

            laterArmed = false;
            throw later;
        };
        var metadata = AwaitMetadataOperation(dispatcher);
        var oldSession = provider.Last ?? throw new InvalidOperationException("Actual old provider session is absent.");
        dispatcher.Pump();
        Check(
            !replaceArmed && !laterArmed && metadata.Task.IsCompleted && metadata.Task.IsFaulted,
            "Real metadata callbacks must replace authority and preserve an actual completed operation fault.");
        Check(
            ReferenceEquals(metadata.Task.Exception?.InnerException, first),
            "The first replacement callback error must survive the later clock callback error.");
        AwaitOpened(provider, dispatcher, ExpectedSessions);
        AwaitClosed(oldSession);
        Check(
            ReferenceEquals(player.Clock, replacement) && player.Source == replacementSource,
            "Metadata failure cleanup must retain the genuinely reentrant replacement association/source.");
        VerifyRetiredMetadataTransport(oldSession);

        var currentSession = provider.Last!;
        var before = currentSession.Commands.Count;
        oldClock.Controller.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
        Check(
            provider.Sessions.Count == ExpectedSessions && currentSession.Commands.Count == before,
            "Retired old clock callbacks must not command or reopen either replacement source.");
        player.Close();
        AwaitClosed(currentSession);
    });

    /// <summary>Delayed first activation avoids an already aligned native seek while different positions and explicit discontinuities retain capability failure.</summary>
    /// <param name="advancePastActivation">Whether the first actual tick needs nonzero native alignment.</param>
    /// <returns>Completion of actual forward transport and unsupported-alignment assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public Task DelayedFirstActivationRequestsOnlyRequiredAlignment(bool advancePastActivation) => Run((time, dispatcher) =>
    {
        var provider = InstallProvider(canSeek: false);
        var delay = TimeSpan.FromSeconds(1);
        var clock = new MediaTimeline(ClockSource) { BeginTime = delay }.CreateClock();
        var player = new MediaPlayer();
        Exception? reported = null;
        player.MediaFailed += (_, error) => reported = error.ErrorException;
        player.Clock = clock;
        AwaitOpened(provider, dispatcher);
        var session = provider.Last!;
        Check(
            clock.CurrentState == ClockState.Stopped && clock.CurrentTime is null && player.Position == TimeSpan.Zero,
            "A delayed clock must keep its genuine opened source stopped at the acknowledged initial position.");
        Check(
            session.Last(MediaCommandKind.Transport).Transport == MediaTransport.Stop,
            "The genuine provider must receive Stop before the finite begin time.");
        var before = session.Commands.Count;
        Advance(time, dispatcher, TimeSpan.FromMilliseconds(TickMilliseconds));
        var overshoot = advancePastActivation ? TimeSpan.FromMilliseconds(TickMilliseconds) : TimeSpan.Zero;
        Advance(time, dispatcher, delay + overshoot);
        Check(
            clock.CurrentState == ClockState.Active && clock.CurrentIteration == 1 && clock.CurrentTime == overshoot,
            "The public clock must enter its actual first iteration at the requested delayed tick.");
        if (advancePastActivation)
        {
            Check(
                reported is NotSupportedException && player.Position == TimeSpan.Zero,
                "A different initial clock position must retain actual unsupported-seek failure without acknowledgement fabrication.");
        }
        else
        {
            Check(
                reported is null && !session.Disposed && ReferenceEquals(player.Clock, clock),
                "An already aligned natural first activation must retain the non-seekable actual source without failure.");
            Check(
                session.Last(MediaCommandKind.Transport).Transport == MediaTransport.Play && session.Commands.Count == before + 1,
                "Exact first activation must request only genuine forward Play, without an unnecessary seek or unchanged setting request.");
            foreach (var command in session.Commands)
            {
                Check(command.Kind != MediaCommandKind.Seek, "An already aligned first activation must not submit a native seek.");
            }

            clock.Controller!.SeekAlignedToLastTick(TimeSpan.FromSeconds(1), TimeSeekOrigin.BeginTime);
            Check(
                reported is NotSupportedException && player.Position == TimeSpan.Zero,
                "An explicit later discontinuity must still enforce the real source seek capability and preserve acknowledged position.");
        }

        AwaitClosed(session);
        player.Close();
    });

    /// <summary>Checks the actual retired source still has its original Play request and no stale metadata seek.</summary>
    /// <param name="oldSession">The genuine retired provider session.</param>
    private static void VerifyRetiredMetadataTransport(FixtureSession oldSession)
    {
        Check(
            oldSession.Last(MediaCommandKind.Transport).Transport == MediaTransport.Play,
            "Retired metadata must not submit an old fill pause command after replacement.");
        foreach (var command in oldSession.Commands)
        {
            Check(command.Kind != MediaCommandKind.Seek, "Retired metadata must not seek the old source after replacement.");
        }
    }

    /// <summary>Observes an actual queued metadata operation read-only so its public completed Task can prove exact exception identity.</summary>
    /// <param name="dispatcher">The genuine isolated owner.</param>
    /// <returns>The actual pending Render operation; no clock/controller state or queue is mutated.</returns>
    private static DispatcherOperation AwaitMetadataOperation(Dispatcher dispatcher)
    {
        const string GateFieldName = "_gate";
        const string QueueFieldName = "_queue";
        const BindingFlags ObserverFlags = BindingFlags.Instance | BindingFlags.NonPublic;
        if (typeof(Dispatcher).GetField(GateFieldName, ObserverFlags)?.GetValue(dispatcher) is not MediaTestLock gate)
        {
            throw new InvalidOperationException("Actual dispatcher observation gate is absent.");
        }

        var queue = typeof(Dispatcher).GetField(QueueFieldName, ObserverFlags)?.GetValue(dispatcher)
            as PriorityQueue<DispatcherOperation, (int Priority, long Sequence)>
            ?? throw new InvalidOperationException("Actual dispatcher observation queue is absent.");
        DispatcherOperation? metadata = null;
        WaitUntil(
            () =>
            {
                lock (gate)
                {
                    if (!queue.TryPeek(out var actual, out _) || actual.Priority != DispatcherPriority.Render)
                    {
                        return false;
                    }

                    metadata = actual;
                    return true;
                }
            },
            static () => _ = Thread.Yield());
        return metadata ?? throw new InvalidOperationException("Actual queued metadata operation was not observed.");
    }

    /// <summary>Creates a genuine controllable source clock with automatic natural duration.</summary>
    /// <returns>The genuine started MediaClock.</returns>
    private static MediaClock CreateClock() => new MediaTimeline(ClockSource).CreateClock();

    /// <summary>Checks exact assigned finite request settings instead of applying a geometry tolerance to stored values.</summary>
    /// <param name="actual">The actual stored/requested rate.</param>
    /// <param name="expected">The expected exact assigned rate product.</param>
    /// <returns>Whether the stored values have identical bits.</returns>
    private static bool SameRate(double actual, double expected) => BitConverter.DoubleToInt64Bits(actual) == BitConverter.DoubleToInt64Bits(expected);

    /// <summary>Installs an independent contract provider without decoding/device claims.</summary>
    /// <param name="canPause">The genuine selected-source pause capability.</param>
    /// <param name="canSeek">The genuine selected-source seek capability.</param>
    /// <param name="duration">The explicit known/unknown selected source duration.</param>
    /// <returns>The installed independent provider.</returns>
    private static FixtureProvider InstallProvider(bool canPause = true, bool canSeek = true, Duration? duration = null)
    {
        var provider = new FixtureProvider(canPause, canSeek, duration ?? new Duration(TimeSpan.FromSeconds(StreamSeconds)));
        MediaServices.Provider = provider;
        return provider;
    }

    /// <summary>Waits for real opened publication and owner command delivery.</summary>
    /// <param name="provider">The independent request receiver.</param>
    /// <param name="dispatcher">The actual owner dispatcher.</param>
    /// <param name="count">The expected independent source count.</param>
    private static void AwaitOpened(FixtureProvider provider, Dispatcher dispatcher, int count = 1) =>
        PumpUntil(dispatcher, () => provider.Sessions.Count == count && provider.Last?.CommandCount >= FixtureSession.InitialCommands);

    /// <summary>Waits for actual controller release without speculative disposal flags in production.</summary>
    /// <param name="session">The actual provider-owned session.</param>
    private static void AwaitClosed(FixtureSession session) => WaitUntil(() => session.Disposed, static () => _ = Thread.Yield());

    /// <summary>Advances only the public injected monotonic provider and pumps the genuine timing scheduler.</summary>
    /// <param name="time">The actual dispatcher time provider.</param>
    /// <param name="dispatcher">The owner.</param>
    /// <param name="elapsed">The explicit virtual elapsed interval.</param>
    private static void Advance(ManualTime time, Dispatcher dispatcher, TimeSpan elapsed)
    {
        time.Advance(elapsed);
        dispatcher.Pump();
    }

    /// <summary>Pumps actual owner dispatch until one independent provider observation appears.</summary>
    /// <param name="dispatcher">The actual owner.</param>
    /// <param name="condition">The public observation condition.</param>
    private static void PumpUntil(Dispatcher dispatcher, Func<bool> condition) => WaitUntil(condition, dispatcher.Pump);

    /// <summary>Bounds worker/owner handoff without sleeps or blocking async disposal.</summary>
    /// <param name="condition">The actual observation condition.</param>
    /// <param name="advance">The finite progress operation.</param>
    private static void WaitUntil(Func<bool> condition, Action advance)
    {
        var start = Stopwatch.GetTimestamp();
        while (!condition())
        {
            if (Stopwatch.GetElapsedTime(start) > TimeSpan.FromSeconds(WaitSeconds))
            {
                throw new TimeoutException("The independent clock/source observation did not arrive.");
            }

            advance();
            _ = Thread.Yield();
        }
    }

    /// <summary>Checks actual InvalidOperationException boundaries.</summary>
    /// <param name="operation">The genuine public operation.</param>
    /// <returns>Whether the required rejection occurred.</returns>
    private static bool Rejects(Action operation) => Capture(operation) is InvalidOperationException;

    /// <summary>Captures an actual thrown instance without normalizing later failures.</summary>
    /// <param name="operation">The public operation.</param>
    /// <returns>The actual thrown error.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Checks each meaningful independent requirement on the actual owner thread.</summary>
    /// <param name="condition">The observed requirement.</param>
    /// <param name="message">The specific failure.</param>
    private static void Check(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Allocates an actual abandoned player without preserving it on the caller stack.</summary>
    /// <param name="clock">The retained real timing clock.</param>
    /// <param name="provider">The independent session owner.</param>
    /// <param name="dispatcher">The actual owner.</param>
    /// <returns>The weak genuine player target.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference MakeAbandonedPlayer(MediaClock clock, FixtureProvider provider, Dispatcher dispatcher)
    {
        var player = new MediaPlayer { Clock = clock };
        AwaitOpened(provider, dispatcher);
        return new(player);
    }

    /// <summary>Collects the real player to detect strong event roots and actual finalizer ownership release.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    [SuppressMessage(
        "Performance",
        "PSH1021",
        Justification = "This isolated real-clock/player lifetime regression needs forced collection/finalization " +
            "to prove the retained clock does not root its native-session owner.")]
    private static void Collect()
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();
    }

    /// <summary>Creates a real foreign-owner clock and retires only that owner's dispatcher.</summary>
    /// <returns>The actual foreign clock.</returns>
    private static MediaClock CreateForeignClock()
    {
        MediaClock? clock = null;
        Exception? failure = null;
        var owner = new Thread(() =>
        {
            try
            {
                clock = CreateClock();
            }
            catch (Exception error)
            {
                failure = error;
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        }) { IsBackground = true };
        owner.Start();
        if (!owner.Join(TimeSpan.FromSeconds(WaitSeconds)))
        {
            throw new TimeoutException("Foreign clock owner did not retire.");
        }

        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }

        return clock ?? throw new InvalidOperationException("Foreign clock was not created.");
    }

    /// <summary>Executes actual clock operations on a finite genuine dispatcher with the established injected-current test scope.</summary>
    /// <param name="operation">The public clock/provider scenario.</param>
    /// <returns>Completion after dispatcher and fixture resources retire and global provider is restored.</returns>
    private static async Task Run(Action<ManualTime, Dispatcher> operation)
    {
        var previous = MediaServices.Provider;
        var previousFactory = RPF.Presentation.PresentationRuntime.HostFactory;
        var applicationCurrent = typeof(Application).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Established application test isolation seam is absent.");
        var previousApplication = applicationCurrent.GetValue(null);
        applicationCurrent.SetValue(null, null);
        var complete = new TaskCompletionSource<OwnerResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var owner = new Thread(() => RunOwner(operation, complete)) { IsBackground = true };
        owner.Start();
        try
        {
            var result = await complete.Task.WaitAsync(TimeSpan.FromSeconds(OwnerSeconds));
            var failure = result.Failure;
            try
            {
                if (result.Provider is not null)
                {
                    await result.Provider.CleanupAsync().ConfigureAwait(false);
                }
            }
            catch (Exception error)
            {
                failure ??= ExceptionDispatchInfo.Capture(error);
            }

            failure?.Throw();
        }
        finally
        {
            MediaServices.Provider = previous;
            RPF.Presentation.PresentationRuntime.HostFactory = previousFactory;
            applicationCurrent.SetValue(null, previousApplication);
        }
    }

    /// <summary>Performs all actual owner-affine operations before handing off asynchronous fixture cleanup.</summary>
    /// <param name="operation">The real clock/provider scenario.</param>
    /// <param name="complete">The immutable first-error/provider handoff.</param>
    private static void RunOwner(Action<ManualTime, Dispatcher> operation, TaskCompletionSource<OwnerResult> complete)
    {
        var time = new ManualTime();
        var dispatcher = new Dispatcher(time);
        var current = typeof(Dispatcher).GetField("_current", BindingFlags.Static | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Established actual dispatcher test injection seam is absent.");
        current.SetValue(null, dispatcher);
        ExceptionDispatchInfo? failure = null;
        try
        {
            operation(time, dispatcher);
        }
        catch (Exception error)
        {
            failure = ExceptionDispatchInfo.Capture(error);
        }

        try
        {
            dispatcher.InvokeShutdown();
        }
        catch (Exception error)
        {
            failure ??= ExceptionDispatchInfo.Capture(error);
        }

        complete.SetResult(new(failure, MediaServices.Provider as FixtureProvider));
    }

    /// <summary>Provides actual monotonic elapsed time to the public dispatcher constructor.</summary>
    private sealed class ManualTime : TimeProvider
    {
        /// <summary>The independently advanced ticks.</summary>
        private long _ticks;

        /// <inheritdoc/>
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        /// <inheritdoc/>
        public override long GetTimestamp() => _ticks;

        /// <summary>Advances actual monotonic provider time.</summary>
        /// <param name="elapsed">The explicit virtual interval.</param>
        internal void Advance(TimeSpan elapsed) => _ticks += elapsed.Ticks;
    }

    /// <summary>Receives real source requests and owns independently allocated provider sessions.</summary>
    /// <param name="canPause">The actual fixture pause capability.</param>
    /// <param name="canSeek">The actual fixture seek capability.</param>
    /// <param name="duration">The actual known/unknown source metadata duration.</param>
    private sealed class FixtureProvider(bool canPause, bool canSeek, Duration duration) : IMediaProvider
    {
        /// <summary>The latest actual independent session.</summary>
        private FixtureSession? _last;

        /// <summary>The latest actual source request.</summary>
        private MediaOpenRequest? _request;

        /// <summary>Gets all actual independent sessions.</summary>
        internal ConcurrentQueue<FixtureSession> Sessions { get; } = new();

        /// <summary>Gets the independently received actual open requests.</summary>
        internal ConcurrentQueue<MediaOpenRequest> Requests { get; } = new();

        /// <summary>Gets the latest admitted session.</summary>
        internal FixtureSession? Last => Volatile.Read(ref _last);

        /// <summary>Gets the actual latest immutable open configuration.</summary>
        internal MediaOpenRequest? LastRequest => Volatile.Read(ref _request);

        /// <summary>Gets or sets the bounded independent observation before final session admission publication.</summary>
        internal Action<FixtureSession>? BeforeSessionAdmission { get; set; }

        /// <inheritdoc/>
        public ValueTask<IMediaSession> OpenAsync(MediaOpenRequest request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var session = new FixtureSession(request.SourceGeneration, canPause, canSeek, duration);
            Volatile.Write(ref _request, request);
            Volatile.Write(ref _last, session);
            Requests.Enqueue(request);
            BeforeSessionAdmission?.Invoke(session);
            Sessions.Enqueue(session);
            return ValueTask.FromResult<IMediaSession>(session);
        }

        /// <summary>Counts only actual independently received opens for a selected URI.</summary>
        /// <param name="source">The real request URI.</param>
        /// <returns>The actual observed request count.</returns>
        internal int CountRequests(Uri source)
        {
            var count = 0;
            foreach (var request in Requests)
            {
                if (request.Source == source)
                {
                    count++;
                }
            }

            return count;
        }

        /// <summary>Awaits fixture-only cleanup after all real observation assertions and owner retirement.</summary>
        /// <returns>Completion of fixture resource ownership.</returns>
        internal async ValueTask CleanupAsync()
        {
            foreach (var session in Sessions)
            {
                session.Cancel();
                await session.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    /// <summary>Produces independent public metadata/acknowledgement events and records genuine accepted requests.</summary>
    /// <param name="generation">The actual source generation in its received public request.</param>
    /// <param name="canPause">The actual selected audio pause capability.</param>
    /// <param name="canSeek">The actual selected audio seek capability.</param>
    /// <param name="duration">The actual immutable stream metadata duration.</param>
    private sealed class FixtureSession(ulong generation, bool canPause, bool canSeek, Duration duration) : IMediaSession
    {
        /// <summary>The actual controller's initial mix/rate/scrub/transport command count.</summary>
        internal const int InitialCommands = 4;

        /// <summary>The finite independent lifecycle event capacity.</summary>
        private const int EventCapacity = 16;

        /// <summary>The buffering progress the fixture reports.</summary>
        private const double BufferingFraction = 0.25;

        /// <summary>The download progress the fixture reports.</summary>
        private const double DownloadFraction = 0.5;

        /// <summary>The independently produced ordered event channel.</summary>
        private readonly Channel<MediaEvent> _events = Channel.CreateBounded<MediaEvent>(EventCapacity);

        /// <summary>The actual provider-owned release flag.</summary>
        private int _disposed;

        /// <summary>The independent acknowledged traversal identity.</summary>
        private ulong _traversal = 1;

        /// <inheritdoc/>
        public MediaMetadata Metadata { get; } = new(duration, 0, 0, true, false, canPause, canSeek);

        /// <inheritdoc/>
        public MediaSnapshot InitialSnapshot { get; } = new(generation, 0, 1, MediaPlaybackState.Paused, TimeSpan.Zero, false, null, null);

        /// <summary>Gets the actual received commands, never a prediction from player private state.</summary>
        internal ConcurrentQueue<MediaCommand> Commands { get; } = new();

        /// <summary>Gets the actual independent request count.</summary>
        internal int CommandCount => Commands.Count;

        /// <summary>Gets whether actual session cleanup completed.</summary>
        internal bool Disposed => Volatile.Read(ref _disposed) != 0;

        /// <inheritdoc/>
        public MediaCommandResult TryCommand(MediaCommand command)
        {
            Commands.Enqueue(command);
            if (command.Kind == MediaCommandKind.Seek && !Metadata.CanSeek)
            {
                return MediaCommandResult.Unsupported;
            }

            return command.Kind == MediaCommandKind.Transport && command.Transport == MediaTransport.Pause && !Metadata.CanPause
                ? MediaCommandResult.Unsupported
                : MediaCommandResult.Accepted;
        }

        /// <inheritdoc/>
        public async IAsyncEnumerable<MediaEvent> ReadEventsAsync([EnumeratorCancellation] CancellationToken cancellationToken)
        {
            await foreach (var item in _events.Reader.ReadAllAsync(cancellationToken).ConfigureAwait(false))
            {
                yield return item;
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
            Volatile.Write(ref _disposed, 1);
            return ValueTask.CompletedTask;
        }

        /// <summary>Reads the latest actual independently received command of one kind.</summary>
        /// <param name="kind">The command category.</param>
        /// <returns>The actual received command.</returns>
        internal MediaCommand Last(MediaCommandKind kind)
        {
            MediaCommand? found = null;
            foreach (var command in Commands)
            {
                if (command.Kind == kind)
                {
                    found = command;
                }
            }

            return found ?? throw new InvalidOperationException("Expected real provider command was not received.");
        }

        /// <summary>Publishes a lifecycle record the test chooses, with the snapshot of its current source.</summary>
        /// <param name="kind">The kind of the record.</param>
        /// <param name="buffering">Whether the snapshot reports buffering.</param>
        /// <param name="scriptType">The script command type, or null.</param>
        /// <param name="scriptParameter">The script command parameter, or null.</param>
        internal void PublishRecord(MediaEventKind kind, bool buffering, string? scriptType = null, string? scriptParameter = null)
        {
            var snapshot = new MediaSnapshot(generation, 0, _traversal, MediaPlaybackState.Playing, TimeSpan.Zero, buffering, buffering ? BufferingFraction : null, DownloadFraction);
            Check(_events.Writer.TryWrite(new(kind, snapshot, null, scriptType, scriptParameter)), "Independent bounded driver event queue must accept the actual record.");
        }

        /// <summary>Publishes a state snapshot with the player position the test drives.</summary>
        /// <param name="position">The player position.</param>
        /// <param name="state">The transport state the snapshot reports.</param>
        /// <param name="traversal">Whether the snapshot starts a new traversal, as an accepted seek does.</param>
        internal void PublishPosition(TimeSpan position, MediaPlaybackState state = MediaPlaybackState.Playing, bool traversal = false)
        {
            if (traversal)
            {
                _traversal++;
            }

            var snapshot = new MediaSnapshot(generation, 0, _traversal, state, position, false, null, null);
            Check(_events.Writer.TryWrite(new(MediaEventKind.State, snapshot)), "Independent bounded driver event queue must accept the position record.");
        }

        /// <summary>Publishes a deliberately independent driver acknowledgement only when the test tells its provider to apply a real received seek.</summary>
        /// <param name="command">The actual accepted provider command.</param>
        internal void PublishAcknowledgement(in MediaCommand command)
        {
            Check(command.SourceGeneration == generation && command.Kind == MediaCommandKind.Seek, "Driver acknowledgement must correspond to a real current-source seek request.");
            _traversal++;
            var snapshot = new MediaSnapshot(generation, command.Serial, _traversal, MediaPlaybackState.Paused, command.Position, false, null, null);
            Check(_events.Writer.TryWrite(new(MediaEventKind.State, snapshot)), "Independent bounded driver event queue must accept its actual acknowledgement.");
        }
    }

    /// <summary>Reads only the genuine protected public natural-duration contract through an independently authored subclass.</summary>
    private sealed class NaturalDurationProbe : MediaTimeline
    {
        /// <summary>Queries the actual associated-clock natural-duration protocol.</summary>
        /// <param name="clock">The genuine clock whose actual player metadata is queried.</param>
        /// <returns>The real protected contract result.</returns>
        internal Duration Read(Clock clock) => GetNaturalDurationCore(clock);
    }

    /// <summary>Creates genuine interface-owned hosts for the actual normal Window presentation boundary.</summary>
    private sealed class HostFactory : RPF.Presentation.IPresentationHostFactory
    {
        /// <inheritdoc/>
        public RPF.Presentation.IWindowHost Create(Window window) => new Host();
    }

    /// <summary>Owns a real public host lifetime without claiming OS/device window execution.</summary>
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

    /// <summary>Captures completed owner observations without changing clock or provider state.</summary>
    /// <param name="Failure">The first actual owner error.</param>
    /// <param name="Provider">The independently owned cleanup target.</param>
    private sealed record OwnerResult(ExceptionDispatchInfo? Failure, FixtureProvider? Provider);
}
