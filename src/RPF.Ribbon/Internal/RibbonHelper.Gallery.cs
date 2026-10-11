// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/System.Windows.Controls.Ribbon/Microsoft/Windows/Controls/Ribbon/RibbonHelper.cs.
using System.Windows.Automation.Peers;
using System.Windows.Input;

namespace System.Windows.Controls.Ribbon;

#nullable disable annotations

/// <content>Holds the helpers of the galleries.</content>
internal static partial class RibbonHelper
{
    /// <summary>The number of characters a doubled access key marker takes.</summary>
    private const int DoubledMarkerLength = 2;

    /// <summary>Finds the marker of the access key in a text; a doubled marker stands for the character itself.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The index of the marker; -1 when the text has none.</returns>
    internal static int FindAccessKeyMarker(string text)
    {
        var length = text.Length;
        var startIndex = 0;
        while (startIndex < length)
        {
            var index = text.IndexOf('_', startIndex);
            if (index == -1)
            {
                return -1;
            }

            // The marker needs a character after it that is not another marker.
            if (index + 1 < length && text[index + 1] != '_')
            {
                return index;
            }

            startIndex = index + DoubledMarkerLength;
        }

        return -1;
    }

    /// <summary>Reads the value of a property and where the value comes from.</summary>
    /// <param name="d">The object.</param>
    /// <param name="property">The property.</param>
    /// <returns>The value and its source; null when there is no object.</returns>
    internal static ValueAndValueSource GetValueAndValueSource(DependencyObject d, DependencyProperty property) =>
        d is null ? null : new() { Value = d.GetValue(property), ValueSource = DependencyPropertyHelper.GetValueSource(d, property).BaseValueSource };

    /// <summary>Captures the values of the item properties of an items control, and where they come from.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="includeHeader">Whether the header properties of a headered items control are captured too.</param>
    /// <returns>The values.</returns>
    internal static ItemPropertyValues CaptureItemProperties(ItemsControl itemsControl, bool includeHeader = false)
    {
        var values = new ItemPropertyValues
        {
            ItemTemplate = GetValueAndValueSource(itemsControl, ItemsControl.ItemTemplateProperty),
            ItemTemplateSelector = GetValueAndValueSource(itemsControl, ItemsControl.ItemTemplateSelectorProperty),
            ItemStringFormat = GetValueAndValueSource(itemsControl, ItemsControl.ItemStringFormatProperty),
            ItemContainerStyle = GetValueAndValueSource(itemsControl, ItemsControl.ItemContainerStyleProperty),
            ItemContainerStyleSelector = GetValueAndValueSource(itemsControl, ItemsControl.ItemContainerStyleSelectorProperty),
            AlternationCount = GetValueAndValueSource(itemsControl, ItemsControl.AlternationCountProperty),
            ItemBindingGroup = GetValueAndValueSource(itemsControl, ItemsControl.ItemBindingGroupProperty),
        };
        if (includeHeader)
        {
            values.HeaderTemplate = GetValueAndValueSource(itemsControl, HeaderedItemsControl.HeaderTemplateProperty);
            values.HeaderTemplateSelector = GetValueAndValueSource(itemsControl, HeaderedItemsControl.HeaderTemplateSelectorProperty);
            values.HeaderStringFormat = GetValueAndValueSource(itemsControl, HeaderedItemsControl.HeaderStringFormatProperty);
        }

        return values;
    }

