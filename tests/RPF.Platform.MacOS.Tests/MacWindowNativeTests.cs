// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using AppKit;

namespace RPF.Platform.MacOS.Tests;

/// <summary>Exercises window configuration and keyboard sources without posting input.</summary>
[NotInParallel]
public sealed class MacWindowNativeTests
{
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
