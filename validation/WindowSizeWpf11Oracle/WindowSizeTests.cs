// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace WindowSizeWpf11Oracle;

/// <summary>Checks WPF window dimensions against their Win32 rectangles.</summary>
[NotInParallel]
[TUnit.Core.Executors.STAThreadExecutor]
public partial class WindowSizeTests
{
    /// <summary>The initial requested width.</summary>
    private const double InitialWidth = 720;

    /// <summary>The initial requested height.</summary>
    private const double InitialHeight = 780;

    /// <summary>The updated width.</summary>
    private const double ChangedWidth = 600;

    /// <summary>The width of the test content.</summary>
    private const double ContentWidth = 300;

    /// <summary>The height of the test content.</summary>
    private const double ContentHeight = 200;

    /// <summary>The DPI of device-independent pixels.</summary>
    private const double DefaultDpi = 96;

    /// <summary>The major version of the genuine WPF runtime.</summary>
    private const int RuntimeMajorVersion = 11;

    /// <summary>The minimum width used by the constraint test.</summary>
    private const double MinimumWidth = 500;

    /// <summary>The maximum height used by the constraint test.</summary>
    private const double MaximumHeight = 500;

    /// <summary>Confirms the fixture uses WPF 11 on an STA thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UsesGenuineWpf11Runtime()
    {
        var location = typeof(Window).Assembly.Location;
        var version = Environment.Version;
        var apartment = Thread.CurrentThread.GetApartmentState();
        await Assert.That(location).Contains("Microsoft.WindowsDesktop.App");
        await Assert.That(version.Major).IsEqualTo(RuntimeMajorVersion);
        await Assert.That(version.Minor).IsEqualTo(0);
        await Assert.That(version.Build).IsEqualTo(0);
        await Assert.That(apartment).IsEqualTo(ApartmentState.STA);
    }

    /// <summary>Checks explicit outer dimensions before a prepared window is shown.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnsureHandleUsesExplicitOuterDimensions()
    {
        var window = new Window { Width = InitialWidth, Height = InitialHeight, ShowInTaskbar = false };
        Observation prepared;
        try
        {
            var helper = new WindowInteropHelper(window);
            var handle = helper.EnsureHandle();
            prepared = Observe(window, handle);
        }
        finally
        {
            window.Close();
        }

        await Assert.That(prepared.OuterWidth).IsEqualTo(InitialWidth).Within(1);
        await Assert.That(prepared.OuterHeight).IsEqualTo(InitialHeight).Within(1);
        await Assert.That(prepared.Width).IsEqualTo(InitialWidth).Within(1);
        await Assert.That(prepared.Height).IsEqualTo(InitialHeight).Within(1);
    }

    /// <summary>Checks the outer bounds of an explicitly sized window.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitDimensionsUseOuterBounds()
    {
        var window = new Window { Width = InitialWidth, Height = InitialHeight, ShowInTaskbar = false };
        Observation shown;
        try
        {
            var helper = new WindowInteropHelper(window);
            _ = helper.EnsureHandle();
            window.Show();
            shown = Observe(window, helper.Handle);
        }
        finally
        {
            window.Close();
        }

        await Assert.That(shown.OuterWidth).IsEqualTo(InitialWidth).Within(1);
        await Assert.That(shown.OuterHeight).IsEqualTo(InitialHeight).Within(1);
        await Assert.That(shown.Width).IsEqualTo(InitialWidth).Within(1);
        await Assert.That(shown.Height).IsEqualTo(InitialHeight).Within(1);
        await Assert.That(shown.ClientWidth).IsLessThan(shown.OuterWidth);
        await Assert.That(shown.ClientHeight).IsLessThan(shown.OuterHeight);
    }

