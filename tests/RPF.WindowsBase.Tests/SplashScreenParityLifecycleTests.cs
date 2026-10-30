// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Threading;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the SplashScreen show, close, fade and dispatcher lifecycle against recording fakes.</summary>
public sealed class SplashScreenParityLifecycleTests
{
    /// <summary>The lower-case resource key that the fake resources serve for the image.</summary>
    private const string ResourceKey = "splash.png";

    /// <summary>The fully opaque alpha value.</summary>
    private const int OpaqueAlpha = 255;

    /// <summary>The number of presentation attempts or releases that a test repeats.</summary>
    private const int RepeatCount = 2;

    /// <summary>The simulated time that each pumping pass adds while a fade runs.</summary>
    private static readonly TimeSpan FadeStep = TimeSpan.FromMilliseconds(5);

    /// <summary>The fade duration used by the fade tests.</summary>
    private static readonly TimeSpan FadeDuration = TimeSpan.FromSeconds(1);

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

    /// <summary>A presentation failure releases the cached resources, rethrows, and allows a later Show to retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PresenterFailureReleasesResourcesAndAllowsRetry()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter { FailureToThrow = new InvalidOperationException("presentation failed") };
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        Exception? first = null;
        Exception? second = null;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            first = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false));
            presenter.FailureToThrow = null;
            second = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false));
        });

        await Assert.That(first is InvalidOperationException { Message: "presentation failed" }).IsTrue();
        await Assert.That(second).IsNull();
        await Assert.That(presenter.PresentCount).IsEqualTo(RepeatCount);
        await Assert.That(presenter.Surfaces.Count).IsEqualTo(1);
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
        await Assert.That(resources.ReleaseCount).IsEqualTo(RepeatCount);
    }

    /// <summary>Closing a splash screen that was never shown releases its resources without presenting anything.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseBeforeShowReleasesResourcesWithoutPresenting()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        splash.Close(TimeSpan.Zero);
        SplashScreenParityHelpers.RunOnOwner(() => splash.Show(autoClose: false));

        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
        await Assert.That(presenter.PresentCount).IsEqualTo(1);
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

    /// <summary>A positive close duration fades the window through the clock, lowers its opacity, and disposes it at the end.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseWithFadeActivatesLowersOpacityAndDisposesAtTheEnd()
    {
        var resources = CreateResources();
        var presenter = new SplashScreenParityPresenter();
        var clock = new SplashScreenParityClock();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, clock);

        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            splash.Close(FadeDuration);
            SplashScreenParityHelpers.PumpUntil(() => presenter.Surfaces[0].DisposeCount > 0, clock, FadeStep);
        });

        var surface = presenter.Surfaces[0];
        await Assert.That(surface.ActivationCount).IsEqualTo(1);
        await Assert.That(surface.Opacities.Count).IsGreaterThan(0);
        await Assert.That(IsNonIncreasing(surface.Opacities)).IsTrue();
        await Assert.That((int)surface.Opacities[^1]).IsLessThan(OpaqueAlpha);
        await Assert.That(surface.DisposeCount).IsEqualTo(1);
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

    /// <summary>A second close while a fade runs keeps the existing fade instead of activating the window again.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SecondCloseWhileFadingKeepsTheExistingFade()
    {
        var presenter = new SplashScreenParityPresenter();
        var clock = new SplashScreenParityClock();
        var splash = SplashScreenParityHelpers.Create(CreateResources(), presenter, clock);

        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            splash.Close(FadeDuration);
            splash.Close(FadeDuration);
            SplashScreenParityHelpers.PumpUntil(() => presenter.Surfaces[0].DisposeCount > 0, clock, FadeStep);
        });

        var surface = presenter.Surfaces[0];
        await Assert.That(surface.ActivationCount).IsEqualTo(1);
        await Assert.That(surface.DisposeCount).IsEqualTo(1);
    }

    /// <summary>An auto-closing splash screen waits for the dispatcher to load before it starts fading.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AutoCloseStartsTheFadeOnlyAfterTheDispatcherLoads()
    {
        var presenter = new SplashScreenParityPresenter();
        var clock = new SplashScreenParityClock();
        var splash = SplashScreenParityHelpers.Create(CreateResources(), presenter, clock);

        var activationsBeforeLoad = -1;
        var activationsAfterLoad = -1;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: true);
            activationsBeforeLoad = presenter.Surfaces[0].ActivationCount;
            Dispatcher.CurrentDispatcher.Pump();
            activationsAfterLoad = presenter.Surfaces[0].ActivationCount;
            SplashScreenParityHelpers.PumpUntil(() => presenter.Surfaces[0].DisposeCount > 0, clock, FadeStep);
        });

        var surface = presenter.Surfaces[0];
        await Assert.That(activationsBeforeLoad).IsEqualTo(0);
        await Assert.That(activationsAfterLoad).IsEqualTo(1);
        await Assert.That(surface.Opacities.Count).IsGreaterThan(0);
        await Assert.That(surface.DisposeCount).IsEqualTo(1);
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
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            splash.Show(autoClose: false);
            var worker = new Thread(() =>
            {
                workerError = SplashScreenParityHelpers.Capture(() => splash.Close(TimeSpan.Zero));
                workerFinished = true;
            })
            { IsBackground = true };
            worker.Start();
            SplashScreenParityHelpers.PumpUntil(() => !worker.IsAlive, clock: null, clockStep: TimeSpan.Zero);
        });

        var surface = presenter.Surfaces[0];
        await Assert.That(workerFinished).IsTrue();
        await Assert.That(workerError).IsNull();
        await Assert.That(surface.DisposeCount).IsEqualTo(1);
        await Assert.That(resources.ReleaseCount).IsEqualTo(1);
    }

    /// <summary>Creates resources that serve the image under its lower-case key.</summary>
    /// <returns>The resource provider.</returns>
    private static SplashScreenParityResources CreateResources() => new SplashScreenParityResources().Add(ResourceKey, SplashScreenParityHelpers.CreateImage());

    /// <summary>Reports whether each opacity is less than or equal to the one before it.</summary>
    /// <param name="opacities">The opacities in the order that they were set.</param>
    /// <returns>True when the sequence never rises.</returns>
    private static bool IsNonIncreasing(IReadOnlyList<byte> opacities)
    {
        for (var index = 1; index < opacities.Count; index++)
        {
            if (opacities[index] > opacities[index - 1])
            {
                return false;
            }
        }

        return true;
    }
}