    /// <summary>
    /// Gives an items control the values of the item properties it had before it took them from its parent. An items control takes these
    /// from its parent when that is an items control too, which is wrong for a category of a gallery: its items are no categories. This is called after the
    /// container was prepared.
    /// </summary>
    /// <param name="itemsControl">The items control, such as a category.</param>
    /// <param name="parentItemsControl">The parent, such as the gallery.</param>
    /// <param name="saved">The values before.</param>
    internal static void RestoreItemPropertiesTakenFromParent(ItemsControl itemsControl, ItemsControl parentItemsControl, ItemPropertyValues saved)
    {
        // A hierarchical data template can give the items control values that must stay, which is what the checks of the hierarchical template ask.
        var headered = itemsControl as HeaderedItemsControl;
        var hierarchical = headered?.HeaderTemplate as HierarchicalDataTemplate;
        RestoreItemTemplate(itemsControl, parentItemsControl, hierarchical, saved);
        RestoreItemTemplateSelector(itemsControl, parentItemsControl, hierarchical, saved);
        RestoreItemStringFormat(itemsControl, parentItemsControl, hierarchical, saved);
        RestoreItemContainerStyle(itemsControl, parentItemsControl, hierarchical, saved);
        RestoreItemContainerStyleSelector(itemsControl, parentItemsControl, hierarchical, saved);
        RestoreAlternationCount(itemsControl, parentItemsControl, hierarchical, saved);
        RestoreItemBindingGroup(itemsControl, parentItemsControl, hierarchical, saved);
        if (headered is null || hierarchical is not null)
        {
            return;
        }

        RestoreHeaderIfInherited(headered, parentItemsControl, saved);
    }

    /// <summary>Finds the element that would get the focus when it moves in a direction from an element.</summary>
    /// <param name="element">The element.</param>
    /// <param name="direction">The direction.</param>
    /// <returns>The element; null when there is none.</returns>
    internal static DependencyObject PredictFocus(DependencyObject element, FocusNavigationDirection direction) => element switch
    {
        UIElement uie => uie.PredictFocus(direction),
        ContentElement ce => ce.PredictFocus(direction),
        _ => null,
    };

    /// <summary>Gives an element the keyboard focus.</summary>
    /// <param name="element">The element.</param>
    /// <returns>True when the element has the focus.</returns>
    internal static bool Focus(DependencyObject element) => element switch
    {
        UIElement uie => uie.Focus(),
        ContentElement ce => ce.Focus(),
        _ => false,
    };

    /// <summary>Creates the automation peer of an element, a plain one when the element has no peer of its own.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The peer.</returns>
    internal static AutomationPeer CreatePeer(UIElement element) =>
        UIElementAutomationPeer.CreatePeerForElement(element)
        ?? (element is FrameworkElement frameworkElement ? new FrameworkElementAutomationPeer(frameworkElement) : new UIElementAutomationPeer(element));

    /// <summary>Gives a property of an object the value it had, as a local value or as the value the property has without one.</summary>
    /// <param name="d">The object.</param>
    /// <param name="property">The property.</param>
    /// <param name="saved">The value and its source.</param>
    private static void RestoreValue(DependencyObject d, DependencyProperty property, ValueAndValueSource saved)
    {
        if (saved.ValueSource == BaseValueSource.Local)
        {
            d.SetValue(property, saved.Value);
            return;
        }

        d.ClearValue(property);
        d.CoerceValue(property);
    }

    /// <summary>Gives a property its former value when it was taken from the parent and nothing else asks for the new value.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="property">The property.</param>
    /// <param name="inherited">Whether the value was taken from the parent and may be replaced.</param>
    /// <param name="saved">The former value.</param>
    private static void RestoreIfInherited(ItemsControl itemsControl, DependencyProperty property, bool inherited, ValueAndValueSource saved)
    {
        if (!inherited)
        {
            return;
        }

        RestoreValue(itemsControl, property, saved);
    }

    /// <summary>Gives the item template its former value when it was taken from the parent.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="parentItemsControl">The parent.</param>
    /// <param name="template">The hierarchical data template of the header; null when there is none.</param>
    /// <param name="saved">The values before.</param>
    private static void RestoreItemTemplate(ItemsControl itemsControl, ItemsControl parentItemsControl, HierarchicalDataTemplate template, ItemPropertyValues saved) =>
        RestoreIfInherited(
            itemsControl,
            ItemsControl.ItemTemplateProperty,
            Equals(itemsControl.ItemTemplate, parentItemsControl.ItemTemplate)
            && (template is null || (template.ItemTemplate is null && string.IsNullOrEmpty(template.ItemStringFormat) && template.ItemTemplateSelector is null)),
            saved.ItemTemplate);

