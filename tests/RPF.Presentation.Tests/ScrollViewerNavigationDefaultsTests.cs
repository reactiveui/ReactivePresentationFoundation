// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the keyboard navigation defaults of a scroll viewer, which are the ones of WPF.</summary>
[NotInParallel]
public sealed class ScrollViewerNavigationDefaultsTests
{
    /// <summary>The size of the window of the scene.</summary>
    private const double WindowSize = 200;

    /// <summary>The size of a button of the scene.</summary>
    private const double ButtonSize = 20;

    /// <summary>Verifies a scroll viewer is no tab stop and navigates locally with the arrow keys by default.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ScrollViewerIsNoTabStopAndNavigatesLocally()
    {
        var viewer = new ScrollViewer();

        await Assert.That(viewer.IsTabStop).IsFalse();
        await Assert.That(KeyboardNavigation.GetIsTabStop(viewer)).IsFalse();
        await Assert.That(KeyboardNavigation.GetDirectionalNavigation(viewer)).IsEqualTo(KeyboardNavigationMode.Local);
        await Assert.That(new ContentControl().IsTabStop).IsTrue();
    }

    /// <summary>Verifies moving the focus to the first element of a scroll viewer reaches its content instead of the scroll viewer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task MovingTheFocusIntoAScrollViewerReachesItsContent()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var first = new Button { Width = ButtonSize, Height = ButtonSize };
            var panel = new StackPanel();
            _ = panel.Children.Add(first);
            _ = panel.Children.Add(new Button { Width = ButtonSize, Height = ButtonSize });
            var viewer = new ScrollViewer { Content = panel };
            var outside = new Button { Width = ButtonSize, Height = ButtonSize };
            var root = new StackPanel();
            _ = root.Children.Add(outside);
            _ = root.Children.Add(viewer);
            var window = new Window { Content = root, Width = WindowSize, Height = WindowSize };
            window.Show();
            var shown = factory.Hosts.Count;
            _ = outside.Focus();

            var moved = viewer.MoveFocus(new(FocusNavigationDirection.First));
            var reached = ReferenceEquals(Keyboard.FocusedElement, first);
            window.Close();
            return (shown, moved, reached);
        });

        await Assert.That(result).IsEqualTo((1, true, true));
    }
}
