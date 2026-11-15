// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies keyboard focus inside an open popup counts as focus within the popup and the elements above it, as in WPF.</summary>
[NotInParallel]
public sealed class PopupKeyboardFocusWithinTests
{
    /// <summary>Verifies the popup, its panel and its window report focus within while an element of the popup has the focus.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FocusInsideAPopupIsFocusWithinItsOwner()
    {
        var result = await PopupTests.OnUiThread(static unusedFactory =>
        {
            TextServices.Measurer ??= new BrowserTestTextMeasurer();
            var inner = new Button { Content = "Inside" };
            var outer = new Button { Content = "Outside" };
            var popup = new Popup { Child = inner };
            var host = new StackPanel();
            _ = host.Children.Add(popup);
            var panel = new StackPanel();
            _ = panel.Children.Add(outer);
            _ = panel.Children.Add(host);
            var owner = new Window { Content = panel };
            owner.Show();
            popup.IsOpen = true;
            var focusedInner = inner.Focus();
            var inside = (inner.IsKeyboardFocusWithin, popup.IsKeyboardFocusWithin, host.IsKeyboardFocusWithin, panel.IsKeyboardFocusWithin, outer.IsKeyboardFocusWithin);
            var focusedOuter = outer.Focus();
            var outside = (inner.IsKeyboardFocusWithin, popup.IsKeyboardFocusWithin, host.IsKeyboardFocusWithin, panel.IsKeyboardFocusWithin, outer.IsKeyboardFocusWithin);
            owner.Close();
            return (focusedInner, inside, focusedOuter, outside);
        });

        await Assert.That(result.focusedInner).IsTrue();
        await Assert.That(result.inside).IsEqualTo((true, true, true, true, false));
        await Assert.That(result.focusedOuter).IsTrue();
        await Assert.That(result.outside).IsEqualTo((false, false, false, true, true));
    }
}
