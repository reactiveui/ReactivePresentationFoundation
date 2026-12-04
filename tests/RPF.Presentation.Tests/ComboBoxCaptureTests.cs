// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#if !NATIVE_WPF
using System.Windows.Input;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that an open combo box captures the mouse for its sub tree and closes when the capture moves away or input arrives outside.</summary>
[NotInParallel]
public sealed class ComboBoxCaptureTests
{
    /// <summary>The offset of a probe point far outside any surface.</summary>
    private const double Far = -500;

    /// <summary>The height of the element below the combo box.</summary>
    private const double OutsideHeight = 50;

    /// <summary>Stores the previous global text measurement provider.</summary>
    private ITextMeasurer? _previousMeasurer;

    /// <summary>Supplies deterministic text dimensions.</summary>
    [Before(Test)]
    public void BeforeTest()
    {
        _previousMeasurer = TextServices.Measurer;
        TextServices.Measurer = new BrowserTestTextMeasurer();
    }

    /// <summary>Releases the capture and restores the previous text measurement provider.</summary>
    [After(Test)]
    public void AfterTest()
    {
        _ = Mouse.Capture(null);
        TextServices.Measurer = _previousMeasurer;
    }

    /// <summary>The drop-down takes sub tree capture for the combo box when it opens, and gives it up when it closes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OpenDropDownCapturesTheMouseForTheComboBox()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var (owner, combo, _) = CreateOpen();
            var open = (ReferenceEquals(Mouse.Captured, combo), combo.IsMouseCaptured);
            combo.IsDropDownOpen = false;
            var closed = Mouse.Captured is null;
            owner.Close();
            return (open, closed);
        });

        await Assert.That(result.open).IsEqualTo((true, true));
        await Assert.That(result.closed).IsTrue();
    }

    /// <summary>A capture that moves to an element outside the combo box closes the drop-down.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CaptureMovingOutOfTheComboBoxClosesTheDropDown()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var (owner, combo, outside) = CreateOpen();
            _ = Mouse.Capture(outside, CaptureMode.Element);
            var closed = !combo.IsDropDownOpen;
            _ = Mouse.Capture(null);
            owner.Close();
            return closed;
        });

        await Assert.That(result).IsTrue();
    }

    /// <summary>A press outside the drop-down closes it, as the combo box is the source of input outside its popup while it has the capture.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PressOutsideTheDropDownClosesIt()
    {
        var result = await PopupTests.OnUiThread(static factory =>
        {
            var (owner, combo, _) = CreateOpen();
            owner.DispatchPointerMoved(new(Far, Far));
            owner.DispatchPointerPressed(new(Far, Far), MouseButton.Left);
            var closed = (!combo.IsDropDownOpen, Mouse.Captured is null);
            owner.DispatchPointerReleased(new(Far, Far), MouseButton.Left);
            owner.Close();
            return closed;
        });

        await Assert.That(result).IsEqualTo((true, true));
    }

    /// <summary>Opens a combo box with two items in a shown window, above an element.</summary>
    /// <returns>The window, the combo box and the element below it.</returns>
    private static (Window Owner, ComboBox Combo, Border Outside) CreateOpen()
    {
        var combo = new ComboBox();
        _ = combo.Items.Add("first");
        _ = combo.Items.Add("second");
        var outside = new Border { Height = OutsideHeight, Background = Brushes.Gray };
        var panel = new StackPanel();
        _ = panel.Children.Add(combo);
        _ = panel.Children.Add(outside);
        var owner = new Window { Content = panel };
        owner.Show();
        combo.IsDropDownOpen = true;
        return (owner, combo, outside);
    }
}
#endif
