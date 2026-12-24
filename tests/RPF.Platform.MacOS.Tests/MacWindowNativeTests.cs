// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Exercises window configuration and keyboard sources without posting input.</summary>
[NotInParallel]
public sealed class MacWindowNativeTests
{
    /// <summary>Checks attachment and clipping of an actual layer-backed AppKit child view.</summary>
    /// <returns>The native assertions.</returns>
    [Test]
    public async Task ChildViewMaskUsesLocalCoordinatesAndClears()
    {
        const int Left = 12;
        const int Top = 8;
        const int Width = 80;
        const int Height = 40;
        const int Scale = 2;
        var result = await AppKitThread.RunAsync(static () =>
        {
            using var parent = MacWindow.Create("Clip owner", Width, Height, show: false);
            var content = parent.CocoaWindow.ContentView!;
            using var child = new NSView();
            var children = new MacChildViews();
            nint handle = child.Handle;
            var attached = children.Attach(content, handle);
            children.SetBounds(handle, content, Scale, 0, 0, Width * Scale, Height * Scale);
            children.SetClip(handle, Scale, Left, Top, Width, Height);
            var mask = child.Layer?.Mask as CoreAnimation.CAShapeLayer;
            var rect = mask?.Path?.BoundingBox ?? default;
            var bounds = ((double)rect.X, (double)rect.Y, (double)rect.Width, (double)rect.Height);
            children.ClearClip(handle);
            var cleared = child.Layer?.Mask is null;
            children.Detach(handle);
            children.Forget(handle);
            return (attached, bounds, cleared, Detached: child.Superview is null, Known: children.IsChild(handle));
        });

        const double MaskLeft = 6;
        const double MaskBottom = 16;
        const double MaskWidth = 40;
        const double MaskHeight = 20;
        var expected = (MaskLeft, MaskBottom, MaskWidth, MaskHeight);
        await Assert.That(result.attached).IsEqualTo(NativeChildAttachResult.Attached);
        await Assert.That(result.bounds).IsEqualTo(expected);
        await Assert.That(result.cleared).IsTrue();
        await Assert.That(result.Detached).IsTrue();
        await Assert.That(result.Known).IsFalse();
    }

    /// <summary>Changing a hidden window's style preserves its client size.</summary>
    /// <returns>The native assertions.</returns>
    [Test]
    public async Task ChangingChromePreservesClientSize()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            const int Width = 400;
            const int Height = 300;
            using var window = MacWindow.Create("Chrome", Width, Height, show: false);
            var native = window.CocoaWindow;
            var before = native.ContentView!.Frame.Size;
            var original = native.StyleMask;
            window.SetChrome(new(WindowStyle.None, ResizeMode.NoResize, false, false));
            var borderless = native.StyleMask;
            var resized = native.ContentView.Frame.Size;
            window.SetChrome(new(WindowStyle.SingleBorderWindow, ResizeMode.CanResize, true, false));
            return (before, original, borderless, resized, Restored: native.StyleMask, Final: native.ContentView.Frame.Size);
        });

        const NSWindowStyle Flags = NSWindowStyle.Titled | NSWindowStyle.Resizable;
        await Assert.That(result.original & Flags).IsEqualTo(Flags);
        await Assert.That(result.borderless & Flags).IsEqualTo(NSWindowStyle.Borderless);
        await Assert.That(result.resized).IsEqualTo(result.before);
        await Assert.That(result.Restored).IsEqualTo(result.original);
        await Assert.That(result.Final).IsEqualTo(result.before);
    }

    /// <summary>Default coordinates must not detach a child source from its native parent.</summary>
    /// <param name="x">The requested horizontal offset.</param>
    /// <param name="y">The requested vertical offset.</param>
    /// <returns>The native assertions.</returns>
    [Test]
    [Arguments(NativeHwndSourceCreation.UseDefault, NativeHwndSourceCreation.UseDefault)]
    [Arguments(NativeHwndSourceCreation.UseDefault, 8)]
    [Arguments(12, NativeHwndSourceCreation.UseDefault)]
    [Arguments(12, 8)]
    public async Task ChildSourceRetainsParentWithDefaultCoordinates(int x, int y)
    {
        var result = await AppKitThread.RunAsync(() =>
        {
            const int Width = 160;
            const int Height = 80;
            using var parent = MacWindow.Create("Source owner", Width, Height, show: false);
            var request = new NativeHwndSourceCreation(0, NativeHwndSourceCreation.ChildStyle, 0, x, y, Width, Height, "Child", parent.NativeHandle.ToInt64(), false, false);
            using var child = MacWindow.CreateSource(request);
            return (Attached: parent.CocoaWindow.Equals(child.CocoaWindow.ParentWindow), Style: child.CocoaWindow.StyleMask);
        });

        await Assert.That(result.Attached).IsTrue();
        const NSWindowStyle Chrome = NSWindowStyle.Titled | NSWindowStyle.Resizable;
        await Assert.That(result.Style & Chrome).IsEqualTo(NSWindowStyle.Borderless);
    }

    /// <summary>Reading keyboard sources under observation leaves the selected input language intact.</summary>
    /// <returns>The native assertions.</returns>
    [Test]
    public async Task KeyboardSourcesAreDistinctAndPreserveSelection()
    {
        var result = await AppKitThread.RunAsync(static () =>
        {
            var source = new MacInputLanguageSource();
            var before = MacInputLanguageSource.GetCurrent();
            EventHandler onChange = static (_, _) => { };

            source.Changed += onChange;
            try
            {
                var languages = MacInputLanguageSource.GetList();
                return (before, After: MacInputLanguageSource.GetCurrent(), languages.Count, Unique: new HashSet<System.Globalization.CultureInfo>(languages).Count);
            }
            finally
            {
                source.Changed -= onChange;
            }
        });
        await Assert.That(result.Count).IsGreaterThan(0);
        await Assert.That(result.Count).IsEqualTo(result.Unique);
        await Assert.That(result.After).IsEqualTo(result.before);
    }
}
