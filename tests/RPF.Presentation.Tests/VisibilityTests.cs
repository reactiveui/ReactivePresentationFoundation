// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies visibility layout and retained ancestry.</summary>
public sealed class VisibilityTests
{
    /// <summary>Collapsed removes explicit size and margin; hidden keeps layout space.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CollapsedRemovesSizeAndHiddenReservesSpace()
    {
        const double Extent = 40;
        const double Margin = 3;
        const double Sides = 2;
        var child = new Border { Width = Extent, Height = Extent, Margin = new(Margin), Visibility = Visibility.Collapsed };
        var parent = new StackPanel();
        _ = parent.Children.Add(child);
        parent.Measure(new(Extent, Extent));
        var collapsedSize = parent.DesiredSize;
        child.Visibility = Visibility.Hidden;
        parent.Measure(new(Extent, Extent));
        var hiddenSize = parent.DesiredSize;
        await Assert.That(collapsedSize).IsEqualTo(default);
        await Assert.That(hiddenSize).IsEqualTo(new(Extent, Extent));
        await Assert.That(child.DesiredSize).IsEqualTo(new(Extent, Extent + (Margin * Sides)));
        await Assert.That(child.VisualParent).IsSameReferenceAs(parent);
        await Assert.That(() => child.Visibility = (Visibility)byte.MaxValue).Throws<ArgumentException>();
    }

    /// <summary>Hidden ancestry rejects keyboard focus without changing child focusability.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HiddenAncestorPreventsFocus()
    {
        var child = new Button();
        var parent = new Border { Child = child, Visibility = Visibility.Hidden };
        var focusedWhileHidden = child.Focus();
        parent.Visibility = Visibility.Visible;
        var focusedWhileVisible = child.Focus();
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(focusedWhileHidden).IsFalse();
        await Assert.That(focusedWhileVisible).IsTrue();
        await Assert.That(child.Focusable).IsTrue();
    }
}