    /// <summary>Gives the item template selector its former value when it was taken from the parent.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="parentItemsControl">The parent.</param>
    /// <param name="template">The hierarchical data template of the header; null when there is none.</param>
    /// <param name="saved">The values before.</param>
    private static void RestoreItemTemplateSelector(ItemsControl itemsControl, ItemsControl parentItemsControl, HierarchicalDataTemplate template, ItemPropertyValues saved) =>
        RestoreIfInherited(
            itemsControl,
            ItemsControl.ItemTemplateSelectorProperty,
            Equals(itemsControl.ItemTemplateSelector, parentItemsControl.ItemTemplateSelector)
            && (template is null || (string.IsNullOrEmpty(template.ItemStringFormat) && template.ItemTemplateSelector is null)),
            saved.ItemTemplateSelector);

    /// <summary>Gives the item string format its former value when it was taken from the parent.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="parentItemsControl">The parent.</param>
    /// <param name="template">The hierarchical data template of the header; null when there is none.</param>
    /// <param name="saved">The values before.</param>
    private static void RestoreItemStringFormat(ItemsControl itemsControl, ItemsControl parentItemsControl, HierarchicalDataTemplate template, ItemPropertyValues saved) =>
        RestoreIfInherited(
            itemsControl,
            ItemsControl.ItemStringFormatProperty,
            Equals(itemsControl.ItemStringFormat, parentItemsControl.ItemStringFormat) && (template is null || string.IsNullOrEmpty(template.ItemStringFormat)),
            saved.ItemStringFormat);

    /// <summary>Gives the item container style its former value when it was taken from the parent.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="parentItemsControl">The parent.</param>
    /// <param name="template">The hierarchical data template of the header; null when there is none.</param>
    /// <param name="saved">The values before.</param>
    private static void RestoreItemContainerStyle(ItemsControl itemsControl, ItemsControl parentItemsControl, HierarchicalDataTemplate template, ItemPropertyValues saved) =>
        RestoreIfInherited(
            itemsControl,
            ItemsControl.ItemContainerStyleProperty,
            Equals(itemsControl.ItemContainerStyle, parentItemsControl.ItemContainerStyle)
            && (template is null || (template.ItemContainerStyleSelector is null && template.ItemContainerStyle is null)),
            saved.ItemContainerStyle);

    /// <summary>Gives the item container style selector its former value when it was taken from the parent.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="parentItemsControl">The parent.</param>
    /// <param name="template">The hierarchical data template of the header; null when there is none.</param>
    /// <param name="saved">The values before.</param>
    private static void RestoreItemContainerStyleSelector(ItemsControl itemsControl, ItemsControl parentItemsControl, HierarchicalDataTemplate template, ItemPropertyValues saved) =>
        RestoreIfInherited(
            itemsControl,
            ItemsControl.ItemContainerStyleSelectorProperty,
            Equals(itemsControl.ItemContainerStyleSelector, parentItemsControl.ItemContainerStyleSelector) && template?.ItemContainerStyleSelector is null,
            saved.ItemContainerStyleSelector);

    /// <summary>Gives the alternation count its former value when it was taken from the parent; a zero that is set on purpose on the items control itself is overwritten as well, as in WPF.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="parentItemsControl">The parent.</param>
    /// <param name="template">The hierarchical data template of the header; null when there is none.</param>
    /// <param name="saved">The values before.</param>
    private static void RestoreAlternationCount(ItemsControl itemsControl, ItemsControl parentItemsControl, HierarchicalDataTemplate template, ItemPropertyValues saved) =>
        RestoreIfInherited(
            itemsControl,
            ItemsControl.AlternationCountProperty,
            itemsControl.AlternationCount == parentItemsControl.AlternationCount && (template is null || template.AlternationCount == 0),
            saved.AlternationCount);

