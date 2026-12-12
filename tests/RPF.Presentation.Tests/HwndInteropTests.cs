// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the window interop types that have no native window on this platform.</summary>
public sealed class HwndInteropTests
{
    /// <summary>The element width used for size-to-content.</summary>
    private const double ElementWidth = 30;

    /// <summary>The element height used for size-to-content.</summary>
    private const double ElementHeight = 40;

    /// <summary>The resolution of the image.</summary>
    private const double Dpi = 96;

    /// <summary>A value outside every enumeration used here.</summary>
    private const int InvalidValue = 99;

    /// <summary>A non-zero window handle.</summary>
    private const int SomeHandle = 8;

    /// <summary>A source owns a handle that locates it until it is disposed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HwndSourceIsFoundByHandleUntilDisposed()
    {
        var source = new HwndSource(new HwndSourceParameters("test"));
        var disposedCount = 0;
        source.Disposed += (_, _) => disposedCount++;
        await Assert.That(source.Handle).IsNotEqualTo(IntPtr.Zero);
        await Assert.That(HwndSource.FromHwnd(source.Handle)).IsSameReferenceAs(source);
        source.Dispose();
        source.Dispose();
        await Assert.That(source.IsDisposed).IsTrue();
        await Assert.That(disposedCount).IsEqualTo(1);
        await Assert.That(HwndSource.FromHwnd(source.Handle)).IsNull();
        await Assert.That(source.CompositionTarget).IsNotNull();
    }

    /// <summary>The root visual is shared with the composition target and size-to-content is validated.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HwndSourceTracksRootVisualAndSizeToContent()
    {
        using var source = new HwndSource(0, 0, 0, 0, 0, 1, 1, "root", IntPtr.Zero);
        var border = new Border { Width = ElementWidth, Height = ElementHeight };
        AutoResizedEventArgs? resized = null;
        source.AutoResized += (_, e) => resized = e;
        source.RootVisual = border;
        await Assert.That(source.CompositionTarget.RootVisual).IsSameReferenceAs(border);
        await Assert.That(resized).IsNull();
        source.SizeToContent = SizeToContent.WidthAndHeight;
        await Assert.That(resized).IsNotNull();
        await Assert.That(resized!.Size.Width).IsEqualTo(ElementWidth);
        await Assert.That(resized.Size.Height).IsEqualTo(ElementHeight);
        await Assert.That(() => source.SizeToContent = (SizeToContent)InvalidValue).Throws<InvalidEnumArgumentException>();
    }

    /// <summary>A disposed source rejects new hooks and a null hook is rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HwndSourceHooksAreValidated()
    {
        var source = new HwndSource(new HwndSourceParameters("hooks"));
        HwndSourceHook hook = static (IntPtr window, int message, IntPtr first, IntPtr second, ref bool handled) => IntPtr.Zero;
        source.AddHook(hook);
        source.RemoveHook(hook);
        await Assert.That(() => source.AddHook(null!)).Throws<ArgumentNullException>();
        source.Dispose();
        await Assert.That(() => source.AddHook(hook)).Throws<ObjectDisposedException>();
        await Assert.That(static () => HwndSource.FromHwnd(IntPtr.Zero)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>The target holds its render settings and rejects use after disposal.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HwndTargetHoldsSettingsUntilDisposed()
    {
        var target = new HwndTarget(new IntPtr(SomeHandle));
        await Assert.That(target.RenderMode).IsEqualTo(RenderMode.Default);
        target.RenderMode = RenderMode.SoftwareOnly;
        target.BackgroundColor = Colors.Red;
        await Assert.That(target.RenderMode).IsEqualTo(RenderMode.SoftwareOnly);
        await Assert.That(target.BackgroundColor).IsEqualTo(Colors.Red);
        await Assert.That(() => target.RenderMode = (RenderMode)InvalidValue).Throws<InvalidEnumArgumentException>();
        target.Dispose();
        await Assert.That(() => target.BackgroundColor).Throws<ObjectDisposedException>();
        await Assert.That(static () => new HwndTarget(IntPtr.Zero)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>The image is empty, lockable, and cannot be frozen.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [ExcludeOn(TUnit.Core.Enums.OS.Windows)]
    public async Task D3DImageLocksAndRejectsNativeSurfaces()
    {
        var image = new D3DImage(Dpi, Dpi);
        await Assert.That(image.IsFrontBufferAvailable).IsTrue();
        await Assert.That(image.PixelWidth).IsEqualTo(0);
        await Assert.That(image.CanFreeze).IsFalse();
        await Assert.That(() => image.Unlock()).Throws<InvalidOperationException>();
        await Assert.That(() => image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, IntPtr.Zero)).Throws<InvalidOperationException>();
        image.Lock();
        image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, IntPtr.Zero);
        await Assert.That(() => image.SetBackBuffer(D3DResourceType.IDirect3DSurface9, new(1))).Throws<PlatformNotSupportedException>();
        await Assert.That(() => image.AddDirtyRect(new(0, 0, 1, 1))).Throws<InvalidOperationException>();
        image.Unlock();
        await Assert.That(image.Clone()).IsNotNull();
        await Assert.That(static () => new D3DImage(-1, Dpi)).Throws<ArgumentOutOfRangeException>();
    }
}
