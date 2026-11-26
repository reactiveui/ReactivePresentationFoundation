// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/TextCompositionManager.cs.
namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Coordinates the start, update and completion of text compositions and raises their routed events.</summary>
public sealed partial class TextCompositionManager : Threading.DispatcherObject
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

    /// <summary>Stores the input manager whose pipeline this manager completes the composition routes for.</summary>
    private readonly InputManager _inputManager;

    /// <summary>Initializes a new instance of the <see cref="TextCompositionManager"/> class.</summary>
    /// <param name="inputManager">The input manager whose pipeline the manager follows.</param>
    private TextCompositionManager(InputManager inputManager) => _inputManager = inputManager;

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
    /// <returns>Whether a handler marked the start events as handled.</returns>
    public static bool StartComposition(TextComposition composition) => UnsafeStartComposition(composition);

    /// <summary>Updates a composition and raises its preview and update events.</summary>
    /// <param name="composition">The composition to update.</param>
    /// <returns>Whether a handler marked the update events as handled.</returns>
    public static bool UpdateComposition(TextComposition composition) => UnsafeUpdateComposition(composition);

    /// <summary>Completes a composition and raises its preview and text input events.</summary>
    /// <param name="composition">The composition to complete.</param>
    /// <returns>Whether a handler marked the text input events as handled.</returns>
    public static bool CompleteComposition(TextComposition composition) => UnsafeCompleteComposition(composition);

    /// <summary>Starts a composition, which routes the preview start event first.</summary>
    /// <param name="composition">The composition to start.</param>
    /// <returns>Whether the input was handled.</returns>
    private static bool UnsafeStartComposition(TextComposition composition)
    {
        ArgumentNullException.ThrowIfNull(composition);
        RequireInputManager(composition);
        if (composition.Stage != TextCompositionStage.None)
        {
            throw new ArgumentException("'composition' has already started.", nameof(composition));
        }

        composition.Stage = TextCompositionStage.Started;
        return ProcessComposition(composition, PreviewTextInputStartEvent);
    }

    /// <summary>Updates a composition, which routes the preview update event first.</summary>
    /// <param name="composition">The composition to update.</param>
    /// <returns>Whether the input was handled.</returns>
    private static bool UnsafeUpdateComposition(TextComposition composition)
    {
        ArgumentNullException.ThrowIfNull(composition);
        RequireInputManager(composition);
        RequireStarted(composition);
        return ProcessComposition(composition, PreviewTextInputUpdateEvent);
    }

    /// <summary>Completes a composition, which routes the preview text input event first.</summary>
    /// <param name="composition">The composition to complete.</param>
    /// <returns>Whether the input was handled.</returns>
    private static bool UnsafeCompleteComposition(TextComposition composition)
    {
        ArgumentNullException.ThrowIfNull(composition);
        RequireInputManager(composition);
        RequireStarted(composition);
        composition.Stage = TextCompositionStage.Done;
        return ProcessComposition(composition, PreviewTextInputEvent);
    }

    /// <summary>Requires the composition to have an input manager.</summary>
    /// <param name="composition">The composition to check.</param>
    private static void RequireInputManager(TextComposition composition) =>
        _ = composition.InputManager ?? throw new ArgumentException("'composition' does not have a valid InputManager.", nameof(composition));

    /// <summary>Requires the composition to have started and not to have finished.</summary>
    /// <param name="composition">The composition to check.</param>
    private static void RequireStarted(TextComposition composition)
    {
        if (composition.Stage == TextCompositionStage.None)
        {
            throw new ArgumentException("'composition' has not yet started.", nameof(composition));
        }

        _ = composition.Stage == TextCompositionStage.Done ? throw new ArgumentException("'composition' has already finished.", nameof(composition)) : 0;
    }

    /// <summary>Stages the first event of a composition step in the input pipeline of its input manager.</summary>
    /// <param name="composition">The composition that the event describes.</param>
    /// <param name="routedEvent">The preview event that starts the step.</param>
    /// <returns>Whether any event of the step was handled.</returns>
    private static bool ProcessComposition(TextComposition composition, RoutedEvent routedEvent)
    {
        var args = new TextCompositionEventArgs(composition.InputDevice, composition) { RoutedEvent = routedEvent, Source = composition.Source };
        return composition.InputManager.ProcessInputHandled(args);
    }

    /// <summary>Returns the bubbling event that follows a preview composition event.</summary>
    /// <param name="routedEvent">The routed event that was just routed.</param>
    /// <returns>The bubbling event that follows it, or null when the event is not a preview composition event.</returns>
    private static RoutedEvent BubbleEventFor(RoutedEvent routedEvent)
    {
        if (ReferenceEquals(routedEvent, PreviewTextInputStartEvent))
        {
            return TextInputStartEvent;
        }

        if (ReferenceEquals(routedEvent, PreviewTextInputUpdateEvent))
        {
            return TextInputUpdateEvent;
        }

        return ReferenceEquals(routedEvent, PreviewTextInputEvent) ? TextInputEvent : null;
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

    /// <summary>Stages the bubbling event that follows an unhandled preview composition event, and completes automatic compositions.</summary>
    /// <param name="sender">The input manager.</param>
    /// <param name="e">The staged input that was just routed.</param>
    private void PostProcessInput(object sender, ProcessInputEventArgs e)
    {
        if (e.StagingItem.Input is KeyEventArgs { RoutedEvent: var keyRoute } keyArgs && ReferenceEquals(keyRoute, Keyboard.KeyUpEvent))
        {
            PostProcessKeyUp(keyArgs);
            return;
        }

        if (e.StagingItem.Input is not TextCompositionEventArgs textArgs || textArgs.Handled)
        {
            return;
        }

        var routedEvent = textArgs.RoutedEvent;
        var bubbleEvent = BubbleEventFor(routedEvent);
        if (bubbleEvent is not null)
        {
            var text = new TextCompositionEventArgs(textArgs.Device, textArgs.TextComposition) { RoutedEvent = bubbleEvent, Source = textArgs.TextComposition.Source };
            _ = e.PushInput(text, e.StagingItem);
            return;
        }

        if (ReferenceEquals(routedEvent, TextInputUpdateEvent))
        {
            PostProcessTextInputUpdate(textArgs);
            return;
        }

        textArgs.Handled = ReferenceEquals(routedEvent, TextInputStartEvent) && textArgs.TextComposition.AutoComplete == TextCompositionAutoComplete.On &&
            UnsafeCompleteComposition(textArgs.TextComposition);
    }
}

#nullable restore annotations