    /// <summary>Gives the item binding group its former value when it was taken from the parent.</summary>
    /// <param name="itemsControl">The items control.</param>
    /// <param name="parentItemsControl">The parent.</param>
    /// <param name="template">The hierarchical data template of the header; null when there is none.</param>
    /// <param name="saved">The values before.</param>
    private static void RestoreItemBindingGroup(ItemsControl itemsControl, ItemsControl parentItemsControl, HierarchicalDataTemplate template, ItemPropertyValues saved) =>
        RestoreIfInherited(
            itemsControl,
            ItemsControl.ItemBindingGroupProperty,
            Equals(itemsControl.ItemBindingGroup, parentItemsControl.ItemBindingGroup) && template?.ItemBindingGroup is null,
            saved.ItemBindingGroup);

    /// <summary>Gives the header properties of a headered items control their former values when they were taken from the parent.</summary>
    /// <param name="headered">The headered items control.</param>
    /// <param name="parentItemsControl">The parent.</param>
    /// <param name="saved">The values before; the header values are null when they are not to be restored.</param>
    private static void RestoreHeaderIfInherited(HeaderedItemsControl headered, ItemsControl parentItemsControl, ItemPropertyValues saved)
    {
        RestoreIfInherited(
            headered,
            HeaderedItemsControl.HeaderTemplateProperty,
            saved.HeaderTemplate is not null && Equals(headered.HeaderTemplate, parentItemsControl.ItemTemplate),
            saved.HeaderTemplate);
        RestoreIfInherited(
            headered,
            HeaderedItemsControl.HeaderTemplateSelectorProperty,
            saved.HeaderTemplateSelector is not null && Equals(headered.HeaderTemplateSelector, parentItemsControl.ItemTemplateSelector),
            saved.HeaderTemplateSelector);
        RestoreIfInherited(
            headered,
            HeaderedItemsControl.HeaderStringFormatProperty,
            saved.HeaderStringFormat is not null && Equals(headered.HeaderStringFormat, parentItemsControl.ItemStringFormat),
            saved.HeaderStringFormat);
    }

    /// <summary>The values of the item properties of an items control, which it can lose to the items control that is its parent.</summary>
    internal sealed class ItemPropertyValues
    {
        /// <summary>Gets or sets the item template.</summary>
        public ValueAndValueSource ItemTemplate { get; set; }

        /// <summary>Gets or sets the item template selector.</summary>
        public ValueAndValueSource ItemTemplateSelector { get; set; }

        /// <summary>Gets or sets the item string format.</summary>
        public ValueAndValueSource ItemStringFormat { get; set; }

        /// <summary>Gets or sets the item container style.</summary>
        public ValueAndValueSource ItemContainerStyle { get; set; }

        /// <summary>Gets or sets the item container style selector.</summary>
        public ValueAndValueSource ItemContainerStyleSelector { get; set; }

        /// <summary>Gets or sets the alternation count.</summary>
        public ValueAndValueSource AlternationCount { get; set; }

        /// <summary>Gets or sets the item binding group.</summary>
        public ValueAndValueSource ItemBindingGroup { get; set; }

        /// <summary>Gets or sets the header template; null when the header is not captured.</summary>
        public ValueAndValueSource HeaderTemplate { get; set; }

        /// <summary>Gets or sets the header template selector; null when the header is not captured.</summary>
        public ValueAndValueSource HeaderTemplateSelector { get; set; }

        /// <summary>Gets or sets the header string format; null when the header is not captured.</summary>
        public ValueAndValueSource HeaderStringFormat { get; set; }
    }

    /// <summary>A value of a property and where it comes from.</summary>
    internal sealed class ValueAndValueSource
    {
        /// <summary>Gets or sets the value.</summary>
        public object Value { get; set; }

        /// <summary>Gets or sets where the value comes from.</summary>
        public BaseValueSource ValueSource { get; set; }
    }
}
