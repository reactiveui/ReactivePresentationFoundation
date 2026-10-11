// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/MS/Internal/Automation/Schema.cs.
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace MS.Internal.Automation;

/// <summary>The tables that describe the properties and the patterns of automation elements.</summary>
internal static class Schema
{
    /// <summary>The number of numbers that describe a rectangle.</summary>
    private const int RectLength = 4;

    /// <summary>The number of numbers that describe a point.</summary>
    private const int PointLength = 2;

    /// <summary>The size of a view that shows all the content, as a percentage.</summary>
    private const double FullViewSize = 100.0;

    /// <summary>The pattern infos in identifier order.</summary>
    private static readonly PatternInfo[] PatternInfos = BuildPatterns();

    /// <summary>The property infos by property identifier.</summary>
    private static readonly Dictionary<int, PropertyInfo> PropertyInfos = BuildProperties();

    /// <summary>Gets the properties every element caches in a basic cache request and that the provider answers for itself.</summary>
    internal static AutomationProperty[] BasicProperties { get; } =
    [
        AutomationElementIdentifiers.RuntimeIdProperty,
        AutomationElementIdentifiers.BoundingRectangleProperty,
        AutomationElementIdentifiers.ProcessIdProperty,
        AutomationElementIdentifiers.IsControlElementProperty,
        AutomationElementIdentifiers.IsContentElementProperty,
        AutomationElementIdentifiers.ControlTypeProperty,
        AutomationElementIdentifiers.LocalizedControlTypeProperty,
        AutomationElementIdentifiers.NameProperty,
        AutomationElementIdentifiers.AcceleratorKeyProperty,
        AutomationElementIdentifiers.AccessKeyProperty,
        AutomationElementIdentifiers.HasKeyboardFocusProperty,
        AutomationElementIdentifiers.IsKeyboardFocusableProperty,
        AutomationElementIdentifiers.IsEnabledProperty,
        AutomationElementIdentifiers.AutomationIdProperty,
        AutomationElementIdentifiers.ClassNameProperty,
        AutomationElementIdentifiers.HelpTextProperty,
        AutomationElementIdentifiers.LabeledByProperty,
        AutomationElementIdentifiers.IsPasswordProperty,
        AutomationElementIdentifiers.ItemTypeProperty,
        AutomationElementIdentifiers.IsOffscreenProperty,
        AutomationElementIdentifiers.OrientationProperty,
        AutomationElementIdentifiers.FrameworkIdProperty,
        AutomationElementIdentifiers.IsRequiredForFormProperty,
        AutomationElementIdentifiers.ItemStatusProperty,
    ];

    /// <summary>Gets every property the client knows.</summary>
    internal static AutomationProperty[] AllProperties { get; } = ListProperties();

    /// <summary>Gets the descriptions of all the control patterns.</summary>
    internal static PatternInfo[] Patterns => PatternInfos;

    /// <summary>Finds the description of a property.</summary>
    /// <param name="property">The property.</param>
    /// <param name="info">The description.</param>
    /// <returns>True when the property is known.</returns>
    internal static bool TryGetProperty(AutomationProperty property, out PropertyInfo info)
    {
        if (PropertyInfos.TryGetValue(property.Id, out var found))
        {
            info = found;
            return true;
        }

        info = null!;
        return false;
    }

    /// <summary>Finds the description of a pattern.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The description, or null for an unknown pattern.</returns>
    internal static PatternInfo? FindPattern(AutomationPattern pattern)
    {
        for (var index = 0; index < PatternInfos.Length; index++)
        {
            if (PatternInfos[index].Pattern.Id == pattern.Id)
            {
                return PatternInfos[index];
            }
        }

        return null;
    }

    /// <summary>Finds the pattern whose availability a property reports.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The description, or null when the property is no availability property.</returns>
    internal static PatternInfo? FindPatternByAvailability(AutomationProperty property)
    {
        for (var index = 0; index < PatternInfos.Length; index++)
        {
            if (PatternInfos[index].AvailableProperty.Id == property.Id)
            {
                return PatternInfos[index];
            }
        }

        return null;
    }

