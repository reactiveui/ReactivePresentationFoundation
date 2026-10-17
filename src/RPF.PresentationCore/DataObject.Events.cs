// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

#nullable enable annotations

/// <summary>Provides attached clipboard data transfer events.</summary>
public sealed partial class DataObject
{
    /// <summary>Identifies the attached Copying event.</summary>
    public static readonly RoutedEvent CopyingEvent = EventManager.RegisterRoutedEvent(
        "Copying",
        RoutingStrategy.Bubble,
        typeof(DataObjectCopyingEventHandler),
        typeof(DataObject));

    /// <summary>Identifies the attached Pasting event.</summary>
    public static readonly RoutedEvent PastingEvent = EventManager.RegisterRoutedEvent(
        "Pasting",
        RoutingStrategy.Bubble,
        typeof(DataObjectPastingEventHandler),
        typeof(DataObject));

    /// <summary>Identifies the attached SettingData event.</summary>
    public static readonly RoutedEvent SettingDataEvent = EventManager.RegisterRoutedEvent(
        "SettingData",
        RoutingStrategy.Bubble,
        typeof(DataObjectSettingDataEventHandler),
        typeof(DataObject));

    /// <summary>Adds a handler for the attached Copying event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddCopyingHandler(DependencyObject element, DataObjectCopyingEventHandler handler)
        => AddDataObjectHandler(element, CopyingEvent, handler);

    /// <summary>Removes a handler for the attached Copying event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveCopyingHandler(DependencyObject element, DataObjectCopyingEventHandler handler)
        => RemoveDataObjectHandler(element, CopyingEvent, handler);

    /// <summary>Adds a handler for the attached Pasting event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPastingHandler(DependencyObject element, DataObjectPastingEventHandler handler)
        => AddDataObjectHandler(element, PastingEvent, handler);

    /// <summary>Removes a handler for the attached Pasting event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePastingHandler(DependencyObject element, DataObjectPastingEventHandler handler)
        => RemoveDataObjectHandler(element, PastingEvent, handler);

    /// <summary>Adds a handler for the attached SettingData event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddSettingDataHandler(DependencyObject element, DataObjectSettingDataEventHandler handler)
        => AddDataObjectHandler(element, SettingDataEvent, handler);

    /// <summary>Removes a handler for the attached SettingData event.</summary>
    /// <param name="element">The visual or content element listening for the event.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveSettingDataHandler(DependencyObject element, DataObjectSettingDataEventHandler handler)
        => RemoveDataObjectHandler(element, SettingDataEvent, handler);

    /// <summary>Adds a data transfer handler on a supported input element.</summary>
    /// <param name="d">The input element.</param>
    /// <param name="routedEvent">The data transfer event.</param>
    /// <param name="handler">The handler to add.</param>
    private static void AddDataObjectHandler(DependencyObject d, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(d);
        if (d is UIElement visual)
        {
            visual.AddHandler(routedEvent, handler);
            return;
        }

        if (d is ContentElement content)
        {
            content.AddHandler(routedEvent, handler);
            return;
        }

        throw new ArgumentException($"The type '{d.GetType()}' is not an input element.");
    }

    /// <summary>Removes a data transfer handler on a supported input element.</summary>
    /// <param name="d">The input element.</param>
    /// <param name="routedEvent">The data transfer event.</param>
    /// <param name="handler">The handler to remove.</param>
    private static void RemoveDataObjectHandler(DependencyObject d, RoutedEvent routedEvent, Delegate handler)
    {
        ArgumentNullException.ThrowIfNull(d);
        if (d is UIElement visual)
        {
            visual.RemoveHandler(routedEvent, handler);
            return;
        }

        if (d is ContentElement content)
        {
            content.RemoveHandler(routedEvent, handler);
            return;
        }

        throw new ArgumentException($"The type '{d.GetType()}' is not an input element.");
    }
}
