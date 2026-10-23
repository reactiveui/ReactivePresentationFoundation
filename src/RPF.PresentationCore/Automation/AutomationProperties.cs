// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace System.Windows.Automation;

/// <summary>Provides attached properties that supply accessibility information for any dependency object.</summary>
public static class AutomationProperties
{
    /// <summary>Identifies the AcceleratorKey attached property.</summary>
    public static readonly DependencyProperty AcceleratorKeyProperty = DependencyProperty.RegisterAttached(
        "AcceleratorKey",
        typeof(string),
        typeof(AutomationProperties),
        new(string.Empty));

    /// <summary>Identifies the AccessKey attached property.</summary>
    public static readonly DependencyProperty AccessKeyProperty = DependencyProperty.RegisterAttached(
        "AccessKey",
        typeof(string),
        typeof(AutomationProperties),
        new(string.Empty));

    /// <summary>Identifies the AutomationId attached property.</summary>
    public static readonly DependencyProperty AutomationIdProperty = DependencyProperty.RegisterAttached(
        "AutomationId",
        typeof(string),
        typeof(AutomationProperties),
        new(string.Empty));

    /// <summary>Identifies the HelpText attached property.</summary>
    public static readonly DependencyProperty HelpTextProperty = DependencyProperty.RegisterAttached(
        "HelpText",
        typeof(string),
        typeof(AutomationProperties),
        new(string.Empty));

    /// <summary>Identifies the IsColumnHeader attached property.</summary>
    public static readonly DependencyProperty IsColumnHeaderProperty = DependencyProperty.RegisterAttached(
        "IsColumnHeader",
        typeof(bool),
        typeof(AutomationProperties),
        new(false));

    /// <summary>Identifies the IsRequiredForForm attached property.</summary>
    public static readonly DependencyProperty IsRequiredForFormProperty = DependencyProperty.RegisterAttached(
        "IsRequiredForForm",
        typeof(bool),
        typeof(AutomationProperties),
        new(false));

    /// <summary>Identifies the IsRowHeader attached property.</summary>
    public static readonly DependencyProperty IsRowHeaderProperty = DependencyProperty.RegisterAttached(
        "IsRowHeader",
        typeof(bool),
        typeof(AutomationProperties),
        new(false));

    /// <summary>Identifies the IsDialog attached property.</summary>
    public static readonly DependencyProperty IsDialogProperty = DependencyProperty.RegisterAttached(
        "IsDialog",
        typeof(bool),
        typeof(AutomationProperties),
        new(false));

    /// <summary>Identifies the ItemStatus attached property.</summary>
    public static readonly DependencyProperty ItemStatusProperty = DependencyProperty.RegisterAttached(
        "ItemStatus",
        typeof(string),
        typeof(AutomationProperties),
        new(string.Empty));

    /// <summary>Identifies the ItemType attached property.</summary>
    public static readonly DependencyProperty ItemTypeProperty = DependencyProperty.RegisterAttached(
        "ItemType",
        typeof(string),
        typeof(AutomationProperties),
        new(string.Empty));

    /// <summary>Identifies the LabeledBy attached property.</summary>
    public static readonly DependencyProperty LabeledByProperty = DependencyProperty.RegisterAttached(
        "LabeledBy",
        typeof(UIElement),
        typeof(AutomationProperties),
        new((object?)null));

    /// <summary>Identifies the Name attached property.</summary>
    public static readonly DependencyProperty NameProperty = DependencyProperty.RegisterAttached(
        "Name",
        typeof(string),
        typeof(AutomationProperties),
        new(string.Empty));

    /// <summary>Identifies the IsOffscreenBehavior attached property.</summary>
    public static readonly DependencyProperty IsOffscreenBehaviorProperty = DependencyProperty.RegisterAttached(
        nameof(IsOffscreenBehavior),
        typeof(IsOffscreenBehavior),
        typeof(AutomationProperties),
        new(IsOffscreenBehavior.Default));

    /// <summary>Identifies the LiveSetting attached property.</summary>
    public static readonly DependencyProperty LiveSettingProperty = DependencyProperty.RegisterAttached(
        "LiveSetting",
        typeof(AutomationLiveSetting),
        typeof(AutomationProperties),
        new(AutomationLiveSetting.Off));