    /// <summary>Finds the pattern a property belongs to.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The description, or null when the property belongs to no pattern.</returns>
    internal static PatternInfo? FindPatternOfProperty(AutomationProperty property)
    {
        for (var index = 0; index < PatternInfos.Length; index++)
        {
            var properties = PatternInfos[index].Properties;
            for (var inner = 0; inner < properties.Length; inner++)
            {
                if (properties[inner].Id == property.Id)
                {
                    return PatternInfos[index];
                }
            }
        }

        return null;
    }

    /// <summary>Converts a value a provider returned into the value the client API returns.</summary>
    /// <param name="info">The description of the property.</param>
    /// <param name="value">The value from the provider.</param>
    /// <returns>The converted value.</returns>
    internal static object? Convert(PropertyInfo info, object value) => info.Kind switch
    {
        PropertyKind.Rect => value is double[] { Length: >= RectLength } rect ? new Rect(rect[0], rect[1], rect[2], rect[3]) : info.DefaultValue,
        PropertyKind.Point => value is double[] { Length: >= PointLength } point ? new Point(point[0], point[1]) : info.DefaultValue,
        PropertyKind.ControlType => ConvertControlType(value, info),
        PropertyKind.Culture => value is int lcid ? new CultureInfo(lcid) : value as CultureInfo,
        PropertyKind.Element => AutomationElement.FromProvider(value as IRawElementProviderSimple),
        PropertyKind.ElementArray => ToElements(value),
        _ => ConvertEnum(info.Kind, value),
    };

    /// <summary>Wraps an array of providers.</summary>
    /// <param name="value">The providers.</param>
    /// <returns>The elements, or an empty array when the value is no array of providers.</returns>
    internal static AutomationElement[] ToElements(object? value)
    {
        if (value is not Array providers)
        {
            return [];
        }

        var elements = new AutomationElement[providers.Length];
        for (var index = 0; index < elements.Length; index++)
        {
            elements[index] = AutomationElement.FromProvider(providers.GetValue(index) as IRawElementProviderSimple)!;
        }

        return elements;
    }

    /// <summary>Lists the properties of the table.</summary>
    /// <returns>The properties.</returns>
    private static AutomationProperty[] ListProperties()
    {
        var all = new AutomationProperty[PropertyInfos.Count];
        var index = 0;
        foreach (var info in PropertyInfos.Values)
        {
            all[index] = info.Property;
            index++;
        }

        return all;
    }

    /// <summary>Converts the number a provider returned for an enumeration property.</summary>
    /// <param name="kind">The kind of the property.</param>
    /// <param name="value">The value from the provider.</param>
    /// <returns>The enumeration value, or the value as it is when it is no number.</returns>
    private static object ConvertEnum(PropertyKind kind, object value)
    {
        return value is not int number ? value : kind switch
        {
            PropertyKind.Orientation => (OrientationType)number,
            PropertyKind.RowOrColumnMajor => (RowOrColumnMajor)number,
            PropertyKind.ToggleState => (ToggleState)number,
            PropertyKind.WindowInteractionState => (WindowInteractionState)number,
            PropertyKind.WindowVisualState => (WindowVisualState)number,
            PropertyKind.ExpandCollapseState => (ExpandCollapseState)number,
            PropertyKind.DockPosition => (DockPosition)number,
            _ => value,
        };
    }

    /// <summary>Converts the value a provider returned for the control type.</summary>
    /// <param name="value">The value from the provider.</param>
    /// <param name="info">The description of the property.</param>
    /// <returns>The control type.</returns>
    private static object? ConvertControlType(object value, PropertyInfo info)
    {
        if (value is ControlType)
        {
            return value;
        }

        return value is int id ? ControlType.LookupById(id) ?? ControlType.Custom : info.DefaultValue;
    }

    /// <summary>Builds the table of properties.</summary>
    /// <returns>The table.</returns>
    private static Dictionary<int, PropertyInfo> BuildProperties()
    {
        Dictionary<int, PropertyInfo> table = [];
        AddElementProperties(table);
        AddAvailabilityProperties(table);
        AddPatternProperties(table);
        return table;
    }

