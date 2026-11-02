// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Coordinates the start, update and completion of text compositions and raises their routed events.</summary>
public sealed class TextCompositionManager : Threading.DispatcherObject
{
    /// <summary>Identifies the tunneling event raised before text is input.</summary>
    public static readonly RoutedEvent PreviewTextInputEvent =
        EventManager.RegisterRoutedEvent(
            "PreviewTextInput",
            RoutingStrategy.Tunnel,
            typeof(TextCompositionEventHandler),
            typeof(TextCompositionManager));

    /// <summary>Identifies the tunneling event raised before a composition starts.</summary>
    public static readonly RoutedEvent PreviewTextInputStartEvent =
        EventManager.RegisterRoutedEvent(
            "PreviewTextInputStart",
            RoutingStrategy.Tunnel,
            typeof(TextCompositionEventHandler),
            typeof(TextCompositionManager));

    /// <summary>Identifies the tunneling event raised before a composition is updated.</summary>
    public static readonly RoutedEvent PreviewTextInputUpdateEvent =
        EventManager.RegisterRoutedEvent(
            "PreviewTextInputUpdate",
            RoutingStrategy.Tunnel,
            typeof(TextCompositionEventHandler),
            typeof(TextCompositionManager));

    /// <summary>Identifies the bubbling event raised when text is input.</summary>
    public static readonly RoutedEvent TextInputEvent = UIElement.TextInputEvent;

    /// <summary>Identifies the bubbling event raised when a composition starts.</summary>
    public static readonly RoutedEvent TextInputStartEvent =
        EventManager.RegisterRoutedEvent(
            "TextInputStart",
            RoutingStrategy.Bubble,
            typeof(TextCompositionEventHandler),
            typeof(TextCompositionManager));

    /// <summary>Identifies the bubbling event raised when a composition is updated.</summary>
    public static readonly RoutedEvent TextInputUpdateEvent =
        EventManager.RegisterRoutedEvent(
            "TextInputUpdate",
            RoutingStrategy.Bubble,
            typeof(TextCompositionEventHandler),
            typeof(TextCompositionManager));

    /// <summary>Initializes a new instance of the <see cref="TextCompositionManager"/> class.</summary>
    internal TextCompositionManager()
    {
    }

    /// <summary>Adds a handler for the tunneling text input event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewTextInputHandler(DependencyObject element, TextCompositionEventHandler handler) => AddHandler(element, PreviewTextInputEvent, handler);

    /// <summary>Removes a handler for the tunneling text input event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewTextInputHandler(DependencyObject element, TextCompositionEventHandler handler) => RemoveHandler(element, PreviewTextInputEvent, handler);

    /// <summary>Adds a handler for the tunneling composition start event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewTextInputStartHandler(DependencyObject element, TextCompositionEventHandler handler) => AddHandler(element, PreviewTextInputStartEvent, handler);

    /// <summary>Removes a handler for the tunneling composition start event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewTextInputStartHandler(DependencyObject element, TextCompositionEventHandler handler) => RemoveHandler(element, PreviewTextInputStartEvent, handler);

    /// <summary>Adds a handler for the tunneling composition update event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddPreviewTextInputUpdateHandler(DependencyObject element, TextCompositionEventHandler handler) => AddHandler(element, PreviewTextInputUpdateEvent, handler);

    /// <summary>Removes a handler for the tunneling composition update event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemovePreviewTextInputUpdateHandler(DependencyObject element, TextCompositionEventHandler handler) => RemoveHandler(element, PreviewTextInputUpdateEvent, handler);

    /// <summary>Adds a handler for the bubbling text input event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddTextInputHandler(DependencyObject element, TextCompositionEventHandler handler) => AddHandler(element, TextInputEvent, handler);

    /// <summary>Removes a handler for the bubbling text input event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveTextInputHandler(DependencyObject element, TextCompositionEventHandler handler) => RemoveHandler(element, TextInputEvent, handler);

    /// <summary>Adds a handler for the bubbling composition start event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddTextInputStartHandler(DependencyObject element, TextCompositionEventHandler handler) => AddHandler(element, TextInputStartEvent, handler);

    /// <summary>Removes a handler for the bubbling composition start event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveTextInputStartHandler(DependencyObject element, TextCompositionEventHandler handler) => RemoveHandler(element, TextInputStartEvent, handler);

