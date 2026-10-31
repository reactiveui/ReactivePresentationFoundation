// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.Reflection;
using System.Resources;
using System.Windows;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks SplashScreen argument validation, resource lookup failures and missing-platform behaviour.</summary>
public sealed class SplashScreenParityValidationTests
{
    /// <summary>The resource name of the image that the missing-resource test requests.</summary>
    private const string MissingResourceName = "Missing/Image.PNG";

    /// <summary>The message that the missing-resource test expects, which uses the lower-case resource name.</summary>
    private const string MissingResourceMessage = "Cannot locate resource 'missing/image.png'.";

    /// <summary>The number of releases that a close without a presentation performs in the platform-missing test.</summary>
    private const int ExpectedReleaseCount = 1;

    /// <summary>The WPF parameter name of the resource name, which every validation failure for it must report.</summary>
    private const string ResourceNameParameter = "resourceName";

    /// <summary>A null resource assembly is rejected with the WPF parameter name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullResourceAssemblyIsRejectedByParameterName()
    {
        var error = SplashScreenParityHelpers.Capture(static () => _ = new SplashScreen((Assembly)null!, SplashScreenParityHelpers.ImageResourceName));
        await Assert.That(error is ArgumentNullException { ParamName: "resourceAssembly" }).IsTrue();
    }

    /// <summary>A null resource name is rejected with the WPF parameter name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullResourceNameIsRejectedByParameterName()
    {
        var error = SplashScreenParityHelpers.Capture(static () => _ = new SplashScreen(SplashScreenParityHelpers.TestAssembly, null!));
        await Assert.That(error is ArgumentNullException { ParamName: ResourceNameParameter }).IsTrue();
    }

    /// <summary>An empty resource name raises ArgumentNullException, as WPF does, rather than ArgumentException.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyResourceNameRaisesArgumentNullExceptionAsWpfDoes()
    {
        var error = SplashScreenParityHelpers.Capture(static () => _ = new SplashScreen(SplashScreenParityHelpers.TestAssembly, string.Empty));
        await Assert.That(error is ArgumentNullException { ParamName: ResourceNameParameter }).IsTrue();
    }

    /// <summary>The single-argument constructor rejects an empty name with the WPF parameter name, using the entry assembly of the host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EntryAssemblyConstructorRejectsEmptyNameByParameterName()
    {
        var error = SplashScreenParityHelpers.Capture(static () => _ = new SplashScreen(string.Empty));
        await Assert.That(error is ArgumentNullException { ParamName: ResourceNameParameter }).IsTrue();
    }

    /// <summary>Construction with a valid assembly and name reads no resources and presents nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidConstructionDoesNotReadResourcesOrPresent()
    {
        var resources = new SplashScreenParityResources();
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new());

        await Assert.That(splash).IsNotNull();
        await Assert.That(resources.Requests).IsEmpty();
        await Assert.That(presenter.PresentCount).IsEqualTo(0);
        await Assert.That(resources.ReleaseCount).IsEqualTo(0);
    }

    /// <summary>A missing resource fails with an IOException that names the lower-case resource, before any presentation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingResourceFailsWithLowerCaseNameBeforePresenting()
    {
        var resources = new SplashScreenParityResources();
        var presenter = new SplashScreenParityPresenter();
        var splash = SplashScreenParityHelpers.Create(resources, presenter, new(), MissingResourceName);

        Exception? error = null;
        SplashScreenParityHelpers.RunOnOwner(() => error = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false)));

        await Assert.That(error is IOException { Message: MissingResourceMessage }).IsTrue();
        await Assert.That(presenter.PresentCount).IsEqualTo(0);
        await Assert.That(resources.ReleaseCount).IsEqualTo(0);
    }

    /// <summary>Showing without a registered platform presenter fails with PlatformNotSupportedException each time and releases nothing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ShowWithoutPlatformPresenterIsExplicitlyUnsupported()
    {
        var resources = new SplashScreenParityResources().Add(SplashScreenParityHelpers.ImageResourceName.ToLowerInvariant(), SplashScreenParityHelpers.CreateImage());
        var splash = SplashScreenParityHelpers.Create(resources, presenter: null, new());

        Exception? first = null;
        Exception? second = null;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            first = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false));
            second = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false));
        });

        await Assert.That(first is PlatformNotSupportedException).IsTrue();
        await Assert.That(second is PlatformNotSupportedException).IsTrue();
        await Assert.That(resources.ReleaseCount).IsEqualTo(0);
    }

    /// <summary>Closing after an unsupported Show is harmless and releases the cached resources once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CloseAfterUnsupportedShowReleasesTheCachedResourcesOnce()
    {
        var resources = new SplashScreenParityResources().Add(SplashScreenParityHelpers.ImageResourceName.ToLowerInvariant(), SplashScreenParityHelpers.CreateImage());
        var splash = SplashScreenParityHelpers.Create(resources, presenter: null, new());

        Exception? show = null;
        Exception? close = null;
        SplashScreenParityHelpers.RunOnOwner(() =>
        {
            show = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false));
            close = SplashScreenParityHelpers.Capture(() => splash.Close(TimeSpan.Zero));
        });

        await Assert.That(show is PlatformNotSupportedException).IsTrue();
        await Assert.That(close).IsNull();
        await Assert.That(resources.ReleaseCount).IsEqualTo(ExpectedReleaseCount);
    }

    /// <summary>The public constructor reports a resource lookup failure, rather than a presentation, for an assembly without generated resources.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicConstructorReportsMissingGeneratedResourcesWithoutPresenting()
    {
        var splash = new SplashScreen(SplashScreenParityHelpers.TestAssembly, SplashScreenParityHelpers.ImageResourceName);

        Exception? error = null;
        SplashScreenParityHelpers.RunOnOwner(() => error = SplashScreenParityHelpers.Capture(() => splash.Show(autoClose: false)));

        await Assert.That(error is MissingManifestResourceException).IsTrue();
    }
}
