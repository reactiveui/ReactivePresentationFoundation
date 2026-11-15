// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/UIAutomation/UIAutomationClient/System/Windows/Automation/Automation.cs.
using MS.Internal.Automation;

namespace System.Windows.Automation;

#nullable disable annotations

/// <summary>Provides the helpers of the automation client: views of the tree, comparison, names and event handlers.</summary>
public static class Automation
{
    /// <summary>The condition that describes the raw view: every element.</summary>
    public static readonly Condition RawViewCondition = Condition.TrueCondition;

    /// <summary>The condition that describes the control view: the elements that are control elements.</summary>
    public static readonly Condition ControlViewCondition = new NotCondition(new PropertyCondition(AutomationElement.IsControlElementProperty, false));

    /// <summary>The condition that describes the content view: the elements that are control and content elements.</summary>
    public static readonly Condition ContentViewCondition = new NotCondition(
        new OrCondition(new PropertyCondition(AutomationElement.IsControlElementProperty, false), new PropertyCondition(AutomationElement.IsContentElementProperty, false)));

    /// <summary>Compares two runtime identifiers.</summary>
    /// <param name="runtimeId1">The first identifier.</param>
    /// <param name="runtimeId2">The second identifier.</param>
    /// <returns>True when the identifiers are equal.</returns>
    public static bool Compare(int[] runtimeId1, int[] runtimeId2)
    {
        ArgumentNullException.ThrowIfNull(runtimeId1);
        ArgumentNullException.ThrowIfNull(runtimeId2);
        return runtimeId1.AsSpan().SequenceEqual(runtimeId2);
    }

    /// <summary>Compares two elements by their runtime identifiers.</summary>
    /// <param name="el1">The first element.</param>
    /// <param name="el2">The second element.</param>
    /// <returns>True when they represent the same user interface element.</returns>
    public static bool Compare(AutomationElement el1, AutomationElement el2)
    {
        ArgumentNullException.ThrowIfNull(el1);
        ArgumentNullException.ThrowIfNull(el2);
        return Compare(el1.GetRuntimeId(), el2.GetRuntimeId());
    }

    /// <summary>Gets the name of a pattern, such as Invoke.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <returns>The name.</returns>
    public static string PatternName(AutomationPattern pattern)
    {
        ArgumentNullException.ThrowIfNull(pattern);
        var name = pattern.ProgrammaticName;
        return name.Substring(0, name.IndexOf("PatternIdentifiers.", StringComparison.Ordinal));
    }

    /// <summary>Gets the name of a property, such as Name.</summary>
    /// <param name="property">The property.</param>
    /// <returns>The name.</returns>
    public static string PropertyName(AutomationProperty property)
    {
        ArgumentNullException.ThrowIfNull(property);
        var name = property.ProgrammaticName;
        var full = name.Substring(name.IndexOf('.', StringComparison.Ordinal) + 1);
        return full.Substring(0, full.Length - "Property".Length);
    }

    /// <summary>Registers a handler of an automation event of an element and the part of the tree around it.</summary>
    /// <param name="eventId">The event.</param>
    /// <param name="element">The element the scope is relative to.</param>
    /// <param name="scope">The part of the tree to listen to.</param>
    /// <param name="eventHandler">The handler, which is called on the thread that raised the event.</param>
    public static void AddAutomationEventHandler(AutomationEvent eventId, AutomationElement element, TreeScope scope, AutomationEventHandler eventHandler)
    {
        ArgumentNullException.ThrowIfNull(eventId);
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(eventHandler);
        if (eventId.Id == AutomationElement.AutomationFocusChangedEvent.Id
            || eventId.Id == AutomationElement.StructureChangedEvent.Id
            || eventId.Id == AutomationElement.AutomationPropertyChangedEvent.Id)
        {
            throw new ArgumentException("Use the method specific to focus, structure and property changed events.", nameof(eventId));
        }

        if (eventId.Id == WindowPattern.WindowClosedEvent.Id)
        {
            ValidateWindowClosed(element, scope);
        }

        ValidateScope(scope);
        ClientEventManager.Add(new(EventKind.Automation, eventId, element, scope, eventHandler, null));
    }

    /// <summary>Registers a handler of focus changes.</summary>
    /// <param name="eventHandler">The handler, which is called on the thread that raised the event.</param>
    public static void AddAutomationFocusChangedEventHandler(AutomationFocusChangedEventHandler eventHandler)
    {
        ArgumentNullException.ThrowIfNull(eventHandler);
        ClientEventManager.Add(new(EventKind.Focus, AutomationElement.AutomationFocusChangedEvent, null, TreeScope.Subtree, eventHandler, null));
    }