    /// <summary>Adds an entry to the table of properties.</summary>
    /// <param name="table">The table.</param>
    /// <param name="property">The property.</param>
    /// <param name="type">The type of the value.</param>
    /// <param name="defaultValue">The default value.</param>
    /// <param name="kind">How provider values convert.</param>
    private static void Add(Dictionary<int, PropertyInfo> table, AutomationProperty property, Type type, object? defaultValue, PropertyKind kind = PropertyKind.None) =>
        table[property.Id] = new(property, type, defaultValue, kind);

    /// <summary>Adds the properties every element has.</summary>
    /// <param name="table">The table.</param>
    private static void AddElementProperties(Dictionary<int, PropertyInfo> table)
    {
        Add(table, AutomationElementIdentifiers.RuntimeIdProperty, typeof(int[]), null);
        Add(table, AutomationElementIdentifiers.BoundingRectangleProperty, typeof(Rect), Rect.Empty, PropertyKind.Rect);
        Add(table, AutomationElementIdentifiers.ProcessIdProperty, typeof(int), 0);
        Add(table, AutomationElementIdentifiers.ControlTypeProperty, typeof(ControlType), ControlType.Custom, PropertyKind.ControlType);
        Add(table, AutomationElementIdentifiers.LocalizedControlTypeProperty, typeof(string), string.Empty);
        Add(table, AutomationElementIdentifiers.NameProperty, typeof(string), string.Empty);
        Add(table, AutomationElementIdentifiers.AcceleratorKeyProperty, typeof(string), string.Empty);
        Add(table, AutomationElementIdentifiers.AccessKeyProperty, typeof(string), string.Empty);
        Add(table, AutomationElementIdentifiers.HasKeyboardFocusProperty, typeof(bool), false);
        Add(table, AutomationElementIdentifiers.IsKeyboardFocusableProperty, typeof(bool), false);
        Add(table, AutomationElementIdentifiers.IsEnabledProperty, typeof(bool), false);
        Add(table, AutomationElementIdentifiers.AutomationIdProperty, typeof(string), string.Empty);
        Add(table, AutomationElementIdentifiers.ClassNameProperty, typeof(string), string.Empty);
        Add(table, AutomationElementIdentifiers.HelpTextProperty, typeof(string), string.Empty);
        Add(table, AutomationElementIdentifiers.ClickablePointProperty, typeof(Point), null, PropertyKind.Point);
        Add(table, AutomationElementIdentifiers.CultureProperty, typeof(CultureInfo), null, PropertyKind.Culture);
        Add(table, AutomationElementIdentifiers.IsControlElementProperty, typeof(bool), true);
        Add(table, AutomationElementIdentifiers.IsContentElementProperty, typeof(bool), true);
        Add(table, AutomationElementIdentifiers.LabeledByProperty, typeof(AutomationElement), null, PropertyKind.Element);
        Add(table, AutomationElementIdentifiers.IsPasswordProperty, typeof(bool), false);
        Add(table, AutomationElementIdentifiers.NativeWindowHandleProperty, typeof(int), 0);
        Add(table, AutomationElementIdentifiers.ItemTypeProperty, typeof(string), string.Empty);
        Add(table, AutomationElementIdentifiers.IsOffscreenProperty, typeof(bool), false);
        Add(table, AutomationElementIdentifiers.OrientationProperty, typeof(OrientationType), OrientationType.None, PropertyKind.Orientation);
        Add(table, AutomationElementIdentifiers.FrameworkIdProperty, typeof(string), string.Empty);
        Add(table, AutomationElementIdentifiers.IsRequiredForFormProperty, typeof(bool), false);
        Add(table, AutomationElementIdentifiers.ItemStatusProperty, typeof(string), string.Empty);
        Add(table, AutomationElementIdentifiers.SizeOfSetProperty, typeof(int), -1);
        Add(table, AutomationElementIdentifiers.PositionInSetProperty, typeof(int), -1);
        Add(table, AutomationElementIdentifiers.HeadingLevelProperty, typeof(int), 0);
        Add(table, AutomationElementIdentifiers.IsDialogProperty, typeof(bool), false);
    }

    /// <summary>Adds the properties that tell whether an element supports a pattern.</summary>
    /// <param name="table">The table.</param>
    private static void AddAvailabilityProperties(Dictionary<int, PropertyInfo> table)
    {
        for (var index = 0; index < PatternInfos.Length; index++)
        {
            Add(table, PatternInfos[index].AvailableProperty, typeof(bool), false);
        }
    }

