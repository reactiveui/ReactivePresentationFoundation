// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Installs text, image, clipboard and window services over a platform backend.</summary>
internal static class PlatformWpfBootstrap
{
    /// <summary>Identifies the internal default-scale bridge shared with text contracts.</summary>
    private const string SystemPixelsPerDipKey = "RPF.Text.SystemPixelsPerDip";

    /// <summary>The device-independent scale used when no system display is available.</summary>
    private const double DefaultPixelsPerDip = 1;

    /// <summary>The successful native query status.</summary>
    private const int SystemScaleSuccess = 0;

    /// <summary>The native status for an unavailable system display scale.</summary>
    private const int SystemScaleUnavailable = -4;

    /// <summary>Installs the presentation services over a specific platform backend.</summary>
    /// <param name="backend">The native window, input and clipboard services.</param>
    internal static void Initialize(INativeWindowBackend backend)
    {
        ArgumentNullException.ThrowIfNull(backend);
        PublishSystemPixelsPerDip(backend);
        System.Windows.Media.TextServices.Measurer = new SkiaTextMeasurer();
        var imageDecoder = new SkiaImageDecoder();
        System.Windows.Media.ImageServices.Decoder = imageDecoder;
        System.Windows.Media.ImageServices.PngEncoder = imageDecoder;
        System.Windows.Media.ImageServices.VisualRasterizer = new SkiaVisualRasterizer();
        System.Windows.Media.ImageServices.VisualDocumentWriterFactory = new SkiaVisualDocumentWriterFactory();
        Clipboard.Backend = new PlatformClipboardBackend(backend);
        RPF.Presentation.PresentationRuntime.HostFactory = new RustPresentationHostFactory(backend);
        RPF.Presentation.HwndSourceRuntime.WindowFactory = backend is INativeHwndSourceBackend sourceBackend ? new PlatformHwndSourceWindowFactory(backend, sourceBackend) : null;
        PublishSystemMetrics(backend);
    }

    /// <summary>Gives the system parameters the screens and the key repeat of a display server that reports them, unless a host installed its own source.</summary>
    /// <param name="backend">The native window services.</param>
    private static void PublishSystemMetrics(INativeWindowBackend backend)
    {
        if (backend is not INativeMetricsBackend metrics || RPF.Presentation.PresentationRuntime.SystemMetricsSource is not null)
        {
            return;
        }

        RPF.Presentation.PresentationRuntime.SystemMetricsSource = new PlatformMetricsSource(metrics, RPF.Presentation.PresentationRuntime.DesktopMetricsSource);
        metrics.MetricsChanged += static (_, _) => RPF.Presentation.PresentationRuntime.NotifySystemSettingsChanged();
    }

    /// <summary>Publishes the platform scale before constructing text services.</summary>
    /// <param name="backend">The native display services.</param>
    private static void PublishSystemPixelsPerDip(INativeWindowBackend backend)
    {
        var pixelsPerDip = DefaultPixelsPerDip;
        var status = backend.GetSystemScale(out var nativeScale);
        if (status == SystemScaleSuccess)
        {
            if (!double.IsFinite(nativeScale) || nativeScale <= 0)
            {
                throw new InvalidOperationException("The native system text scale was not finite and positive.");
            }

            pixelsPerDip = nativeScale;
        }
        else if (status != SystemScaleUnavailable)
        {
            throw new InvalidOperationException($"The native system text scale query failed with status {status}.");
        }

        AppContext.SetData(SystemPixelsPerDipKey, pixelsPerDip);
    }

    /// <summary>Provides rust presentation host factory behavior.</summary>
    /// <param name="backend">The native window services each host uses.</param>
    internal sealed class RustPresentationHostFactory(INativeWindowBackend backend) : IPresentationHostFactory, IHiddenWindowHostFactory, IPresentationEventLoop
    {
        /// <summary>Shares one GPU context between the windows of the thread that creates the first window.</summary>
        private readonly GpuRendering _gpu = new();

        /// <inheritdoc />
        public bool SupportsEventWait => backend is IPresentationEventLoop { SupportsEventWait: true };

        /// <inheritdoc />
        public void WaitForPresentationWork(int timeoutMilliseconds) => (backend as IPresentationEventLoop)?.WaitForPresentationWork(timeoutMilliseconds);

        /// <inheritdoc />
        public void SignalPresentationWork() => (backend as IPresentationEventLoop)?.SignalPresentationWork();

        /// <summary>Performs the create operation.</summary>
        /// <param name="window">The window value.</param>
        /// <returns>The operation result.</returns>
        public IWindowHost Create(Window window)
        {
            InputLanguageRegistration.EnsureRegistered(backend);
            return new PlatformWpfWindow(window, backend, null, _gpu);
        }

        /// <inheritdoc />
        public IWindowHost? CreateHidden(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            if (backend is not IHiddenNativeWindowBackend || PopupPresentationRuntime.TryGetPopupBounds(window, out _))
            {
                return null;
            }

            InputLanguageRegistration.EnsureRegistered(backend);
            var host = new PlatformWpfWindow(window, backend, null, _gpu);
            try
            {
                host.PrepareHidden(new System.Windows.Interop.WindowInteropHelper(window).Owner);
                return host;
            }
            catch
            {
                host.Dispose();
                throw;
            }
        }
    }
}
