// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Verifies that the selection box of a combo box is highlighted while the keyboard focus is within it and its drop-down is closed.</summary>
[NotInParallel]
public sealed class ComboBoxSelectionBoxHighlightTests
{
    /// <summary>The width of the combo box.</summary>
    private const double ControlWidth = 120;

    /// <summary>The height of the combo box.</summary>
    private const double ControlHeight = 24;

    /// <summary>The highlight is on while the combo box has the focus and off while it has not, or while its drop-down is open.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HighlightFollowsFocusAndTheDropDown()
    {
        var states = await PopupTests.OnUiThread(static unusedFactory =>
        {
            var previousMeasurer = TextServices.Measurer;
            TextServices.Measurer = new BrowserTestTextMeasurer();
            var combo = new ComboBox { Width = ControlWidth, Height = ControlHeight };
            _ = combo.Items.Add("first");
            var window = new Window { Content = combo };
            window.Show();
            var before = combo.IsSelectionBoxHighlighted;
            _ = combo.Focus();
            var focused = combo.IsSelectionBoxHighlighted;
            combo.IsDropDownOpen = true;
            var open = combo.IsSelectionBoxHighlighted;
            combo.IsDropDownOpen = false;
            _ = combo.Focus();
            var closed = combo.IsSelectionBoxHighlighted;
            _ = Keyboard.Focus(null);
            var blurred = combo.IsSelectionBoxHighlighted;
            window.Close();
            TextServices.Measurer = previousMeasurer;
            return (before, focused, open, closed, blurred);
        });

        await Assert.That(states.before).IsFalse();
        await Assert.That(states.focused).IsTrue();
        await Assert.That(states.open).IsFalse();
        await Assert.That(states.closed).IsTrue();
        await Assert.That(states.blurred).IsFalse();
    }

    /// <summary>The property is read only and has no public dependency property field, as in WPF, where the field is private.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ThePropertyIsReadOnlyAndItsFieldIsNotPublic()
    {
        var publicField = typeof(ComboBox).GetField("IsSelectionBoxHighlightedProperty", BindingFlags.Public | BindingFlags.Static);
        var property = typeof(ComboBox).GetProperty(nameof(ComboBox.IsSelectionBoxHighlighted));

        await Assert.That(publicField).IsNull();
        await Assert.That(property).IsNotNull();
        await Assert.That(property!.CanWrite).IsFalse();
    }
}
