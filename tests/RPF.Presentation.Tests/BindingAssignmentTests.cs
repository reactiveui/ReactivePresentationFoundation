// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies WPF target assignments and toggle focus behavior.</summary>
public sealed class BindingAssignmentTests
{
    /// <summary>Source-writing expressions survive CLR property assignments.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ToggleAssignmentPreservesDefaultTwoWayBinding()
    {
        var source = new CheckBox();
        var target = new CheckBox();
        _ = target.SetBinding(ToggleButton.IsCheckedProperty, new Binding(nameof(ToggleButton.IsChecked)) { Source = source });
        target.IsChecked = true;
        var sourceAfterAssignment = source.IsChecked;
        source.IsChecked = false;
        var targetAfterSourceChange = target.IsChecked;
        target.RaiseEvent(new(ButtonBase.ClickEvent));
        var sourceAfterClick = source.IsChecked;
        await Assert.That(sourceAfterAssignment).IsTrue();
        await Assert.That(targetAfterSourceChange).IsFalse();
        await Assert.That(sourceAfterClick).IsTrue();
    }

    /// <summary>A one-way expression is replaced by an explicit local assignment.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task OneWayAssignmentReplacesBinding()
    {
        const string LocalText = "local";
        const string SourceText = "source";
        var source = new TextBlock { Text = SourceText };
        var target = new TextBlock();
        _ = target.SetBinding(TextBlock.TextProperty, new Binding(nameof(TextBlock.Text)) { Source = source });
        target.Text = LocalText;
        source.Text = string.Empty;
        var actual = target.Text;
        await Assert.That(actual).IsEqualTo(LocalText);
    }

    /// <summary>Button controls accept focus and release the previous editor.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task CheckBoxReceivesKeyboardFocusFromEditor()
    {
        var editor = new TextBox();
        var choice = new CheckBox();
        var editorFocused = editor.Focus();
        var choiceFocused = choice.Focus();
        var previousLostFocus = !editor.IsKeyboardFocused;
        var currentHasFocus = choice.IsKeyboardFocused;
        _ = System.Windows.Input.Keyboard.Focus(null);
        await Assert.That(editorFocused).IsTrue();
        await Assert.That(choiceFocused).IsTrue();
        await Assert.That(previousLostFocus).IsTrue();
        await Assert.That(currentHasFocus).IsTrue();
    }
}
