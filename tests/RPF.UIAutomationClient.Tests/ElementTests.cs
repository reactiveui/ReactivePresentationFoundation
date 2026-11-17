// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using Condition = System.Windows.Automation.Condition;

namespace RPF.UIAutomationClient.Tests;

/// <summary>Verifies the construction, the properties and the search of automation elements over a shown window.</summary>
[NotInParallel]
public sealed class ElementTests
{
    /// <summary>The number of items of the list box.</summary>
    private const int ListItems = 3;

    /// <summary>The number of elements that are a button or a check box: the button, the check box and the two page buttons of the track of the slider.</summary>
    private const int ButtonsAndBoxes = 4;

    /// <summary>A point that no window covers.</summary>
    private const double FarAway = -100;

    /// <summary>Verifies the root element lists the shown window among its children.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ListsTheShownWindowBelowTheRoot()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var windows = AutomationElement.RootElement.FindAll(TreeScope.Children, UiaFind.OfType(ControlType.Window));
            var window = UiaFind.WindowOf(scene);
            return UiaFind.Join(windows.Count, windows[0] == window, window.Current.Name, window.Current.ControlType.Id == ControlType.Window.Id, window.Current.FrameworkId);
        });

        await Assert.That(result).IsEqualTo("1|True|Scene|True|WPF");
    }

    /// <summary>Verifies the root element describes the desktop and has no parent.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task DescribesTheDesktop()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var root = AutomationElement.RootElement;
            return UiaFind.Join(root.Current.Name, root.Current.ControlType.Id == ControlType.Pane.Id, TreeWalker.RawViewWalker.GetParent(root) is null, root == AutomationElement.RootElement);
        });

        await Assert.That(result).IsEqualTo("Desktop|True|True|True");
    }

    /// <summary>Verifies the properties of a button come from its peer.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReadsThePropertiesOfAButton()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var info = UiaFind.ById(scene, UiaFind.ButtonId).Current;
            return UiaFind.Join(
                info.Name,
                info.ControlType.Id == ControlType.Button.Id,
                info.ClassName,
                info.IsEnabled,
                info.IsKeyboardFocusable,
                info.BoundingRectangle.Width > 0,
                info.LocalizedControlType,
                info.ProcessId == Environment.ProcessId);
        });

        await Assert.That(result).IsEqualTo("OK|True|Button|True|True|True|button|True");
    }

    /// <summary>Verifies the value of a property that a provider does not support is the default, or NotSupported on request.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ReturnsDefaultsForUnsupportedProperties()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var button = UiaFind.ById(scene, UiaFind.ButtonId);
            return UiaFind.Join(
                button.GetCurrentPropertyValue(AutomationElement.IsDialogProperty),
                button.GetCurrentPropertyValue(AutomationElement.LabeledByProperty) is null,
                ReferenceEquals(button.GetCurrentPropertyValue(AutomationElement.LabeledByProperty, true), AutomationElement.NotSupported),
                button.GetCurrentPropertyValue(ValuePattern.ValueProperty));
        });

        await Assert.That(result).IsEqualTo("False|True|True|");
    }

    /// <summary>Verifies searches by scope, control type and combined conditions.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FindsElementsByScopeAndCondition()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            var either = window.FindAll(TreeScope.Descendants, new OrCondition(UiaFind.OfType(ControlType.Button), UiaFind.OfType(ControlType.CheckBox)));
            var named = window.FindFirst(
                TreeScope.Descendants,
                new AndCondition(new NotCondition(UiaFind.OfType(ControlType.Button)), new PropertyCondition(AutomationElement.NameProperty, "REMEMBER", PropertyConditionFlags.IgnoreCase)));
            var ancestors = UiaFind.ById(window, UiaFind.ButtonId).FindAll(TreeScope.Ancestors, Condition.TrueCondition);
            return UiaFind.Join(
                window.FindAll(TreeScope.Descendants, UiaFind.OfType(ControlType.ListItem)).Count,
                window.FindAll(TreeScope.Children, Condition.TrueCondition).Count > 0,
                window.FindAll(TreeScope.Element, Condition.TrueCondition).Count,
                window.FindFirst(TreeScope.Subtree, Condition.FalseCondition) is null,
                either.Count,
                named?.Current.AutomationId,
                ancestors[ancestors.Count - 1] == AutomationElement.RootElement);
        });

        await Assert.That(result).IsEqualTo($"{ListItems}|True|1|True|{ButtonsAndBoxes}|{UiaFind.CheckBoxId}|True");
    }

    /// <summary>Verifies the arguments of a search are validated.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ValidatesTheArgumentsOfASearch()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var window = UiaFind.WindowOf(scene);
            return UiaFind.Join(
                UiaFind.Throws<ArgumentNullException, AutomationElement>(static w => w.FindFirst(TreeScope.Children, null!), window),
                UiaFind.Throws<ArgumentException, AutomationElement>(static w => w.FindFirst(0, Condition.TrueCondition), window),
                UiaFind.Throws<ArgumentException, Condition>(static c => _ = new AndCondition(c), Condition.TrueCondition),
                UiaFind.Throws<ArgumentException, AutomationProperty>(static p => _ = new PropertyCondition(p, ListItems), AutomationElement.NameProperty),
                UiaFind.Throws<ArgumentException, AutomationProperty>(static p => _ = new PropertyCondition(p, true, PropertyConditionFlags.IgnoreCase), AutomationElement.IsEnabledProperty),
                UiaFind.Throws<ArgumentException, IntPtr>(static h => AutomationElement.FromHandle(h), IntPtr.Zero),
                UiaFind.Throws<ElementNotAvailableException, IntPtr>(static h => AutomationElement.FromHandle(h), (IntPtr)1));
        });

        await Assert.That(result).IsEqualTo("True|True|True|True|True|True|True");
    }

    /// <summary>Verifies equality, hash codes, runtime identifiers and the comparison helpers.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ComparesElementsByRuntimeId()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var first = UiaFind.ById(scene, UiaFind.ButtonId);
            var second = UiaFind.ById(scene, UiaFind.ButtonId);
            var other = UiaFind.ById(scene, UiaFind.CheckBoxId);
            return UiaFind.Join(
                first == second,
                first != other,
                first.GetHashCode() == second.GetHashCode(),
                Automation.Compare(first, second),
                Automation.Compare(first.GetRuntimeId(), other.GetRuntimeId()),
                first.Equals("text"),
                first.Equals(null));
        });

        await Assert.That(result).IsEqualTo("True|True|True|True|False|False|False");
    }

    /// <summary>Verifies the names of properties and patterns.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task NamesPropertiesAndPatterns()
    {
        await Assert.That(Automation.PropertyName(AutomationElement.NameProperty)).IsEqualTo("Name");
        await Assert.That(Automation.PropertyName(ValuePattern.ValueProperty)).IsEqualTo("Value");
        await Assert.That(Automation.PatternName(InvokePattern.Pattern)).IsEqualTo("Invoke");
        await Assert.That(Automation.PatternName(SelectionItemPattern.Pattern)).IsEqualTo("SelectionItem");
    }

    /// <summary>Verifies the supported patterns and properties follow the control.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task ListsTheSupportedPatternsAndProperties()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var button = UiaFind.ById(scene, UiaFind.ButtonId);
            var box = UiaFind.ById(scene, UiaFind.CheckBoxId);
            var edit = UiaFind.ById(scene, UiaFind.EditId);
            return UiaFind.Join(
                Array.IndexOf(button.GetSupportedPatterns(), InvokePattern.Pattern) >= 0,
                Array.IndexOf(box.GetSupportedPatterns(), TogglePattern.Pattern) >= 0,
                Array.IndexOf(edit.GetSupportedPatterns(), ValuePattern.Pattern) >= 0,
                Array.IndexOf(button.GetSupportedPatterns(), TogglePattern.Pattern) >= 0,
                Array.IndexOf(button.GetSupportedProperties(), AutomationElement.NameProperty) >= 0,
                Array.IndexOf(edit.GetSupportedProperties(), ValuePattern.ValueProperty) >= 0,
                button.GetCurrentPropertyValue(AutomationElement.IsInvokePatternAvailableProperty),
                button.GetCurrentPropertyValue(AutomationElement.IsTogglePatternAvailableProperty));
        });

        await Assert.That(result).IsEqualTo("True|True|True|False|True|True|True|False");
    }

    /// <summary>Verifies the point and focus queries.</summary>
    /// <returns>The asynchronous test result.</returns>
    [Test]
    public async Task FindsElementsByPointAndFocus()
    {
        var result = await UiaScene.Run(static () =>
        {
            using UiaScene scene = new();
            var button = UiaFind.ById(scene, UiaFind.ButtonId);
            var hit = AutomationElement.FromPoint(button.GetClickablePoint());
            var clickable = button.TryGetClickablePoint(out var point) && button.Current.BoundingRectangle.Contains(point);
            var offDesktop = AutomationElement.FromPoint(new(FarAway, FarAway));
            _ = scene.TextBox.Focus();
            UiaScene.Pump();
            var hitsButton = hit == button || TreeWalker.RawViewWalker.GetParent(hit) == button;
            return UiaFind.Join(hitsButton, clickable, offDesktop == AutomationElement.RootElement, AutomationElement.FocusedElement.Current.AutomationId);
        });

        await Assert.That(result).IsEqualTo($"True|True|True|{UiaFind.EditId}");
    }
}
