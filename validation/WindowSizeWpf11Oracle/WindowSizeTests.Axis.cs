// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;

namespace WindowSizeWpf11Oracle;

/// <summary>Checks individual content-sized axes.</summary>
public partial class WindowSizeTests
{
    /// <summary>Checks content-sized width with an explicit outer height.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SizeToContentWidthPreservesExplicitHeight()
    {
        var window = new Window { SizeToContent = SizeToContent.Width, Height = InitialHeight, ShowInTaskbar = false, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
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
        await Assert.That(shown.OuterWidth).IsGreaterThan(shown.ClientWidth);
        await Assert.That(shown.OuterHeight).IsEqualTo(InitialHeight).Within(1);
        await Assert.That(shown.Height).IsEqualTo(InitialHeight).Within(1);
    }

    /// <summary>Checks content-sized height with an explicit outer width.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SizeToContentHeightPreservesExplicitWidth()
    {
        var window = new Window { SizeToContent = SizeToContent.Height, Width = InitialWidth, ShowInTaskbar = false, Content = new Border { Width = ContentWidth, Height = ContentHeight } };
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

        await Assert.That(shown.ClientHeight).IsEqualTo(ContentHeight).Within(1);
        await Assert.That(shown.OuterHeight).IsGreaterThan(shown.ClientHeight);
        await Assert.That(shown.OuterWidth).IsEqualTo(InitialWidth).Within(1);
        await Assert.That(shown.Width).IsEqualTo(InitialWidth).Within(1);
    }
}