    /// <summary>Adds the properties of the patterns.</summary>
    /// <param name="table">The table.</param>
    private static void AddPatternProperties(Dictionary<int, PropertyInfo> table)
    {
        Add(table, ValuePatternIdentifiers.ValueProperty, typeof(string), string.Empty);
        Add(table, ValuePatternIdentifiers.IsReadOnlyProperty, typeof(bool), true);
        Add(table, RangeValuePatternIdentifiers.ValueProperty, typeof(double), 0.0);
        Add(table, RangeValuePatternIdentifiers.IsReadOnlyProperty, typeof(bool), true);
        Add(table, RangeValuePatternIdentifiers.MinimumProperty, typeof(object), 0.0);
        Add(table, RangeValuePatternIdentifiers.MaximumProperty, typeof(object), 0.0);
        Add(table, RangeValuePatternIdentifiers.LargeChangeProperty, typeof(double), 0.0);
        Add(table, RangeValuePatternIdentifiers.SmallChangeProperty, typeof(double), 0.0);
        Add(table, ScrollPatternIdentifiers.HorizontalScrollPercentProperty, typeof(double), 0.0);
        Add(table, ScrollPatternIdentifiers.HorizontalViewSizeProperty, typeof(double), FullViewSize);
        Add(table, ScrollPatternIdentifiers.VerticalScrollPercentProperty, typeof(double), 0.0);
        Add(table, ScrollPatternIdentifiers.VerticalViewSizeProperty, typeof(double), FullViewSize);
        Add(table, ScrollPatternIdentifiers.HorizontallyScrollableProperty, typeof(bool), false);
        Add(table, ScrollPatternIdentifiers.VerticallyScrollableProperty, typeof(bool), false);
        Add(table, SelectionPatternIdentifiers.SelectionProperty, typeof(AutomationElement[]), Array.Empty<AutomationElement>(), PropertyKind.ElementArray);
        Add(table, SelectionPatternIdentifiers.CanSelectMultipleProperty, typeof(bool), false);
        Add(table, SelectionPatternIdentifiers.IsSelectionRequiredProperty, typeof(bool), false);
        Add(table, GridPatternIdentifiers.RowCountProperty, typeof(int), 0);
        Add(table, GridPatternIdentifiers.ColumnCountProperty, typeof(int), 0);
        Add(table, GridItemPatternIdentifiers.RowProperty, typeof(int), 0);
        Add(table, GridItemPatternIdentifiers.ColumnProperty, typeof(int), 0);
        Add(table, GridItemPatternIdentifiers.RowSpanProperty, typeof(int), 1);
        Add(table, GridItemPatternIdentifiers.ColumnSpanProperty, typeof(int), 1);
        Add(table, GridItemPatternIdentifiers.ContainingGridProperty, typeof(AutomationElement), null, PropertyKind.Element);
        Add(table, DockPatternIdentifiers.DockPositionProperty, typeof(DockPosition), DockPosition.None, PropertyKind.DockPosition);
        Add(table, ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty, typeof(ExpandCollapseState), ExpandCollapseState.LeafNode, PropertyKind.ExpandCollapseState);
        Add(table, MultipleViewPatternIdentifiers.CurrentViewProperty, typeof(int), 0);
        Add(table, MultipleViewPatternIdentifiers.SupportedViewsProperty, typeof(int[]), Array.Empty<int>());
        Add(table, WindowPatternIdentifiers.CanMaximizeProperty, typeof(bool), false);
        Add(table, WindowPatternIdentifiers.CanMinimizeProperty, typeof(bool), false);
        Add(table, WindowPatternIdentifiers.WindowVisualStateProperty, typeof(WindowVisualState), WindowVisualState.Normal, PropertyKind.WindowVisualState);
        Add(table, WindowPatternIdentifiers.WindowInteractionStateProperty, typeof(WindowInteractionState), WindowInteractionState.Running, PropertyKind.WindowInteractionState);
        Add(table, WindowPatternIdentifiers.IsModalProperty, typeof(bool), false);
        Add(table, WindowPatternIdentifiers.IsTopmostProperty, typeof(bool), false);
        Add(table, SelectionItemPatternIdentifiers.IsSelectedProperty, typeof(bool), false);
        Add(table, SelectionItemPatternIdentifiers.SelectionContainerProperty, typeof(AutomationElement), null, PropertyKind.Element);
        Add(table, TablePatternIdentifiers.RowHeadersProperty, typeof(AutomationElement[]), Array.Empty<AutomationElement>(), PropertyKind.ElementArray);
        Add(table, TablePatternIdentifiers.ColumnHeadersProperty, typeof(AutomationElement[]), Array.Empty<AutomationElement>(), PropertyKind.ElementArray);
        Add(table, TablePatternIdentifiers.RowOrColumnMajorProperty, typeof(RowOrColumnMajor), RowOrColumnMajor.Indeterminate, PropertyKind.RowOrColumnMajor);
        Add(table, TableItemPatternIdentifiers.RowHeaderItemsProperty, typeof(AutomationElement[]), Array.Empty<AutomationElement>(), PropertyKind.ElementArray);
        Add(table, TableItemPatternIdentifiers.ColumnHeaderItemsProperty, typeof(AutomationElement[]), Array.Empty<AutomationElement>(), PropertyKind.ElementArray);
        Add(table, TogglePatternIdentifiers.ToggleStateProperty, typeof(ToggleState), ToggleState.Indeterminate, PropertyKind.ToggleState);
        Add(table, TransformPatternIdentifiers.CanMoveProperty, typeof(bool), false);
        Add(table, TransformPatternIdentifiers.CanResizeProperty, typeof(bool), false);
        Add(table, TransformPatternIdentifiers.CanRotateProperty, typeof(bool), false);
    }

