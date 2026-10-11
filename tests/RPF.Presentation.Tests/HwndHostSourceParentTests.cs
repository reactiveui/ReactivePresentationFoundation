// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that an <see cref="HwndHost"/> in the content of an <see cref="HwndSource"/> that has a window of its own builds its child window in that window.</summary>
[NotInParallel]
public sealed class HwndHostSourceParentTests
{
    /// <summary>The handle of the window of the source.</summary>
    private const int SourceHandle = 0x6161;

    /// <summary>The size of the window of the source in device pixels.</summary>
    private const int SourceSize = 200;

    /// <summary>The size of the hosted element.</summary>
    private const double HostSize = 40;

    /// <summary>Verifies that the window of the source is the parent of the hosted window, which is attached to it, placed in it and destroyed with the host.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TheWindowOfTheSourceIsTheParentOfTheHostedWindow()
    {
        var result = await HwndHostFixtures.OnUiThread(static () =>
        {
            ChildSourceFactory factory = new(true);
            HwndSourceRuntime.WindowFactory = factory;
            try
            {
                using HwndSource source = new(new HwndSourceParameters("source", SourceSize, SourceSize));
                FakeHwndHost host = new() { Width = HostSize, Height = HostSize };
                Canvas canvas = new() { Width = SourceSize, Height = SourceSize };
                _ = canvas.Children.Add(host);
                source.RootVisual = canvas;
                canvas.UpdateLayout();
                host.InvalidateMeasure();
                canvas.UpdateLayout();
                var handle = host.Handle;
                var parents = host.BuiltFor.ToArray();
                host.Dispose();
                var calls = string.Join(" ", factory.Window!.Calls);
                var destroyed = host.Destroyed.ToArray();
                return (calls, handle, parents, destroyed);
            }
            finally
            {
                HwndSourceRuntime.WindowFactory = null;
            }
        });

        await Assert.That(result.parents).IsEquivalentTo([(nint)SourceHandle]);
        await Assert.That(result.handle).IsEqualTo((nint)FakeHwndHost.ChildHandle);
        await Assert.That(result.calls).Contains($"attach:{FakeHwndHost.ChildHandle}:{SourceHandle}");
        await Assert.That(result.calls).Contains($"bounds:0,0,{(int)HostSize},{(int)HostSize}");
        await Assert.That(result.calls).Contains("visible:True");
        await Assert.That(result.calls).Contains($"detach:{FakeHwndHost.ChildHandle}");
        await Assert.That(result.destroyed).IsEquivalentTo([(nint)FakeHwndHost.ChildHandle]);
    }

    /// <summary>Verifies that a source whose window cannot carry child windows builds no hosted window.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ASourceWindowWithoutChildWindowSupportBuildsNothing()
    {
        var result = await HwndHostFixtures.OnUiThread(static () =>
        {
            HwndSourceRuntime.WindowFactory = new ChildSourceFactory(false);
            try
            {
                using HwndSource source = new(new HwndSourceParameters("source", SourceSize, SourceSize));
                FakeHwndHost host = new() { Width = HostSize, Height = HostSize };
                Canvas canvas = new() { Width = SourceSize, Height = SourceSize };
                _ = canvas.Children.Add(host);
                source.RootVisual = canvas;
                canvas.UpdateLayout();
                return (host.Handle, host.BuiltFor.Count);
            }
            finally
            {
                HwndSourceRuntime.WindowFactory = null;
            }
        });

        await Assert.That(result.Handle).IsEqualTo(IntPtr.Zero);
        await Assert.That(result.Count).IsEqualTo(0);
    }

    /// <summary>Creates fake source windows that carry child windows or not.</summary>
    /// <param name="supportsChildren">Whether the windows carry child windows.</param>
    private sealed class ChildSourceFactory(bool supportsChildren) : IHwndSourceWindowFactory
    {
        /// <summary>Gets the last window that was created.</summary>
        internal ChildSourceWindow? Window { get; private set; }

        /// <inheritdoc/>
        public IHwndSourceWindow? Create(HwndSourceParameters parameters, IHwndSourceWindowClient client)
        {
            Window = new(supportsChildren);
            return Window;
        }
    }

    /// <summary>A native source window that records what a hosted element asks of it.</summary>
    /// <param name="supportsChildren">Whether the window carries child windows.</param>
    private sealed class ChildSourceWindow(bool supportsChildren) : IHwndSourceWindow, INativeChildWindowHost
    {
        /// <inheritdoc/>
        nint IHwndSourceWindow.Handle => SourceHandle;

        /// <inheritdoc/>
        public bool SupportsWindowMessages => true;

        /// <inheritdoc/>
        public double DpiScaleX => 1;

        /// <inheritdoc/>
        public double DpiScaleY => 1;

        /// <inheritdoc/>
        public int ClientWidth => SourceSize;

        /// <inheritdoc/>
        public int ClientHeight => SourceSize;

        /// <inheritdoc/>
        bool INativeChildWindowHost.SupportsNativeChildWindows => supportsChildren;

        /// <inheritdoc/>
        IntPtr INativeChildWindowHost.ChildParentHandle => SourceHandle;

        /// <summary>Gets the calls in the order they were made, as text.</summary>
        internal List<string> Calls { get; } = [];

        /// <inheritdoc/>
        public void Invalidate()
        {
        }

        /// <inheritdoc/>
        public void Pump()
        {
        }

        /// <inheritdoc/>
        public void Resize(int pixelWidth, int pixelHeight, bool isClientSize)
        {
        }

        /// <inheritdoc/>
        public void SetSoftwareOnly(bool softwareOnly)
        {
        }

        /// <inheritdoc/>
        public void SetBackgroundColor(Color color)
        {
        }

        /// <inheritdoc/>
        public void Dispose()
        {
        }

        /// <inheritdoc/>
        NativeChildAttachResult INativeChildWindowHost.AttachChildWindow(IntPtr child, HwndSourceHook? messageHook)
        {
            Calls.Add($"attach:{child}:{SourceHandle}");
            return NativeChildAttachResult.Attached;
        }

        /// <inheritdoc/>
        void INativeChildWindowHost.DetachChildWindow(IntPtr child) => Calls.Add($"detach:{child}");

        /// <inheritdoc/>
        bool INativeChildWindowHost.IsChildWindow(IntPtr child) => child != 0;

        /// <inheritdoc/>
        bool INativeChildWindowHost.TryGetChildSize(IntPtr child, out int width, out int height)
        {
            width = SourceSize;
            height = SourceSize;
            return true;
        }

        /// <inheritdoc/>
        void INativeChildWindowHost.SetChildBounds(IntPtr child, int x, int y, int width, int height) => Calls.Add($"bounds:{x},{y},{width},{height}");

        /// <inheritdoc/>
        void INativeChildWindowHost.SetChildClip(IntPtr child, int x, int y, int width, int height) => Calls.Add($"clip:{x},{y},{width},{height}");

        /// <inheritdoc/>
        void INativeChildWindowHost.ClearChildClip(IntPtr child) => Calls.Add("clip:none");

        /// <inheritdoc/>
        void INativeChildWindowHost.SetChildVisible(IntPtr child, bool visible) => Calls.Add($"visible:{visible}");

        /// <inheritdoc/>
        void INativeChildWindowHost.SetChildEnabled(IntPtr child, bool enabled) => Calls.Add($"enabled:{enabled}");

        /// <inheritdoc/>
        bool INativeChildWindowHost.FocusChild(IntPtr child) => false;

        /// <inheritdoc/>
        bool INativeChildWindowHost.ChildHasFocus(IntPtr child) => false;
    }
}
