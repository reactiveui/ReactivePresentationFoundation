// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Reflection;

namespace RPF.Platform.Rust.Tests;

/// <summary>Checks layout conversion through the production host and real native geometry ABI.</summary>
[NotInParallel]
public sealed class NativeClientGeometryScaleTests
{
    /// <summary>The logical client width used to create and check the native window.</summary>
    private const double ClientWidth = 100.0;

    /// <summary>The logical client height used to create and check the native window.</summary>
    private const double ClientHeight = 50.0;

    /// <summary>The stale managed width that native geometry must replace.</summary>
    private const double StaleClientWidth = 17;

    /// <summary>The stale managed height that native geometry must replace.</summary>
    private const double StaleClientHeight = 19;

    /// <summary>The supported native geometry ABI version.</summary>
    private const uint GeometryVersion = 2;

    /// <summary>The size in bytes of the native geometry ABI packet.</summary>
    private const uint GeometryPacketSize = 80;

    /// <summary>Binds the host to a real native identity owned by the fixture.</summary>
    private static readonly FieldInfo HandleField = typeof(RustWpfWindow).GetField("_handle", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Initializes and observes the last accepted client scale.</summary>
    private static readonly FieldInfo ScaleField = typeof(RustWpfWindow).GetField("_scale", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Observes whether geometry exposes desktop coordinates.</summary>
    private static readonly FieldInfo ScreenGeometryField = typeof(RustWpfWindow).GetField("_hasScreenGeometry", BindingFlags.Instance | BindingFlags.NonPublic)!;

    /// <summary>Invokes the complete production refresh without rendering a frame.</summary>
    private static readonly Action<RustWpfWindow, NativeWindowState> Refresh = typeof(RustWpfWindow)
        .GetMethod("RefreshClientGeometry", BindingFlags.Instance | BindingFlags.NonPublic)!
        .CreateDelegate<Action<RustWpfWindow, NativeWindowState>>();

    /// <summary>Uses actual X11 geometry to replace a stale scale and resize the managed client.</summary>
    /// <returns>The asynchronous assertions, after all native work completes on its owner thread.</returns>
    [Test]
    public async Task NativeGeometryUpdatesClientLayout()
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_ISOLATED_X11_CAPTURE") != "1")
        {
            Skip.Test("This native geometry regression requires an isolated X11 display on Linux.");
            return;
        }

        var observed = SampleRealGeometry(closeBeforeRefresh: false, previousScale: 7);
        await Assert.That(observed.Status).IsEqualTo(0);
        await Assert.That(observed.HasScreenGeometry).IsTrue();
        await Assert.That(observed.Scale).IsEqualTo(observed.NativeScale);
        await Assert.That(observed.Width).IsEqualTo(observed.PixelWidth / observed.NativeScale);
        await Assert.That(observed.Height).IsEqualTo(observed.PixelHeight / observed.NativeScale);
    }

    /// <summary>A retired real native handle retains scale while still updating logical client size.</summary>
    /// <param name="previousScale">The last valid pixel scale.</param>
    /// <returns>The asynchronous assertions, after native cleanup.</returns>
    [Test]
    [Arguments(2.0)]
    [Arguments(3.0)]
    public async Task MissingNativeGeometryRetainsScaleForClientLayout(double previousScale)
    {
        if (!OperatingSystem.IsLinux() || Environment.GetEnvironmentVariable("RPF_ISOLATED_X11_CAPTURE") != "1")
        {
            Skip.Test("This native geometry regression requires an isolated X11 display on Linux.");
            return;
        }

        var observed = SampleRealGeometry(closeBeforeRefresh: true, previousScale);
        await Assert.That(observed.Status).IsEqualTo(-1);
        await Assert.That(observed.HasScreenGeometry).IsFalse();
        await Assert.That(observed.Scale).IsEqualTo(previousScale);
        await Assert.That(observed.Width).IsEqualTo(ClientWidth);
        await Assert.That(observed.Height).IsEqualTo(ClientHeight);
    }

    /// <summary>Local geometry changes scale without advertising desktop coordinates; unknown statuses retain scale.</summary>
    /// <param name="status">The native geometry result.</param>
    /// <param name="nativeScale">The returned scale.</param>
    /// <param name="previousScale">The previously accepted scale.</param>
    /// <param name="expectedScale">The required scale.</param>
    /// <param name="screenGeometry">Whether desktop coordinates are supported.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 2.0, 1.0, 2.0, true)]
    [Arguments(1, 2.0, 1.0, 2.0, false)]
    [Arguments(1, 3.0, 2.0, 3.0, false)]
    [Arguments(1, 1.0, 3.0, 1.0, false)]
    [Arguments(-4, 0.0, 2.0, 2.0, false)]
    [Arguments(-1, 0.0, 3.0, 3.0, false)]
    [Arguments(2, 9.0, 3.0, 3.0, false)]
    public async Task GeometryStatusControlsScaleAndCoordinateCapability(int status, double nativeScale, double previousScale, double expectedScale, bool screenGeometry)
    {
        var result = RustWpfWindow.ResolveClientScale(status, nativeScale, previousScale);
        await Assert.That(result.Scale).IsEqualTo(expectedScale);
        await Assert.That(result.HasScreenGeometry).IsEqualTo(screenGeometry);
    }

    /// <summary>Stable native dimensions do not force another managed layout pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StableClientGeometrySkipsLayout()
    {
        var window = new CountingWindow { Width = ClientWidth, Height = ClientHeight };

        var changed = RustWpfWindow.ApplyClientSize(window, new(ClientWidth, ClientHeight));

        await Assert.That(changed).IsFalse();
        await Assert.That(window.LayoutCount).IsEqualTo(0);
    }

    /// <summary>Changed native dimensions update managed layout once.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangedClientGeometryUpdatesLayoutOnce()
    {
        var window = new CountingWindow { Width = ClientWidth, Height = ClientHeight };

        var changed = RustWpfWindow.ApplyClientSize(window, new(ClientWidth + 1, ClientHeight));

        await Assert.That(changed).IsTrue();
        await Assert.That(window.LayoutCount).IsEqualTo(1);
        await Assert.That(window.Width).IsEqualTo(ClientWidth + 1);
    }

    /// <summary>Samples the real native geometry path and completes native ownership synchronously.</summary>
    /// <param name="closeBeforeRefresh">Whether to retire the native identity before refreshing geometry.</param>
    /// <param name="previousScale">The last valid managed scale.</param>
    /// <returns>The actual native status and resulting managed client geometry.</returns>
    private static (int Status, bool HasScreenGeometry, double Scale, double Width, double Height, uint PixelWidth, uint PixelHeight, double NativeScale)
        SampleRealGeometry(bool closeBeforeRefresh, double previousScale)
    {
        var title = "client geometry regression"u8.ToArray();
        var pixelWidth = checked((uint)(ClientWidth * previousScale));
        var pixelHeight = checked((uint)(ClientHeight * previousScale));
        var handle = NativeMethods.Create(title, checked((uint)title.Length), pixelWidth, pixelHeight);
        if (handle == 0)
        {
            throw new InvalidOperationException("The isolated X11 native window could not be created.");
        }

        var window = new Window { Width = StaleClientWidth, Height = StaleClientHeight };
        var host = new RustWpfWindow(window);
        var closed = false;
        try
        {
            // Poll and geometry use the actual native identity on the creating thread.
            if (NativeMethods.Poll(handle, out var state) != 0 || state.Open == 0)
            {
                throw new InvalidOperationException("The real native client could not be polled.");
            }

            HandleField.SetValue(host, handle);
            ScaleField.SetValue(host, previousScale);
            ScreenGeometryField.SetValue(host, true);
            if (closeBeforeRefresh)
            {
                if (NativeMethods.Close(handle) != 0)
                {
                    throw new InvalidOperationException("The native client could not be retired.");
                }

                closed = true;
            }

            var status = NativeMethods.GetGeometry(handle, GeometryVersion, GeometryPacketSize, out var geometry);
            Refresh(host, state);
            return (status, (bool)ScreenGeometryField.GetValue(host)!, (double)ScaleField.GetValue(host)!,
                window.Width, window.Height, state.Width, state.Height, geometry.Scale);
        }
        finally
        {
            // Native ownership remains here; disposal must not close the retired identity twice.
            HandleField.SetValue(host, 0UL);
            try
            {
                host.Dispose();
            }
            finally
            {
                if (!closed)
                {
                    _ = NativeMethods.Close(handle);
                }
            }
        }
    }

    /// <summary>Counts explicit client-layout updates.</summary>
    private sealed class CountingWindow : Window
    {
        /// <summary>Gets the number of requested layout passes.</summary>
        internal int LayoutCount { get; private set; }

        /// <inheritdoc/>
        public override void UpdateLayout() => LayoutCount++;
    }
}