    /// <summary>Adds a handler for the bubbling composition update event of an element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="handler">The handler to add.</param>
    public static void AddTextInputUpdateHandler(DependencyObject element, TextCompositionEventHandler handler) => AddHandler(element, TextInputUpdateEvent, handler);

    /// <summary>Removes a handler for the bubbling composition update event of an element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="handler">The handler to remove.</param>
    public static void RemoveTextInputUpdateHandler(DependencyObject element, TextCompositionEventHandler handler) => RemoveHandler(element, TextInputUpdateEvent, handler);

    /// <summary>Starts a composition and raises its preview and start events.</summary>
    /// <param name="composition">The composition to start.</param>
    /// <returns>Whether the composition started, which is false when a preview handler cancels it.</returns>
    public static bool StartComposition(TextComposition composition)
    {
        ArgumentNullException.ThrowIfNull(composition);
        return RaiseComposition(composition, PreviewTextInputStartEvent, TextInputStartEvent);
    }

    /// <summary>Updates a composition and raises its preview and update events.</summary>
    /// <param name="composition">The composition to update.</param>
    /// <returns>Whether the update was applied, which is false when a preview handler cancels it.</returns>
    public static bool UpdateComposition(TextComposition composition)
    {
        ArgumentNullException.ThrowIfNull(composition);
        return RaiseComposition(composition, PreviewTextInputUpdateEvent, TextInputUpdateEvent);
    }

    /// <summary>Completes a composition and raises its preview and text input events.</summary>
    /// <param name="composition">The composition to complete.</param>
    /// <returns>Whether the text was input, which is false when a preview handler cancels it.</returns>
    public static bool CompleteComposition(TextComposition composition)
    {
        ArgumentNullException.ThrowIfNull(composition);
        return RaiseComposition(composition, PreviewTextInputEvent, TextInputEvent);
    }

    /// <summary>Raises a preview event and, when it is not handled, the matching bubbling event.</summary>
    /// <param name="composition">The composition that the events describe.</param>
    /// <param name="previewEvent">The tunneling event.</param>
    /// <param name="bubbleEvent">The bubbling event.</param>
    /// <returns>Whether the bubbling event was not handled.</returns>
    private static bool RaiseComposition(TextComposition composition, RoutedEvent previewEvent, RoutedEvent bubbleEvent)
    {
        var device = composition.InputManager.PrimaryKeyboardDevice;
        var preview = new TextCompositionEventArgs(device, composition) { RoutedEvent = previewEvent };
        RaiseOn(composition.Source, preview);
        var bubble = new TextCompositionEventArgs(device, composition) { RoutedEvent = bubbleEvent, Handled = preview.Handled };
        RaiseOn(composition.Source, bubble);
        return !preview.Handled;
    }

    /// <summary>Raises a routed event on an element that can receive routed events.</summary>
    /// <param name="element">The element to raise the event on, or null.</param>
    /// <param name="args">The event data.</param>
    private static void RaiseOn(IInputElement element, RoutedEventArgs args)
    {
        if (element is UIElement target)
        {
            target.RaiseEvent(args);
            return;
        }

        (element as ContentElement)?.RaiseEvent(args);
    }

    /// <summary>Adds a handler for a routed event on an input element.</summary>
    /// <param name="element">The element to observe.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler to add.</param>
    private static void AddHandler(DependencyObject element, RoutedEvent routedEvent, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).AddHandler(routedEvent, handler);
    }

    /// <summary>Removes a handler for a routed event on an input element.</summary>
    /// <param name="element">The observed element.</param>
    /// <param name="routedEvent">The routed event.</param>
    /// <param name="handler">The handler to remove.</param>
    private static void RemoveHandler(DependencyObject element, RoutedEvent routedEvent, TextCompositionEventHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        RequireInputElement(element).RemoveHandler(routedEvent, handler);
    }

    /// <summary>Requires the element to receive input events.</summary>
    /// <param name="element">The element to check.</param>
    /// <returns>The element as an input element.</returns>
    private static IInputElement RequireInputElement(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return element as IInputElement ?? throw new ArgumentException("The element must be an input element.", nameof(element));
    }
}

#nullable restore annotations