    /// <summary>Identifies the HeadingLevel attached property.</summary>
    public static readonly DependencyProperty HeadingLevelProperty = DependencyProperty.RegisterAttached(
        "HeadingLevel",
        typeof(AutomationHeadingLevel),
        typeof(AutomationProperties),
        new(AutomationHeadingLevel.None));

    /// <summary>Identifies the PositionInSet attached property.</summary>
    public static readonly DependencyProperty PositionInSetProperty = DependencyProperty.RegisterAttached(
        "PositionInSet",
        typeof(int),
        typeof(AutomationProperties),
        new(-1));

    /// <summary>Identifies the SizeOfSet attached property.</summary>
    public static readonly DependencyProperty SizeOfSetProperty = DependencyProperty.RegisterAttached(
        "SizeOfSet",
        typeof(int),
        typeof(AutomationProperties),
        new(-1));

    /// <summary>Identifies the Culture attached property.</summary>
    public static readonly DependencyProperty CultureProperty = DependencyProperty.RegisterAttached(
        "Culture",
        typeof(CultureInfo),
        typeof(AutomationProperties),
        new((object?)null));

    /// <summary>Gets the accelerator key.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The accelerator key.</returns>
    public static string GetAcceleratorKey(DependencyObject element) => GetString(element, AcceleratorKeyProperty);

    /// <summary>Sets the accelerator key.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The accelerator key.</param>
    public static void SetAcceleratorKey(DependencyObject element, string value) => SetValue(element, AcceleratorKeyProperty, value);

    /// <summary>Gets the access key.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The access key.</returns>
    public static string GetAccessKey(DependencyObject element) => GetString(element, AccessKeyProperty);

    /// <summary>Sets the access key.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The access key.</param>
    public static void SetAccessKey(DependencyObject element, string value) => SetValue(element, AccessKeyProperty, value);

    /// <summary>Gets the automation identifier.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The automation identifier.</returns>
    public static string GetAutomationId(DependencyObject element) => GetString(element, AutomationIdProperty);

    /// <summary>Sets the automation identifier.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The automation identifier.</param>
    public static void SetAutomationId(DependencyObject element, string value) => SetValue(element, AutomationIdProperty, value);

    /// <summary>Gets the help text.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The help text.</returns>
    public static string GetHelpText(DependencyObject element) => GetString(element, HelpTextProperty);

    /// <summary>Sets the help text.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The help text.</param>
    public static void SetHelpText(DependencyObject element, string value) => SetValue(element, HelpTextProperty, value);

    /// <summary>Gets whether the element is a column header.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True for a column header.</returns>
    public static bool GetIsColumnHeader(DependencyObject element) => GetBool(element, IsColumnHeaderProperty);

    /// <summary>Sets whether the element is a column header.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">True for a column header.</param>
    public static void SetIsColumnHeader(DependencyObject element, bool value) => SetValue(element, IsColumnHeaderProperty, value);

    /// <summary>Gets whether the element is required for a form.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True when required.</returns>
    public static bool GetIsRequiredForForm(DependencyObject element) => GetBool(element, IsRequiredForFormProperty);

    /// <summary>Sets whether the element is required for a form.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">True when required.</param>
    public static void SetIsRequiredForForm(DependencyObject element, bool value) => SetValue(element, IsRequiredForFormProperty, value);

    /// <summary>Gets whether the element is a row header.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True for a row header.</returns>
    public static bool GetIsRowHeader(DependencyObject element) => GetBool(element, IsRowHeaderProperty);

    /// <summary>Sets whether the element is a row header.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">True for a row header.</param>
    public static void SetIsRowHeader(DependencyObject element, bool value) => SetValue(element, IsRowHeaderProperty, value);

    /// <summary>Gets whether the element is a dialog.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True for a dialog.</returns>
    public static bool GetIsDialog(DependencyObject element) => GetBool(element, IsDialogProperty);

    /// <summary>Sets whether the element is a dialog.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">True for a dialog.</param>
    public static void SetIsDialog(DependencyObject element, bool value) => SetValue(element, IsDialogProperty, value);

    /// <summary>Gets the item status.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The item status.</returns>
    public static string GetItemStatus(DependencyObject element) => GetString(element, ItemStatusProperty);

