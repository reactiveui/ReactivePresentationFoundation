// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the style a menu gives the scroll viewer around its items is found as a theme resource and scrolls with two buttons.</summary>
public sealed class MenuScrollViewerStyleTests
{
    /// <summary>The width the viewer is laid out in.</summary>
    private const double ViewportWidth = 200;

    /// <summary>The height the viewer is laid out in.</summary>
    private const double ViewportHeight = 100;

    /// <summary>The height of the content.</summary>
    private const double ContentHeight = 400;

    /// <summary>The number of scroll buttons.</summary>
    private const int Buttons = 2;

    /// <summary>Gets the key of the style.</summary>
    private static ComponentResourceKey Key => new(typeof(FrameworkElement), "MenuScrollViewer");

    /// <summary>Verifies the key finds the style from any element, and a resource of the tree with the same key replaces it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StyleIsAThemeResource()
    {
        var found = new Border().TryFindResource(Key) as Style;
        var again = new Border().TryFindResource(Key);
        var own = new Style(typeof(ScrollViewer));
        var overriding = new Border();
        overriding.Resources[Key] = own;
        var replaced = overriding.TryFindResource(Key);

        await Assert.That(found).IsNotNull();
        await Assert.That(found!.TargetType).IsEqualTo(typeof(ScrollViewer));
        await Assert.That(again).IsSameReferenceAs(found);
        await Assert.That(replaced).IsSameReferenceAs(own);
    }

    /// <summary>Verifies the style hides the scroll bars and shows the button toward the end there is something to scroll to.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ButtonsShowWhereThereIsSomethingToScrollTo()
    {
        var viewer = new ScrollViewer { Content = new Border { Width = ViewportWidth, Height = ContentHeight } };
        viewer.SetResourceReference(FrameworkElement.StyleProperty, Key);
        Layout(viewer);
        List<RepeatButton> buttons = [];
        Collect(viewer, buttons);
        var policies = (viewer.HorizontalScrollBarVisibility, viewer.VerticalScrollBarVisibility, viewer.Template is not null, buttons.Count);
        var atTop = buttons.Count == Buttons ? (buttons[0].Visibility, buttons[1].Visibility) : default;

        viewer.ScrollToBottom();
        Layout(viewer);
        var atBottom = buttons.Count == Buttons ? (buttons[0].Visibility, buttons[1].Visibility) : default;
        var bottom = viewer.VerticalOffset;
        ((RoutedCommand)buttons[0].Command!).Execute(null, buttons[0].CommandTarget);
        viewer.UpdateLayout();
        var afterLineUp = viewer.VerticalOffset;

        await Assert.That(policies).IsEqualTo((ScrollBarVisibility.Hidden, ScrollBarVisibility.Auto, true, Buttons));
        await Assert.That(atTop).IsEqualTo((Visibility.Collapsed, Visibility.Visible));
        await Assert.That(atBottom).IsEqualTo((Visibility.Visible, Visibility.Collapsed));
        await Assert.That(afterLineUp).IsLessThan(bottom);
    }

    /// <summary>Verifies a viewer whose content fits shows no button.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NoButtonWhenTheContentFits()
    {
        var viewer = new ScrollViewer { Content = new Border { Width = ViewportWidth, Height = ViewportHeight / Buttons } };
        viewer.SetResourceReference(FrameworkElement.StyleProperty, Key);
        Layout(viewer);
        List<RepeatButton> buttons = [];
        Collect(viewer, buttons);
        var visibilities = buttons.Count == Buttons ? (buttons[0].Visibility, buttons[1].Visibility) : default;

        await Assert.That(visibilities).IsEqualTo((Visibility.Collapsed, Visibility.Collapsed));
        await Assert.That(viewer.DesiredSize.Height).IsEqualTo(ViewportHeight / Buttons);
    }

    /// <summary>Collects the repeat buttons below a visual, in tree order.</summary>
    /// <param name="visual">The visual.</param>
    /// <param name="buttons">The buttons found.</param>
    private static void Collect(DependencyObject visual, List<RepeatButton> buttons)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(visual); index++)
        {
            var child = VisualTreeHelper.GetChild(visual, index);
            if (child is RepeatButton button)
            {
                buttons.Add(button);
            }

            Collect(child, buttons);
        }
    }

    /// <summary>Measures and arranges a viewer in the viewport.</summary>
    /// <param name="viewer">The viewer.</param>
    private static void Layout(ScrollViewer viewer)
    {
        viewer.Measure(new(ViewportWidth, ViewportHeight));
        viewer.Arrange(new(0, 0, ViewportWidth, ViewportHeight));
        viewer.UpdateLayout();
    }
}