    /// <summary>Registers a handler of changes of properties of an element and the part of the tree around it.</summary>
    /// <param name="element">The element the scope is relative to.</param>
    /// <param name="scope">The part of the tree to listen to.</param>
    /// <param name="eventHandler">The handler, which is called on the thread that raised the event.</param>
    /// <param name="properties">The properties to listen to.</param>
    public static void AddAutomationPropertyChangedEventHandler(
        AutomationElement element,
        TreeScope scope,
        AutomationPropertyChangedEventHandler eventHandler,
        params AutomationProperty[] properties)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(eventHandler);
        ArgumentNullException.ThrowIfNull(properties);
        if (properties.Length == 0)
        {
            throw new ArgumentException("At least one property is needed.", nameof(properties));
        }

        for (var index = 0; index < properties.Length; index++)
        {
            ArgumentNullException.ThrowIfNull(properties[index], nameof(properties));
        }

        ValidateScope(scope);
        ClientEventManager.Add(new(EventKind.Property, AutomationElement.AutomationPropertyChangedEvent, element, scope, eventHandler, (AutomationProperty[])properties.Clone()));
    }

    /// <summary>Registers a handler of changes of the structure of an element and the part of the tree around it.</summary>
    /// <param name="element">The element the scope is relative to.</param>
    /// <param name="scope">The part of the tree to listen to.</param>
    /// <param name="eventHandler">The handler, which is called on the thread that raised the event.</param>
    public static void AddStructureChangedEventHandler(AutomationElement element, TreeScope scope, StructureChangedEventHandler eventHandler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(eventHandler);
        ValidateScope(scope);
        ClientEventManager.Add(new(EventKind.Structure, AutomationElement.StructureChangedEvent, element, scope, eventHandler, null));
    }

    /// <summary>Removes every handler this client registered.</summary>
    public static void RemoveAllEventHandlers() => ClientEventManager.Clear();

    /// <summary>Removes a handler of an automation event.</summary>
    /// <param name="eventId">The event.</param>
    /// <param name="element">The element the handler was registered for.</param>
    /// <param name="eventHandler">The handler.</param>
    public static void RemoveAutomationEventHandler(AutomationEvent eventId, AutomationElement element, AutomationEventHandler eventHandler)
    {
        ArgumentNullException.ThrowIfNull(eventId);
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(eventHandler);
        ClientEventManager.Remove(EventKind.Automation, eventId, element, eventHandler);
    }

    /// <summary>Removes a handler of focus changes.</summary>
    /// <param name="eventHandler">The handler.</param>
    public static void RemoveAutomationFocusChangedEventHandler(AutomationFocusChangedEventHandler eventHandler)
    {
        ArgumentNullException.ThrowIfNull(eventHandler);
        ClientEventManager.Remove(EventKind.Focus, null, null, eventHandler);
    }

    /// <summary>Removes a handler of property changes.</summary>
    /// <param name="element">The element the handler was registered for.</param>
    /// <param name="eventHandler">The handler.</param>
    public static void RemoveAutomationPropertyChangedEventHandler(AutomationElement element, AutomationPropertyChangedEventHandler eventHandler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(eventHandler);
        ClientEventManager.Remove(EventKind.Property, null, element, eventHandler);
    }

    /// <summary>Removes a handler of structure changes.</summary>
    /// <param name="element">The element the handler was registered for.</param>
    /// <param name="eventHandler">The handler.</param>
    public static void RemoveStructureChangedEventHandler(AutomationElement element, StructureChangedEventHandler eventHandler)
    {
        ArgumentNullException.ThrowIfNull(element);
        ArgumentNullException.ThrowIfNull(eventHandler);
        ClientEventManager.Remove(EventKind.Structure, null, element, eventHandler);
    }

    /// <summary>Throws when the scope does not apply to the window closed event.</summary>
    /// <remarks>Below the root it needs the descendants; elsewhere it needs element, ancestors and descendants together, or the element alone when it is a window.</remarks>
    /// <param name="element">The element.</param>
    /// <param name="scope">The scope.</param>
    private static void ValidateWindowClosed(AutomationElement element, TreeScope scope)
    {
        const TreeScope All = TreeScope.Ancestors | TreeScope.Element | TreeScope.Descendants;
        var valid = Compare(element, AutomationElement.RootElement)
            ? (scope & TreeScope.Descendants) == TreeScope.Descendants
            : (scope & All) == All || ((scope & TreeScope.Element) == TreeScope.Element && element.TryGetCurrentPattern(WindowPattern.Pattern, out _));
        if (valid)
        {
            return;
        }

        throw new ArgumentException("The scope does not apply to the window closed event.", nameof(scope));
    }

    /// <summary>Throws when a scope is empty or has bits that no member of <see cref="TreeScope"/> has.</summary>
    /// <param name="scope">The scope.</param>
    private static void ValidateScope(TreeScope scope)
    {
        if (scope != 0 && (scope & ~(TreeScope.Subtree | TreeScope.Parent | TreeScope.Ancestors)) == 0)
        {
            return;
        }

        throw new ArgumentException("The scope must combine the members of TreeScope.", nameof(scope));
    }
}
