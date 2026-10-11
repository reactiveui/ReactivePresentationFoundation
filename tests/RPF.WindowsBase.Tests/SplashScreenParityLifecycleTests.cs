// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the SplashScreen show, close, fade and dispatcher lifecycle against recording fakes.</summary>
public sealed class SplashScreenParityLifecycleTests
{
    /// <summary>The lower-case resource key that the fake resources serve for the image.</summary>
    private const string ResourceKey = "splash.png";

    /// <summary>The number of presentation attempts that a test repeats.</summary>
    private const int RepeatCount = 2;

    /// <summary>The number of resource releases after a failed presentation, followed by a close of the window that the retry showed.</summary>
    private const int ReleaseCountAfterFailedShowAndClose = 2;

    /// <summary>The number of resource releases after two closes of a shown window, one release for each close.</summary>
    private const int ReleaseCountAfterTwoCloses = 2;

    /// <summary>The number of opacity samples in a fade that is observed at its start, halfway point and one millisecond before its end.</summary>
    private const int FadeSampleCount = 3;

    /// <summary>The message of the exception that a null surface raises.</summary>
    private const string NullSurfaceMessage = "The platform presenter did not return a splash screen surface.";

    /// <summary>The message of the presentation failure that the failure tests inject.</summary>
    private const string PresentationFailureMessage = "presentation failed";

    /// <summary>The message of the window disposal failure that the disposal test injects.</summary>
    private const string DisposeFailureMessage = "dispose failed";

    /// <summary>The message of the resource release failure that the release tests inject.</summary>
    private const string ReleaseFailureMessage = "release failed";

    /// <summary>The key under which a release failure is recorded on the presentation failure, as the splash screen stores it.</summary>
    private const string ReleaseFailureKey = "RPF.SplashScreen.ReleaseFailure";

    /// <summary>The opacity of a fully visible window.</summary>
    private const byte OpaqueOpacity = 255;

    /// <summary>The opacity of a window halfway through its fade, which is 127.5 truncated.</summary>
    private const byte HalfwayOpacity = 127;

    /// <summary>The opacity of a window that has almost finished its fade.</summary>
    private const byte TransparentOpacity = 0;

    /// <summary>The fade duration that the close tests use, which WPF defines as one second in the close example.</summary>
    private static readonly TimeSpan FadeDuration = TimeSpan.FromSeconds(1);

    /// <summary>The simulated time from the close of a one-second fade to its halfway point.</summary>
    private static readonly TimeSpan FadeToHalfway = TimeSpan.FromMilliseconds(500);

    /// <summary>The simulated time from the halfway point of a one-second fade to one millisecond before its end.</summary>
    private static readonly TimeSpan FadeToOneMillisecondBeforeEnd = TimeSpan.FromMilliseconds(499);

    /// <summary>The simulated time from the dispatcher load of an auto-closing splash screen to the halfway point of its fade.</summary>
    private static readonly TimeSpan AutoCloseToHalfway = TimeSpan.FromMilliseconds(150);

    /// <summary>The simulated time from the halfway point of an auto-closing fade to one millisecond before its end.</summary>
    private static readonly TimeSpan AutoCloseToOneMillisecondBeforeEnd = TimeSpan.FromMilliseconds(149);

    /// <summary>The simulated time that passes before the dispatcher loads, which proves that the fade is not timed from Show.</summary>
    private static readonly TimeSpan AutoCloseLoadDelay = TimeSpan.FromSeconds(5);

    /// <summary>The smallest step of simulated time that the tests use to reach the end of a fade.</summary>
    private static readonly TimeSpan OneMillisecond = TimeSpan.FromMilliseconds(1);