    /// <summary>Builds the table of patterns.</summary>
    /// <returns>The table.</returns>
    private static PatternInfo[] BuildPatterns()
    {
        List<PatternInfo> patterns = [];
        AddFirstPatterns(patterns);
        AddMiddlePatterns(patterns);
        AddLastPatterns(patterns);
        return [.. patterns];
    }

    /// <summary>Adds the first patterns.</summary>
    /// <param name="patterns">The list to add to.</param>
    private static void AddFirstPatterns(List<PatternInfo> patterns) =>
        patterns.AddRange(
    [
        new(InvokePatternIdentifiers.Pattern, AutomationElementIdentifiers.IsInvokePatternAvailableProperty, []),
        new(
            SelectionPatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsSelectionPatternAvailableProperty,
            [SelectionPatternIdentifiers.SelectionProperty, SelectionPatternIdentifiers.CanSelectMultipleProperty, SelectionPatternIdentifiers.IsSelectionRequiredProperty]),
        new(
            ValuePatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsValuePatternAvailableProperty,
            [ValuePatternIdentifiers.ValueProperty, ValuePatternIdentifiers.IsReadOnlyProperty]),
        new(
            RangeValuePatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsRangeValuePatternAvailableProperty,
            [
                RangeValuePatternIdentifiers.ValueProperty,
                RangeValuePatternIdentifiers.IsReadOnlyProperty,
                RangeValuePatternIdentifiers.MinimumProperty,
                RangeValuePatternIdentifiers.MaximumProperty,
                RangeValuePatternIdentifiers.LargeChangeProperty,
                RangeValuePatternIdentifiers.SmallChangeProperty,
            ]),
        new(
            ScrollPatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsScrollPatternAvailableProperty,
            [
                ScrollPatternIdentifiers.HorizontalScrollPercentProperty,
                ScrollPatternIdentifiers.HorizontalViewSizeProperty,
                ScrollPatternIdentifiers.HorizontallyScrollableProperty,
                ScrollPatternIdentifiers.VerticallyScrollableProperty,
                ScrollPatternIdentifiers.VerticalScrollPercentProperty,
                ScrollPatternIdentifiers.VerticalViewSizeProperty,
            ]),
        new(
            ExpandCollapsePatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsExpandCollapsePatternAvailableProperty,
            [ExpandCollapsePatternIdentifiers.ExpandCollapseStateProperty]),
        new(
            GridPatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsGridPatternAvailableProperty,
            [GridPatternIdentifiers.RowCountProperty, GridPatternIdentifiers.ColumnCountProperty]),
        new(
            GridItemPatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsGridItemPatternAvailableProperty,
            [
                GridItemPatternIdentifiers.RowProperty,
                GridItemPatternIdentifiers.ColumnProperty,
                GridItemPatternIdentifiers.RowSpanProperty,
                GridItemPatternIdentifiers.ColumnSpanProperty,
                GridItemPatternIdentifiers.ContainingGridProperty,
            ]),
        new(
            MultipleViewPatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsMultipleViewPatternAvailableProperty,
            [MultipleViewPatternIdentifiers.CurrentViewProperty, MultipleViewPatternIdentifiers.SupportedViewsProperty]),
    ]);

