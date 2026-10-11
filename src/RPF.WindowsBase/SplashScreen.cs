// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d (WindowsBase SplashScreen.cs).
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows.Threading;

namespace System.Windows;

#nullable disable annotations

/// <summary>Shows an image in a borderless window while an application starts, and closes it with an optional fade.</summary>
public class SplashScreen
{
    /// <summary>The fade applied when a splash screen shown with <c>autoClose</c> closes once the dispatcher loads.</summary>
    internal static readonly TimeSpan AutoCloseFadeoutDuration = TimeSpan.FromSeconds(0.3);

    /// <summary>The opacity of a fully visible window.</summary>
    private const int OpaqueAlpha = 255;

    /// <summary>The key under which a release failure is recorded on the presentation failure that it followed.</summary>
    private const string ReleaseFailureDataKey = "RPF.SplashScreen.ReleaseFailure";

    /// <summary>The interval between fade frames, which gives about 30 frames per second.</summary>
    private static readonly TimeSpan FadeFrameInterval = TimeSpan.FromMilliseconds(30);

    /// <summary>The boxed true value that reports a completed close on the owning dispatcher.</summary>
    private static readonly object CompletedResult = true;

    /// <summary>Reads the registered presenter. The public constructors pass it so that the presenter is read when the window is shown.</summary>
    private static readonly Func<SplashScreenPresentation.IPresenter> RegisteredPresenterProvider = static () => SplashScreenPresentation.Presenter;

    /// <summary>The resource name that the developer supplied, in lower case as WPF stores it.</summary>
    private readonly string _resourceName;

    /// <summary>The assembly that supplied the splash screen image.</summary>
    private readonly Assembly _resourceAssembly;

    /// <summary>The source of the encoded image.</summary>
    private readonly SplashScreenResources.IProvider _resources;

    /// <summary>Reads the presenter that shows the image, which is null when the platform provides none. It is called from <see cref="Show(bool, bool)"/>.</summary>
    private readonly Func<SplashScreenPresentation.IPresenter> _presenterProvider;

    /// <summary>The clock that times the fade.</summary>
    private readonly TimeProvider _timeProvider;

    /// <summary>The presented window, or null before <see cref="Show(bool, bool)"/> and after the resources are destroyed.</summary>
    private SplashScreenPresentation.ISurface _surface;

    /// <summary>The timer that drives the fade, or null when no fade is running.</summary>
    private DispatcherTimer _timer;

    /// <summary>The fade duration that the current fade started with.</summary>
    private TimeSpan _fadeoutDuration;

    /// <summary>The UTC instant at which the current fade ends.</summary>
    private DateTimeOffset _fadeoutEnd;

    /// <summary>The dispatcher that owns the presented window.</summary>
    private Dispatcher _dispatcher;

    /// <summary>Initializes a new instance of the <see cref="SplashScreen"/> class for an image resource of the entry assembly.</summary>
    /// <param name="resourceName">The name of the image resource.</param>
    public SplashScreen(string resourceName)
        : this(Assembly.GetEntryAssembly(), resourceName)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplashScreen"/> class for an image resource of the specified assembly.</summary>
    /// <param name="resourceAssembly">The assembly that contains the image resource.</param>
    /// <param name="resourceName">The name of the image resource.</param>
    public SplashScreen(Assembly resourceAssembly, string resourceName)
        : this(resourceAssembly, resourceName, resources: null, presenterProvider: RegisteredPresenterProvider, timeProvider: TimeProvider.System)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="SplashScreen"/> class with explicit resource, presentation and timing services.</summary>
    /// <param name="resourceAssembly">The assembly that contains the image resource.</param>
    /// <param name="resourceName">The name of the image resource.</param>
    /// <param name="resources">The resource provider, or null to read the generated resources of the assembly.</param>
    /// <param name="presenterProvider">Reads the presenter when the window is shown, or returns null when the platform provides none.</param>
    /// <param name="timeProvider">The clock that times the fade.</param>
    internal SplashScreen(
        Assembly resourceAssembly,
        string resourceName,
        SplashScreenResources.IProvider resources,
        Func<SplashScreenPresentation.IPresenter> presenterProvider,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(resourceAssembly);

        // WPF reports an empty resource name as a null argument, so the same exception type is kept here.
        ArgumentNullException.ThrowIfNull(resourceName);
        if (resourceName.Length == 0)
        {
            throw new ArgumentNullException(nameof(resourceName));
        }

        _resourceName = resourceName.ToLowerInvariant();
        _resourceAssembly = resourceAssembly;
        _resources = resources ?? SplashScreenResources.CreateForAssembly(resourceAssembly);
        _presenterProvider = presenterProvider;
        _timeProvider = timeProvider;
    }