    /// <summary>Sets the item status.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The item status.</param>
    public static void SetItemStatus(DependencyObject element, string value) => SetValue(element, ItemStatusProperty, value);

    /// <summary>Gets the item type.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The item type.</returns>
    public static string GetItemType(DependencyObject element) => GetString(element, ItemTypeProperty);

    /// <summary>Sets the item type.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The item type.</param>
    public static void SetItemType(DependencyObject element, string value) => SetValue(element, ItemTypeProperty, value);

    /// <summary>Gets the element that labels this element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The labeling element, or null.</returns>
    public static UIElement? GetLabeledBy(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (UIElement?)element.GetValue(LabeledByProperty);
    }

    /// <summary>Sets the element that labels this element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The labeling element.</param>
    public static void SetLabeledBy(DependencyObject element, UIElement? value) => SetValue(element, LabeledByProperty, value);

    /// <summary>Gets the name.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The name.</returns>
    public static string GetName(DependencyObject element) => GetString(element, NameProperty);

    /// <summary>Sets the name.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The name.</param>
    public static void SetName(DependencyObject element, string value) => SetValue(element, NameProperty, value);

    /// <summary>Gets how off-screen is determined.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The behavior.</returns>
    public static IsOffscreenBehavior GetIsOffscreenBehavior(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (IsOffscreenBehavior)element.GetValue(IsOffscreenBehaviorProperty)!;
    }

    /// <summary>Sets how off-screen is determined.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The behavior.</param>
    public static void SetIsOffscreenBehavior(DependencyObject element, IsOffscreenBehavior value) => SetValue(element, IsOffscreenBehaviorProperty, value);

    /// <summary>Gets the live region setting.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The live setting.</returns>
    public static AutomationLiveSetting GetLiveSetting(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (AutomationLiveSetting)element.GetValue(LiveSettingProperty)!;
    }

    /// <summary>Sets the live region setting.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The live setting.</param>
    public static void SetLiveSetting(DependencyObject element, AutomationLiveSetting value) => SetValue(element, LiveSettingProperty, value);

    /// <summary>Gets the heading level.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The heading level.</returns>
    public static AutomationHeadingLevel GetHeadingLevel(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (AutomationHeadingLevel)element.GetValue(HeadingLevelProperty)!;
    }

    /// <summary>Sets the heading level.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The heading level.</param>
    public static void SetHeadingLevel(DependencyObject element, AutomationHeadingLevel value) => SetValue(element, HeadingLevelProperty, value);

    /// <summary>Gets the one-based position in its set.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The position, or -1 when unset.</returns>
    public static int GetPositionInSet(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(PositionInSetProperty)!;
    }

    /// <summary>Sets the one-based position in its set.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The position.</param>
    public static void SetPositionInSet(DependencyObject element, int value) => SetValue(element, PositionInSetProperty, value);

    /// <summary>Gets the size of the set containing the element.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The set size, or -1 when unset.</returns>
    public static int GetSizeOfSet(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (int)element.GetValue(SizeOfSetProperty)!;
    }

    /// <summary>Sets the size of the set containing the element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The set size.</param>
    public static void SetSizeOfSet(DependencyObject element, int value) => SetValue(element, SizeOfSetProperty, value);

    /// <summary>Gets the content culture.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The culture, or null.</returns>
    public static CultureInfo? GetCulture(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (CultureInfo?)element.GetValue(CultureProperty);
    }

    /// <summary>Sets the content culture.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The culture.</param>
    public static void SetCulture(DependencyObject element, CultureInfo? value) => SetValue(element, CultureProperty, value);

    /// <summary>Reads a string property.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    /// <returns>The value.</returns>
    private static string GetString(DependencyObject element, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (string?)element.GetValue(property) ?? string.Empty;
    }

    /// <summary>Reads a boolean property.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    /// <returns>The value.</returns>
    private static bool GetBool(DependencyObject element, DependencyProperty property)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (bool)element.GetValue(property)!;
    }

    /// <summary>Writes a property.</summary>
    /// <param name="element">The element.</param>
    /// <param name="property">The property.</param>
    /// <param name="value">The value.</param>
    private static void SetValue(DependencyObject element, DependencyProperty property, object? value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(property, value);
    }
}