    /// <summary>Checks the direct show path without preparing a handle first.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectShowUsesExplicitOuterDimensions()
    {
        var window = new Window { Width = InitialWidth, Height = InitialHeight, ShowInTaskbar = false };
        Observation shown;
        try
        {
            window.Show();
            shown = Observe(window, new WindowInteropHelper(window).Handle);
        }
        finally
        {
            window.Close();
        }

        await Assert.That(shown.OuterWidth).IsEqualTo(InitialWidth).Within(1);
        await Assert.That(shown.OuterHeight).IsEqualTo(InitialHeight).Within(1);
        await Assert.That(shown.Width).IsEqualTo(InitialWidth).Within(1);
        await Assert.That(shown.Height).IsEqualTo(InitialHeight).Within(1);
    }

    /// <summary>Checks an explicitly requested width when height is unset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectShowKeepsAnExplicitWidthWithUnsetHeight()
    {
        var window = new Window { Width = InitialWidth, ShowInTaskbar = false };
        Observation shown;
        try
        {
            window.Show();
            shown = Observe(window, new WindowInteropHelper(window).Handle);
        }
        finally
        {
            window.Close();
        }

        await Assert.That(shown.OuterWidth).IsEqualTo(InitialWidth).Within(1);
        await Assert.That(shown.OuterHeight).IsGreaterThan(0);
        await Assert.That(shown.Width).IsEqualTo(InitialWidth).Within(1);
    }

    /// <summary>Checks an explicitly requested height when width is unset.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectShowKeepsAnExplicitHeightWithUnsetWidth()
    {
        var window = new Window { Height = InitialHeight, ShowInTaskbar = false };
        Observation shown;
        try
        {
            window.Show();
            shown = Observe(window, new WindowInteropHelper(window).Handle);
        }
        finally
        {
            window.Close();
        }

        await Assert.That(shown.OuterWidth).IsGreaterThan(0);
        await Assert.That(shown.OuterHeight).IsEqualTo(InitialHeight).Within(1);
        await Assert.That(shown.Height).IsEqualTo(InitialHeight).Within(1);
    }

    /// <summary>Checks that minimum and maximum constraints apply to the outer bounds.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectShowClampsOuterDimensionsToConstraints()
    {
        var window = new Window { Width = ContentWidth, Height = InitialHeight, MinWidth = MinimumWidth, MaxHeight = MaximumHeight, ShowInTaskbar = false };
        Observation shown;
        try
        {
            window.Show();
            shown = Observe(window, new WindowInteropHelper(window).Handle);
        }
        finally
        {
            window.Close();
        }

        await Assert.That(shown.OuterWidth).IsEqualTo(MinimumWidth).Within(1);
        await Assert.That(shown.OuterHeight).IsEqualTo(MaximumHeight).Within(1);
    }

    /// <summary>Checks a width change on a shown window.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SettingOneDimensionResizesOuterWindow()
    {
        var window = new Window { Width = InitialWidth, Height = InitialHeight, ShowInTaskbar = false };
        Observation resized;
        try
        {
            window.Show();
            var handle = new WindowInteropHelper(window).Handle;
            window.Width = ChangedWidth;
            resized = Observe(window, handle);
        }
        finally
        {
            window.Close();
        }

        await Assert.That(resized.OuterWidth).IsEqualTo(ChangedWidth).Within(1);
        await Assert.That(resized.OuterHeight).IsEqualTo(InitialHeight).Within(1);
        await Assert.That(resized.Width).IsEqualTo(ChangedWidth).Within(1);
        await Assert.That(resized.Height).IsEqualTo(InitialHeight).Within(1);
    }