    /// <summary>Shows the splash screen, closing it automatically once the dispatcher loads when requested.</summary>
    /// <param name="autoClose">Whether to fade the splash screen out once the dispatcher loads.</param>
    public void Show(bool autoClose)
    {
        Show(autoClose, topMost: false);
    }

    /// <summary>Shows the splash screen, optionally above other windows and closing it automatically.</summary>
    /// <param name="autoClose">Whether to fade the splash screen out once the dispatcher loads.</param>
    /// <param name="topMost">Whether the splash screen stays above other windows.</param>
    public void Show(bool autoClose, bool topMost)
    {
        // Showing again is not an error, since the splash screen is already visible.
        if (_surface is not null)
        {
            return;
        }

        using Stream resourceStream = GetResourceStream()
            ?? throw new IOException($"Cannot locate resource '{_resourceName}'.");
        _ = resourceStream.Seek(0, SeekOrigin.Begin);
        var encodedImage = new byte[checked((int)resourceStream.Length)];
        resourceStream.ReadExactly(encodedImage);

        // The presenter is read here rather than in the constructor, so a splash screen created before the platform
        // registers its presenter still shows the image.
        var presenter = _presenterProvider()
            ?? throw new PlatformNotSupportedException("SplashScreen image presentation is not available because no platform presenter is registered.");
        SplashScreenPresentation.ISurface surface;
        try
        {
            surface = presenter.Present(encodedImage, _resourceAssembly, topMost);
        }
        catch (Exception failure)
        {
            ReleaseAfterFailedPresentation(failure);
            throw;
        }

        // A presenter that returns no surface has failed, because there is no window for Close to dispose.
        if (surface is null)
        {
            var failure = new InvalidOperationException("The platform presenter did not return a splash screen surface.");
            ReleaseAfterFailedPresentation(failure);
            throw failure;
        }

        _surface = surface;
        if (autoClose)
        {
            _ = Dispatcher.CurrentDispatcher.BeginInvoke(
                DispatcherPriority.Loaded,
                (DispatcherOperationCallback)(static arg =>
                {
                    ((SplashScreen)arg).Close(AutoCloseFadeoutDuration);
                    return null;
                }),
                this);
        }

        // The window belongs to this thread, so Close marshals back here. The dispatcher is read only after the
        // window exists, as WPF does, so the failure path does not pay for it.
        _dispatcher = Dispatcher.CurrentDispatcher;
    }

    /// <summary>Closes the splash screen, fading it out over the specified duration.</summary>
    /// <param name="fadeoutDuration">The fade duration. A zero or negative duration closes the splash screen immediately.</param>
    public void Close(TimeSpan fadeoutDuration)
    {
        // A close that started a fade leaves the window to the fade timer.
        if (_dispatcher is not null && CloseOnOwner(fadeoutDuration) is true)
        {
            return;
        }

        // A window that was never shown, or a close that did not start a fade, is destroyed on this thread.
        DestroyResources();
    }

