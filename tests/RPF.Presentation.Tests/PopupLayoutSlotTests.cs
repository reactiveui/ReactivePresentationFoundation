// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace RPF.Presentation.Tests;

/// <summary>Verifies a popup takes no space in the layout of its parent, as in WPF, where it is always collapsed.</summary>
public sealed class PopupLayoutSlotTests
{
    /// <summary>The size the popup asks for.</summary>
    private const double PopupSize = 120;

    /// <summary>The height of the element beside the popup.</summary>
    private const double SiblingHeight = 20;

    /// <summary>The size the panel is measured with.</summary>
    private const double Available = 400;

    /// <summary>Verifies a popup is collapsed by default and stays collapsed when its visibility is set.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task PopupIsAlwaysCollapsed()
    {
        var popup = new Popup();
        var initial = popup.Visibility;

        popup.Visibility = Visibility.Visible;

        await Assert.That(initial).IsEqualTo(Visibility.Collapsed);
        await Assert.That(popup.Visibility).IsEqualTo(Visibility.Collapsed);
        await Assert.That(popup.IsVisible).IsFalse();
    }

    /// <summary>Verifies the size properties of a popup, which size its surface, do not give the popup a size in its parent.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SizedPopupTakesNoSpaceInItsParent()
    {
        var popup = new Popup { Width = PopupSize, Height = PopupSize, MinHeight = PopupSize, Child = new Border { Width = PopupSize, Height = PopupSize } };
        var panel = new StackPanel();
        _ = panel.Children.Add(new Border { Height = SiblingHeight });
        _ = panel.Children.Add(popup);

        panel.Measure(new(Available, Available));
        panel.Arrange(new(0, 0, Available, Available));

        await Assert.That(popup.DesiredSize).IsEqualTo(default(Size));
        await Assert.That(panel.DesiredSize.Height).IsEqualTo(SiblingHeight);
    }
}
