// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies the pattern classes over the providers of real controls.</summary>
[NotInParallel]
public sealed class PatternTests
{
    /// <summary>The value the slider is set to.</summary>
    private const double NewSliderValue = 7;

    /// <summary>Verifies the invoke pattern clicks a button.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task InvokesAButton()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var clicks = 0;
            scene.Button.Click += (_, _) => clicks++;
            var pattern = (InvokePattern)UiaFind.ById(scene, UiaFind.ButtonId).GetCurrentPattern(InvokePattern.Pattern);
            pattern.Invoke();
            UiaScene.Pump();
            return clicks;
        });

        await Assert.That(result).IsEqualTo(1);
    }

    /// <summary>Verifies the toggle pattern changes the check box and reports its state.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task TogglesACheckBox()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var pattern = (TogglePattern)UiaFind.ById(scene, UiaFind.CheckBoxId).GetCurrentPattern(TogglePattern.Pattern);
            var before = pattern.Current.ToggleState;
            pattern.Toggle();
            UiaScene.Pump();
            return UiaFind.Join(before, pattern.Current.ToggleState, scene.CheckBox.IsChecked);
        });

        await Assert.That(result).IsEqualTo("Off|On|True");
    }

    /// <summary>Verifies the selection and selection item patterns select a list item.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SelectsAListItem()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var list = UiaFind.ById(scene, UiaFind.ListId);
            var beta = list.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.NameProperty, "Beta"));
            var item = (SelectionItemPattern)beta.GetCurrentPattern(SelectionItemPattern.Pattern);
            var before = item.Current.IsSelected;
            item.Select();
            UiaScene.Pump();
            var selection = (SelectionPattern)list.GetCurrentPattern(SelectionPattern.Pattern);
            var selected = selection.Current.GetSelection();
            var container = item.Current.SelectionContainer == list;
            return UiaFind.Join(before, item.Current.IsSelected, scene.ListBox.SelectedItem, selected.Length, selected[0] == beta, selection.Current.CanSelectMultiple, container);
        });

        await Assert.That(result).IsEqualTo("False|True|Beta|1|True|False|True");
    }

    /// <summary>Verifies the value pattern reads and sets the text of a text box.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SetsTheValueOfATextBox()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var edit = UiaFind.ById(scene, UiaFind.EditId);
            var pattern = (ValuePattern)edit.GetCurrentPattern(ValuePattern.Pattern);
            var before = pattern.Current.Value;
            pattern.SetValue("changed");
            UiaScene.Pump();
            return UiaFind.Join(before, pattern.Current.Value, scene.TextBox.Text, pattern.Current.IsReadOnly, edit.GetCurrentPropertyValue(ValuePattern.ValueProperty));
        });

        await Assert.That(result).IsEqualTo("hello|changed|changed|False|changed");
    }

    /// <summary>Verifies the range value pattern reads and sets the value of a slider.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task SetsTheValueOfASlider()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var pattern = (RangeValuePattern)UiaFind.ById(scene, UiaFind.SliderId).GetCurrentPattern(RangeValuePattern.Pattern);
            var before = pattern.Current.Value;
            pattern.SetValue(NewSliderValue);
            UiaScene.Pump();
            return UiaFind.Join(before, pattern.Current.Value, scene.Slider.Value, pattern.Current.Minimum, pattern.Current.Maximum, pattern.Current.IsReadOnly);
        });

        await Assert.That(result).IsEqualTo("3|7|7|0|10|False");
    }

    /// <summary>Verifies a pattern an element does not support is refused, and a pattern that was never cached is not found.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task RefusesUnsupportedAndCachedPatterns()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var button = UiaFind.ById(scene, UiaFind.ButtonId);
            var toggleSupported = button.TryGetCurrentPattern(TogglePattern.Pattern, out _);
            return UiaFind.Join(
                UiaFind.Throws<InvalidOperationException, AutomationElement>(static e => e.GetCurrentPattern(TogglePattern.Pattern), button),
                toggleSupported,
                UiaFind.Throws<InvalidOperationException, AutomationElement>(static e => e.GetCachedPattern(InvokePattern.Pattern), button));
        });

        await Assert.That(result).IsEqualTo("True|False|True");
    }
}