    /// <summary>Runs the close on the owning dispatcher, marshalling the call when the caller is on another thread.</summary>
    /// <param name="fadeoutDuration">The fade duration.</param>
    /// <returns>A boxed true when the close completed or a fade was started.</returns>
    private object CloseOnOwner(TimeSpan fadeoutDuration)
    {
        return _dispatcher.CheckAccess()
            ? CloseInternal(fadeoutDuration)
            : _dispatcher.Invoke(DispatcherPriority.Normal, (DispatcherOperationCallback)CloseInternal, fadeoutDuration);
    }

    /// <summary>Starts the fade on the owning dispatcher, or destroys the window when no fade applies.</summary>
    /// <param name="fadeOutArg">The boxed fade duration.</param>
    /// <returns>A boxed true when the close completed or a fade was started.</returns>
    private object CloseInternal(object fadeOutArg)
    {
        var fadeoutDuration = (TimeSpan)fadeOutArg;
        if (fadeoutDuration <= TimeSpan.Zero)
        {
            DestroyResources();
            return CompletedResult;
        }

        // A running fade, or a splash screen that is not shown, has nothing left to start.
        if (_timer is not null || _surface is null)
        {
            return CompletedResult;
        }

        // The fade is only visible when the window is active, so activation is required first.
        if (!_surface.TryActivate())
        {
            // The application is not in the foreground, so the animation is skipped.
            DestroyResources();
            return CompletedResult;
        }

        _timer = new DispatcherTimer { Interval = FadeFrameInterval };
        _fadeoutDuration = fadeoutDuration;
        _fadeoutEnd = _timeProvider.GetUtcNow() + _fadeoutDuration;
        _timer.Tick += OnFadeoutTick;
        _timer.Start();
        return CompletedResult;
    }

    /// <summary>Lowers the opacity of the window for one fade frame, or destroys it once the fade has ended.</summary>
    /// <param name="sender">The timer that raised the tick.</param>
    /// <param name="args">The tick arguments, which are not used.</param>
    private void OnFadeoutTick(object sender, EventArgs args)
    {
        var now = _timeProvider.GetUtcNow();
        if (now >= _fadeoutEnd)
        {
            DestroyResources();
            return;
        }

        var progress = (_fadeoutEnd - now).TotalMilliseconds / _fadeoutDuration.TotalMilliseconds;
        _surface?.SetOpacity((byte)(OpaqueAlpha * progress));
    }

    /// <summary>Stops the fade, disposes the window and releases the cached resources. Each step runs even when an earlier step throws.</summary>
    private void DestroyResources()
    {
        var timer = _timer;
        var surface = _surface;
        _timer = null;
        _surface = null;
        try
        {
            timer?.Stop();
        }
        finally
        {
            try
            {
                surface?.Dispose();
            }
            finally
            {
                _resources.ReleaseAllResources();
            }
        }
    }

    /// <summary>
    /// Releases the cached resources after a failed presentation. A failing release is recorded on the presentation failure
    /// rather than replacing it, so the caller still receives the exception that caused the failure.
    /// </summary>
    /// <param name="failure">The presentation failure that the caller receives.</param>
    private void ReleaseAfterFailedPresentation(Exception failure)
    {
        try
        {
            DestroyResources();
        }
        catch (Exception releaseFailure)
        {
            failure.Data[ReleaseFailureDataKey] = releaseFailure;
        }
    }

    /// <summary>Opens the image resource, first by its lower-case name and then by its resource identifier.</summary>
    /// <returns>The resource stream, or null when the resource does not exist.</returns>
    private Stream GetResourceStream()
    {
        // The name that the developer supplied is tried first, which covers the generated resources of an application.
        var stream = _resources.GetStream(_resourceName, CultureInfo.CurrentUICulture);
        if (stream is not null)
        {
            return stream;
        }

        // A name with special characters is stored under its URI-escaped identifier, which needs the slower conversion.
        var resourceName = SplashScreenResources.ResourceIdFromRelativePath(_resourceName);
        return _resources.GetStream(resourceName, CultureInfo.CurrentUICulture);
    }
}