    /// <summary>Adds the middle patterns.</summary>
    /// <param name="patterns">The list to add to.</param>
    private static void AddMiddlePatterns(List<PatternInfo> patterns) =>
        patterns.AddRange(
    [
        new(
            WindowPatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsWindowPatternAvailableProperty,
            [
                WindowPatternIdentifiers.CanMaximizeProperty,
                WindowPatternIdentifiers.CanMinimizeProperty,
                WindowPatternIdentifiers.IsModalProperty,
                WindowPatternIdentifiers.WindowVisualStateProperty,
                WindowPatternIdentifiers.WindowInteractionStateProperty,
                WindowPatternIdentifiers.IsTopmostProperty,
            ]),
        new(
            SelectionItemPatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsSelectionItemPatternAvailableProperty,
            [SelectionItemPatternIdentifiers.IsSelectedProperty, SelectionItemPatternIdentifiers.SelectionContainerProperty]),
        new(DockPatternIdentifiers.Pattern, AutomationElementIdentifiers.IsDockPatternAvailableProperty, [DockPatternIdentifiers.DockPositionProperty]),
    ]);

    /// <summary>Adds the remaining patterns.</summary>
    /// <param name="patterns">The list to add to.</param>
    private static void AddLastPatterns(List<PatternInfo> patterns) =>
        patterns.AddRange(
    [
        new(
            TablePatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsTablePatternAvailableProperty,
            [
                TablePatternIdentifiers.RowHeadersProperty,
                TablePatternIdentifiers.ColumnHeadersProperty,
                TablePatternIdentifiers.RowOrColumnMajorProperty,
                GridPatternIdentifiers.RowCountProperty,
                GridPatternIdentifiers.ColumnCountProperty,
            ]),
        new(
            TableItemPatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsTableItemPatternAvailableProperty,
            [
                TableItemPatternIdentifiers.RowHeaderItemsProperty,
                TableItemPatternIdentifiers.ColumnHeaderItemsProperty,
                GridItemPatternIdentifiers.RowProperty,
                GridItemPatternIdentifiers.ColumnProperty,
                GridItemPatternIdentifiers.RowSpanProperty,
                GridItemPatternIdentifiers.ColumnSpanProperty,
                GridItemPatternIdentifiers.ContainingGridProperty,
            ]),
        new(TextPatternIdentifiers.Pattern, AutomationElementIdentifiers.IsTextPatternAvailableProperty, []),
        new(TogglePatternIdentifiers.Pattern, AutomationElementIdentifiers.IsTogglePatternAvailableProperty, [TogglePatternIdentifiers.ToggleStateProperty]),
        new(
            TransformPatternIdentifiers.Pattern,
            AutomationElementIdentifiers.IsTransformPatternAvailableProperty,
            [TransformPatternIdentifiers.CanMoveProperty, TransformPatternIdentifiers.CanResizeProperty, TransformPatternIdentifiers.CanRotateProperty]),
        new(ScrollItemPatternIdentifiers.Pattern, AutomationElementIdentifiers.IsScrollItemPatternAvailableProperty, []),
        new(SynchronizedInputPatternIdentifiers.Pattern, AutomationElementIdentifiers.IsSynchronizedInputPatternAvailableProperty, []),
        new(VirtualizedItemPatternIdentifiers.Pattern, AutomationElementIdentifiers.IsVirtualizedItemPatternAvailableProperty, []),
        new(ItemContainerPatternIdentifiers.Pattern, AutomationElementIdentifiers.IsItemContainerPatternAvailableProperty, []),
    ]);
}