    /// <summary>Show presents the lower-case resource once, and repeated Show calls are not errors.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowPresentsTheLowerCaseResourceOnceAndIgnoresRepeatedShow()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            splash.Show(autoClose: false, topMost: true);
        });

        await Assert.That(presenter.PresentCount).IsEqualTo(1);
        await Assert.That(presenter.LastImage.SequenceEqual(SplashScreenParityHelpers.CreateImage())).IsTrue();
        await Assert.That(presenter.LastTopMost).IsFalse();
        await Assert.That(presenter.LastAssembly).IsEqualTo(SplashScreenParityHelpers.TestAssembly);
        await Assert.That(resources.Requests).IsEquivalentTo([ResourceKey]);
    }

    /// <summary>The topmost request reaches the presenter, and the resource assembly is the one supplied.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TopMostRequestReachesThePresenter()
    {
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(CreateResources(), presenter, new());

        SplashScreenParityHelpers.RunOnOwner(() => splash.Show(autoClose: false, topMost: true));

        await Assert.That(presenter.LastTopMost).IsTrue();
        await Assert.That(presenter.LastAssembly).IsEqualTo(SplashScreenParityHelpers.TestAssembly);
    }

    /// <summary>When the literal name is missing, the URI-escaped resource identifier is used as the fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EscapedResourceIdentifierIsUsedWhenTheLiteralNameIsMissing()
    {
        var resources = new SplashScreenParityResources().Add("images/a%23b.png", SplashScreenParityHelpers.CreateImage());
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new(), "Images/A#B.png");

        SplashScreenParityHelpers.RunOnOwner(() => splash.Show(autoClose: false));

        await Assert.That(resources.Requests).IsEquivalentTo(["images/a#b.png", "images/a%23b.png"], TUnit.Assertions.Enums.CollectionOrdering.Matching);
        await Assert.That(presenter.PresentCount).IsEqualTo(1);
        await Assert.That(presenter.LastImage.SequenceEqual(SplashScreenParityHelpers.CreateImage())).IsTrue();
    }

    /// <summary>The presenter is read when the splash screen is shown, so one registered after construction is used.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresenterIsReadWhenShownNotWhenConstructed()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter();
        SplashScreenParityPresenter? registered = null;
        var splash = new SplashScreen(
            SplashScreenParityHelpers.TestAssembly,
            SplashScreenParityHelpers.ImageResourceName,
            resources,
            () => registered,
            new SplashScreenParityClock());

        registered = presenter;
        SplashScreenParityHelpers.RunOnOwner(() => splash.Show(autoClose: false));

        await Assert.That(presenter.PresentCount).IsEqualTo(1);
        await Assert.That(presenter.Surfaces.Count).IsEqualTo(1);
    }

    /// <summary>A presentation failure releases the cached resources, rethrows, and allows a later Show to retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresenterFailureReleasesResourcesAndAllowsRetry()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter { FailureToThrow = new InvalidOperationException(PresentationFailureMessage) };
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        Exception? first = null;
        Exception? second = null;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            first = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false));
            presenter.FailureToThrow = null;
            second = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false));
        });

        await Assert.That(first is InvalidOperationException { Message: PresentationFailureMessage }).IsTrue();
        await Assert.That(second).IsNull();
        await Assert.That(presenter.PresentCount).IsEqualTo(RepeatCount);
        await Assert.That(presenter.Surfaces.Count).IsEqualTo(1);
        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
    }

    /// <summary>When releasing the resources also fails after a presentation failure, the presentation failure still reaches the caller and carries the release failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresenterFailureKeepsItsExceptionWhenTheResourceReleaseAlsoFails()
    {
        var resources = CreateResources();
        resources.ReleaseBehavior = static () => throw new IOException(ReleaseFailureMessage);
        var presenter = new SplashScreenParityPresenter { FailureToThrow = new InvalidOperationException(PresentationFailureMessage) };
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        Exception? error = null;
        SplashScreenParityHelpers.RunOnOwner(() => error = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false)));

        await Assert.That(error is InvalidOperationException { Message: PresentationFailureMessage }).IsTrue();
        await Assert.That(error?.Data[ReleaseFailureKey] is IOException { Message: ReleaseFailureMessage }).IsTrue();
        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
    }

    /// <summary>A presenter that returns no surface fails the Show, releases the resources, and keeps no surface to leak.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullSurfaceIsAPresenterFailureThatReleasesResources()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter { ReturnsNullSurface = true };
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        Exception? failed = null;
        Exception? retried = null;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            failed = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false));
            presenter.ReturnsNullSurface = false;
            retried = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false));
            splash.Close(TimeSpan.Zero);
        });

        await Assert.That(failed is InvalidOperationException { Message: NullSurfaceMessage }).IsTrue();
        await Assert.That(retried).IsNull();
        await Assert.That(presenter.PresentCount).IsEqualTo(RepeatCount);
        await Assert.That(presenter.Surfaces.Count).IsEqualTo(1);
        await Assert.That(presenter.Surfaces[0].DisposeCount).IsEqualTo(1);
        await Assert.That(resources.ReleaseCount).IsEqualTo(ReleaseCountAfterFailedShowAndClose);
    }

    /// <summary>A failing window disposal still releases the cached resources, and its exception reaches the caller.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SurfaceDisposeFailureStillReleasesCachedResources()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        Exception? error = null;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            presenter.Surfaces[0].DisposeBehavior = static () => throw new IOException(DisposeFailureMessage);
            error = SplashScreenParityHelpers.Capture(() => splash.Close(TimeSpan.Zero));
        });

        await Assert.That(error is IOException { Message: DisposeFailureMessage }).IsTrue();
        await Assert.That(presenter.Surfaces[0].DisposeCount).IsEqualTo(1);
        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
    }

    /// <summary>
    /// When window disposal and the resource release both fail during a close, the release failure reaches the caller and
    /// replaces the disposal failure, because the release runs in the finally block after the disposal.
    /// </summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseReportsTheReleaseFailureWhenTheWindowDisposalAlsoFails()
    {
        var resources = CreateResources();
        resources.ReleaseBehavior = static () => throw new IOException(ReleaseFailureMessage);
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        Exception? error = null;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            presenter.Surfaces[0].DisposeBehavior = static () => throw new InvalidOperationException(DisposeFailureMessage);
            error = SplashScreenParityHelpers.Capture(() => splash.Close(TimeSpan.Zero));
        });

        await Assert.That(error is IOException { Message: ReleaseFailureMessage }).IsTrue();
        await Assert.That(presenter.Surfaces[0].DisposeCount).IsEqualTo(1);
        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
    }

    /// <summary>A zero or negative close duration disposes the window immediately, and a repeated close is harmless.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ZeroOrNegativeCloseDisposesTheWindowImmediately()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            splash.Close(TimeSpan.Zero);
            splash.Close(TimeSpan.FromSeconds(-1));
        });

        var surface = presenter.Surfaces[0];
        await Assert.That(surface.DisposeCount).IsEqualTo(1);
        await Assert.That(surface.ActivationCount).IsEqualTo(0);
        await Assert.That(surface.Opacities.Count).IsEqualTo(0);
        await Assert.That(resources.ReleaseCount).IsEqualTo(ReleaseCountAfterTwoCloses);
    }

    /// <summary>Closing a splash screen that was never shown releases its resources without presenting, and a later Show still presents the image.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseBeforeShowReleasesResourcesThenShowPresents()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        splash.Close(TimeSpan.Zero);

        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
        await Assert.That(presenter.PresentCount).IsEqualTo(0);

        SplashScreenParityHelpers.RunOnOwner(() => splash.Show(autoClose: false));

        await Assert.That(presenter.PresentCount).IsEqualTo(1);
        await Assert.That(presenter.Surfaces.Count).IsEqualTo(1);
        await Assert.That(presenter.Surfaces[0].DisposeCount).IsEqualTo(0);
    }

    /// <summary>A Show after a Close presents a new window, and the closed window stays disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowAfterCloseCreatesANewWindow()
    {
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(CreateResources(), presenter, new());

        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            splash.Close(TimeSpan.Zero);
            splash.Show(autoClose: false);
        });

        await Assert.That(presenter.PresentCount).IsEqualTo(RepeatCount);
        await Assert.That(presenter.Surfaces[0].DisposeCount).IsEqualTo(1);
        await Assert.That(presenter.Surfaces[1].DisposeCount).IsEqualTo(0);
    }

    /// <summary>A one-second fade samples its opacity from the clock, stays visible until one second has passed, and disposes the window at that instant.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseWithOneSecondFadeLowersOpacityThroughTheClockAndDisposesAtItsEnd()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter();
        var clock = new SplashScreenParityClock();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, clock);

        var activationsAfterClose = -1;
        var disposedBeforeEnd = -1;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            var window = presenter.Surfaces[0];
            splash.Close(FadeDuration);
            activationsAfterClose = window.ActivationCount;

            // The first frame is at the close instant, so the window is still fully opaque.
            AdvanceAndWaitForFrame(clock, window, TimeSpan.Zero);
            AdvanceAndWaitForFrame(clock, window, FadeToHalfway);
            AdvanceAndWaitForFrame(clock, window, FadeToOneMillisecondBeforeEnd);
            disposedBeforeEnd = window.DisposeCount;
            AdvanceAndWaitForFrame(clock, window, OneMillisecond);
        });

        var finalWindow = presenter.Surfaces[0];
        await Assert.That(activationsAfterClose).IsEqualTo(1);
        await Assert.That(finalWindow.Opacities.Count).IsEqualTo(FadeSampleCount);
        await Assert.That(finalWindow.Opacities[0]).IsEqualTo(OpaqueOpacity);
        await Assert.That(finalWindow.Opacities[1]).IsEqualTo(HalfwayOpacity);
        await Assert.That(finalWindow.Opacities[2]).IsEqualTo(TransparentOpacity);
        await Assert.That(disposedBeforeEnd).IsEqualTo(0);
        await Assert.That(finalWindow.DisposeCount).IsEqualTo(1);
        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
    }

    /// <summary>When the window cannot be activated the fade is skipped and the window is disposed at once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FadeIsSkippedWhenTheWindowCannotBeActivated()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            presenter.Surfaces[0].ActivationSucceeds = false;
            splash.Close(FadeDuration);
        });

        var surface = presenter.Surfaces[0];
        await Assert.That(surface.ActivationCount).IsEqualTo(1);
        await Assert.That(surface.Opacities.Count).IsEqualTo(0);
        await Assert.That(surface.DisposeCount).IsEqualTo(1);
        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
    }

    /// <summary>A second close while a fade runs keeps the existing fade, so the window still disposes at one second.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SecondCloseWhileFadingKeepsTheExistingFade()
    {
        var presenter = new SplashScreenParityPresenter();
        var clock = new SplashScreenParityClock();
        var splash = SplashScreenParityHelpers.Create(CreateResources(), presenter, clock);

        var disposedBeforeEnd = -1;
        var opacityBeforeEnd = TransparentOpacity;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            var window = presenter.Surfaces[0];
            splash.Close(FadeDuration);
            AdvanceAndWaitForFrame(clock, window, TimeSpan.Zero);
            AdvanceAndWaitForFrame(clock, window, FadeToHalfway);

            // A restarted fade would end at 1.5 seconds, so the window would still be visible at one second.
            splash.Close(FadeDuration);
            AdvanceAndWaitForFrame(clock, window, FadeToOneMillisecondBeforeEnd);
            opacityBeforeEnd = window.Opacities[^1];
            disposedBeforeEnd = window.DisposeCount;
            AdvanceAndWaitForFrame(clock, window, OneMillisecond);
        });

        var surface = presenter.Surfaces[0];
        await Assert.That(surface.ActivationCount).IsEqualTo(1);
        await Assert.That(opacityBeforeEnd).IsEqualTo(TransparentOpacity);
        await Assert.That(disposedBeforeEnd).IsEqualTo(0);
        await Assert.That(surface.DisposeCount).IsEqualTo(1);
    }

    /// <summary>An auto-closing splash screen starts its fade when the dispatcher loads, and fades for 0.3 seconds from that instant.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoCloseFadesForTheFixedDurationAfterTheDispatcherLoads()
    {
        var presenter = new SplashScreenParityPresenter();
        var clock = new SplashScreenParityClock();
        var resources = CreateResources();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, clock);

        // The timeline below must add up to the production auto-close duration, so the end of the fade is observed exactly.
        await Assert.That(AutoCloseToHalfway + AutoCloseToOneMillisecondBeforeEnd + OneMillisecond).IsEqualTo(SplashScreen.AutoCloseFadeoutDuration);

        var activationsBeforeLoad = -1;
        var activationsAfterLoad = -1;
        var opacityAtHalfway = TransparentOpacity;
        var disposedBeforeEnd = -1;
        var opacityBeforeEnd = OpaqueOpacity;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: true);
            var window = presenter.Surfaces[0];
            activationsBeforeLoad = window.ActivationCount;

            // The fade is timed from the dispatcher load, not from Show, so the clock moves before the load runs.
            clock.Advance(AutoCloseLoadDelay);
            SplashScreenParityHelpers.PushFrameUntil(window, () => window.ActivationCount > 0);
            activationsAfterLoad = window.ActivationCount;

            AdvanceAndWaitForFrame(clock, window, AutoCloseToHalfway);
            opacityAtHalfway = window.Opacities[^1];
            AdvanceAndWaitForFrame(clock, window, AutoCloseToOneMillisecondBeforeEnd);
            disposedBeforeEnd = window.DisposeCount;
            opacityBeforeEnd = window.Opacities[^1];
            AdvanceAndWaitForFrame(clock, window, OneMillisecond);
        });

        var surface = presenter.Surfaces[0];
        await Assert.That(activationsBeforeLoad).IsEqualTo(0);
        await Assert.That(activationsAfterLoad).IsEqualTo(1);
        await Assert.That(opacityAtHalfway).IsEqualTo(HalfwayOpacity);
        await Assert.That(disposedBeforeEnd).IsEqualTo(0);
        await Assert.That(opacityBeforeEnd).IsEqualTo(TransparentOpacity);
        await Assert.That(surface.DisposeCount).IsEqualTo(1);
        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
    }

    /// <summary>A close from another thread is marshalled to the owning dispatcher and completes there.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseFromAnotherThreadIsMarshalledToTheOwningDispatcher()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        Exception? workerError = null;
        var workerFinished = false;
        var ownerThreadId = -1;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            ownerThreadId = Environment.CurrentManagedThreadId;
            splash.Show(autoClose: false);
            var window = presenter.Surfaces[0];
            var worker = new Thread(() =>
            {
                workerError = SplashScreenParityHelpers.Capture(() => splash.Close(TimeSpan.Zero));
                workerFinished = true;
            })
            { IsBackground = true };
            worker.Start();

            // The worker's close blocks until the owner runs it, so the owner pumps until the window is disposed and then joins.
            SplashScreenParityHelpers.PushFrameUntil(window, () => window.DisposeCount > 0);
            worker.Join();
        });

        var surface = presenter.Surfaces[0];
        await Assert.That(workerFinished).IsTrue();
        await Assert.That(workerError).IsNull();
        await Assert.That(surface.DisposeCount).IsEqualTo(1);
        await Assert.That(surface.DisposeThreadId).IsEqualTo(ownerThreadId);
        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
    }

    /// <summary>Creates resources that serve the image under its lower-case key.</summary>
    /// <returns>The resource provider.</returns>
    private static SplashScreenParityResources CreateResources() => new SplashScreenParityResources().Add(ResourceKey, SplashScreenParityHelpers.CreateImage());

    /// <summary>Advances the fake clock, then runs the owner dispatcher until the window samples its opacity or is disposed.</summary>
    /// <param name="clock">The fake clock.</param>
    /// <param name="window">The window whose fade is observed.</param>
    /// <param name="by">The simulated time to add before waiting.</param>
    private static void AdvanceAndWaitForFrame(SplashScreenParityClock clock, SplashScreenParitySurface window, TimeSpan by)
    {
        var samples = window.Opacities.Count;
        clock.Advance(by);
        SplashScreenParityHelpers.PushFrameUntil(window, () => window.Opacities.Count > samples || window.DisposeCount > 0);
    }
}