    /// <summary>Checks client and outer dimensions when sizing to content.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SizeToContentUsesClientContentPlusFrame()
    {
        var window = new Window { SizeToContent = SizeToContent.WidthAndHeight, ShowInTaskbar = false, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
        Observation shown;
        try
        {
            window.Show();
            shown = Observe(window, new WindowInteropHelper(window).Handle);
        }
        finally
        {
            window.Close();
        }

        await Assert.That(shown.ClientWidth).IsEqualTo(ContentWidth).Within(1);
        await Assert.That(shown.ClientHeight).IsEqualTo(ContentHeight).Within(1);
        await Assert.That(shown.OuterWidth).IsGreaterThan(shown.ClientWidth);
        await Assert.That(shown.OuterHeight).IsGreaterThan(shown.ClientHeight);
        await Assert.That(shown.Width).IsEqualTo(shown.OuterWidth).Within(1);
        await Assert.That(shown.Height).IsEqualTo(shown.OuterHeight).Within(1);
    }

    /// <summary>Checks that a content-sized minimum applies to the outer width.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SizeToContentMinimumConstrainsOuterWidth()
    {
        var window = new Window { SizeToContent = SizeToContent.WidthAndHeight, MinWidth = MinimumWidth, ShowInTaskbar = false, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
        Observation shown;
        try
        {
            window.Show();
            shown = Observe(window, new WindowInteropHelper(window).Handle);
        }
        finally
        {
            window.Close();
        }

        await Assert.That(shown.OuterWidth).IsEqualTo(MinimumWidth).Within(1);
        await Assert.That(shown.ClientWidth).IsLessThan(shown.OuterWidth);
        await Assert.That(shown.Width).IsEqualTo(shown.OuterWidth).Within(1);
    }

    /// <summary>Reads the managed dimensions and native rectangles.</summary>
    /// <param name="window">The window to inspect.</param>
    /// <param name="handle">The native handle.</param>
    /// <returns>The dimensions in device-independent units.</returns>
    private static Observation Observe(Window window, nint handle)
    {
        if (NativeMethods.GetWindowRect(handle, out var outer) == 0 || NativeMethods.GetClientRect(handle, out var client) == 0)
        {
            throw new System.ComponentModel.Win32Exception();
        }

        var scale = NativeMethods.GetDpiForWindow(handle) / DefaultDpi;
        return new(window.Width, window.Height, (outer.Right - outer.Left) / scale, (outer.Bottom - outer.Top) / scale, (client.Right - client.Left) / scale, (client.Bottom - client.Top) / scale);
    }

    /// <summary>Contains observed dimensions in device-independent units.</summary>
    /// <param name="Width">The managed width.</param>
    /// <param name="Height">The managed height.</param>
    /// <param name="OuterWidth">The native outer width.</param>
    /// <param name="OuterHeight">The native outer height.</param>
    /// <param name="ClientWidth">The native client width.</param>
    /// <param name="ClientHeight">The native client height.</param>
    private readonly record struct Observation(double Width, double Height, double OuterWidth, double OuterHeight, double ClientWidth, double ClientHeight);

    /// <summary>Contains a native rectangle.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        /// <summary>Gets or sets the left edge.</summary>
        public int Left { get; set; }

        /// <summary>Gets or sets the top edge.</summary>
        public int Top { get; set; }

        /// <summary>Gets or sets the right edge.</summary>
        public int Right { get; set; }

        /// <summary>Gets or sets the bottom edge.</summary>
        public int Bottom { get; set; }
    }

    /// <summary>Imports Win32 window geometry functions.</summary>
    private static partial class NativeMethods
    {
        /// <summary>Reads outer bounds.</summary>
        /// <param name="handle">The window handle.</param>
        /// <param name="rect">The bounds.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int GetWindowRect(nint handle, out NativeRect rect);

        /// <summary>Reads client bounds.</summary>
        /// <param name="handle">The window handle.</param>
        /// <param name="rect">The bounds.</param>
        /// <returns>Nonzero on success.</returns>
        [LibraryImport("user32.dll", SetLastError = true)]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial int GetClientRect(nint handle, out NativeRect rect);

        /// <summary>Reads the window DPI.</summary>
        /// <param name="handle">The window handle.</param>
        /// <returns>The DPI.</returns>
        [LibraryImport("user32.dll")]
        [DefaultDllImportSearchPaths(DllImportSearchPath.SafeDirectories)]
        internal static partial uint GetDpiForWindow(nint handle);
    }
}
