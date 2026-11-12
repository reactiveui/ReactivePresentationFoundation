// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Represents the automation.</summary>
public static class Automation
{
    /// <summary>The content view condition value.</summary>
    public static readonly Condition ContentViewCondition;

    /// <summary>The control view condition value.</summary>
    public static readonly Condition ControlViewCondition;

    /// <summary>The raw view condition value.</summary>
    public static readonly Condition RawViewCondition;

    /// <summary>Performs the add automation event handler operation.</summary>
    /// <param name="eventId">The event id.</param>
    /// <param name="element">The element.</param>
    /// <param name="scope">The scope.</param>
    /// <param name="eventHandler">The event handler.</param>
    public static void AddAutomationEventHandler(AutomationEvent eventId, AutomationElement element, TreeScope scope, AutomationEventHandler eventHandler) =>
        throw new NotSupportedException("Automation.AddAutomationEventHandler is not implemented by RPF yet.");

    /// <summary>Performs the add automation focus changed event handler operation.</summary>
    /// <param name="eventHandler">The event handler.</param>
    public static void AddAutomationFocusChangedEventHandler(AutomationFocusChangedEventHandler eventHandler) =>
        throw new NotSupportedException("Automation.AddAutomationFocusChangedEventHandler is not implemented by RPF yet.");

    /// <summary>Performs the add automation property changed event handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="scope">The scope.</param>
    /// <param name="eventHandler">The event handler.</param>
    /// <param name="properties">The properties.</param>
    public static void AddAutomationPropertyChangedEventHandler(
        AutomationElement element,
        TreeScope scope,
        AutomationPropertyChangedEventHandler eventHandler,
        params AutomationProperty[] properties) =>
        throw new NotSupportedException("Automation.AddAutomationPropertyChangedEventHandler is not implemented by RPF yet.");

    /// <summary>Performs the add structure changed event handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="scope">The scope.</param>
    /// <param name="eventHandler">The event handler.</param>
    public static void AddStructureChangedEventHandler(AutomationElement element, TreeScope scope, StructureChangedEventHandler eventHandler) =>
        throw new NotSupportedException("Automation.AddStructureChangedEventHandler is not implemented by RPF yet.");

    /// <summary>Performs the compare operation.</summary>
    /// <param name="runtimeId1">The runtime id1.</param>
    /// <param name="runtimeId2">The runtime id2.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool Compare(int[] runtimeId1, int[] runtimeId2) => throw new NotSupportedException("Automation.Compare is not implemented by RPF yet.");

    /// <summary>Performs the compare operation.</summary>
    /// <param name="el1">The el1.</param>
    /// <param name="el2">The el2.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool Compare(AutomationElement el1, AutomationElement el2) => throw new NotSupportedException("Automation.Compare is not implemented by RPF yet.");

    /// <summary>Performs the pattern name operation.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The string.</returns>
    public static string PatternName(AutomationPattern pattern) => throw new NotSupportedException("Automation.PatternName is not implemented by RPF yet.");

    /// <summary>Performs the property name operation.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The string.</returns>
    public static string PropertyName(AutomationProperty property) => throw new NotSupportedException("Automation.PropertyName is not implemented by RPF yet.");

    /// <summary>Performs the remove all event handlers operation.</summary>
    public static void RemoveAllEventHandlers() => throw new NotSupportedException("Automation.RemoveAllEventHandlers is not implemented by RPF yet.");

    /// <summary>Performs the remove automation event handler operation.</summary>
    /// <param name="eventId">The event id.</param>
    /// <param name="element">The element.</param>
    /// <param name="eventHandler">The event handler.</param>
    public static void RemoveAutomationEventHandler(AutomationEvent eventId, AutomationElement element, AutomationEventHandler eventHandler) =>
        throw new NotSupportedException("Automation.RemoveAutomationEventHandler is not implemented by RPF yet.");

    /// <summary>Performs the remove automation focus changed event handler operation.</summary>
    /// <param name="eventHandler">The event handler.</param>
    public static void RemoveAutomationFocusChangedEventHandler(AutomationFocusChangedEventHandler eventHandler) =>
        throw new NotSupportedException("Automation.RemoveAutomationFocusChangedEventHandler is not implemented by RPF yet.");

    /// <summary>Performs the remove automation property changed event handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="eventHandler">The event handler.</param>
    public static void RemoveAutomationPropertyChangedEventHandler(AutomationElement element, AutomationPropertyChangedEventHandler eventHandler) =>
        throw new NotSupportedException("Automation.RemoveAutomationPropertyChangedEventHandler is not implemented by RPF yet.");

    /// <summary>Performs the remove structure changed event handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="eventHandler">The event handler.</param>
    public static void RemoveStructureChangedEventHandler(AutomationElement element, StructureChangedEventHandler eventHandler) =>
        throw new NotSupportedException("Automation.RemoveStructureChangedEventHandler is not implemented by RPF yet.");
}
