// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace RPF.Ribbon.Tests;

/// <summary>
/// A shown window with an adorner layer over a stack of elements, and the input a host stages for it: keys that go down and up and
/// text that is typed, each processed by the input manager the way WPF processes input, with the element it goes to as its source.
/// </summary>
internal sealed class KeyTipScene : IDisposable
{
    /// <summary>The width of the elements the key tips are placed at.</summary>
    internal const double TargetWidth = 60;

    /// <summary>The height of the elements the key tips are placed at.</summary>
    internal const double TargetHeight = 20;

    /// <summary>The width of the window.</summary>
    private const double WindowWidth = 400;

    /// <summary>The height of the window.</summary>
    private const double WindowHeight = 300;

    /// <summary>The flags that find the internal members of the service.</summary>
    private const BindingFlags Internal = BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

    /// <summary>Initializes a new instance of the <see cref="KeyTipScene"/> class and shows its window.</summary>
    /// <param name="children">The elements of the stack; the first one receives the input.</param>
    internal KeyTipScene(params UIElement[] children)
    {
        foreach (var child in children)
        {
            _ = Panel.Children.Add(child);
        }

        Decorator = new() { Child = Panel };
        Window = new() { Content = Decorator, Width = WindowWidth, Height = WindowHeight };
        Target = children.Length > 0 ? children[0] : Panel;
        Window.Show();
    }

    /// <summary>Gets the stage of key tip mode on this thread, read from the service by reflection because it is internal.</summary>
    internal static string State => Service.GetType().GetProperty(nameof(State), Internal)!.GetValue(Service)!.ToString()!;

    /// <summary>Gets the window.</summary>
    internal Window Window { get; }

    /// <summary>Gets the decorator whose adorner layer shows the key tips.</summary>
    internal AdornerDecorator Decorator { get; }

    /// <summary>Gets the stack of elements.</summary>
    internal StackPanel Panel { get; } = new();

    /// <summary>Gets or sets the element the input goes to, as the element with the keyboard focus would.</summary>
    internal UIElement Target { get; set; }

    /// <summary>Gets the texts of the key tips that are showing, sorted and separated by commas.</summary>
    internal string ShownKeyTips
    {
        get
        {
            List<string> texts = [];
            foreach (var child in LogicalTreeHelper.GetChildren(Decorator.AdornerLayer))
            {
                if (FindKeyTipOf(child) is { } keyTip)
                {
                    texts.Add(keyTip.Text);
                }
            }

            texts.Sort(StringComparer.Ordinal);
            return string.Join(',', texts);
        }
    }

    /// <summary>Gets the service of this thread, which is internal.</summary>
    private static object Service => typeof(KeyTipService).GetProperty("Current", Internal)!.GetValue(null)!;

    /// <summary>Leaves key tip mode and closes the window.</summary>
    public void Dispose()
    {
        KeyTipService.DismissKeyTips();
        Window.Close();
    }

    /// <summary>
    /// Runs the part of a test that works with a scene on a thread of its own. The dispatcher, the input manager and the key tip service
    /// belong to a thread, so the scene starts with fresh ones, and nothing an earlier test left queued on a shared thread reaches it.
    /// </summary>
    /// <typeparam name="T">The type of what the test reads from the scene.</typeparam>
    /// <param name="body">Creates the scene, drives it and reads the values to assert.</param>
    /// <returns>The values that were read.</returns>
    internal static Task<T> Run<T>(Func<T> body) =>
        Task.Factory.StartNew(body, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    /// <summary>Creates an element a key tip can be placed at: a button of a fixed size at the left of the stack.</summary>
    /// <param name="keyTip">The key tip of the button; null for a button without one.</param>
    /// <returns>The button.</returns>
    internal static Button CreateTarget(string? keyTip)
    {
        var button = new Button { Width = TargetWidth, Height = TargetHeight, HorizontalAlignment = HorizontalAlignment.Left };
        if (keyTip is not null)
        {
            KeyTipService.SetKeyTip(button, keyTip);
        }

        return button;
    }

    /// <summary>Runs the operations that are queued on the dispatcher of this thread.</summary>
    internal static void Pump()
    {
        var frame = new DispatcherFrame();
        _ = Dispatcher.CurrentDispatcher.BeginInvoke(() => frame.Continue = false, DispatcherPriority.Background);
        Dispatcher.PushFrame(frame);
    }

    /// <summary>Calls an internal static method of the service that takes an element and a value, such as the setter of an internal property.</summary>
    /// <param name="methodName">The name of the method.</param>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    internal static void SetInternal(string methodName, DependencyObject element, object? value) =>
        _ = typeof(KeyTipService).GetMethod(methodName, Internal)!.Invoke(null, [element, value]);

    /// <summary>
    /// Calls one of the internal methods of the service that add or remove a handler of its focus requests. The service keeps handlers
    /// weakly, so the caller keeps the delegate that is returned for as long as the handler is to stay.
    /// </summary>
    /// <param name="methodName">The name of the method.</param>
    /// <param name="handler">The handler: it gets the presentation source that asks, and answers whether it took the focus.</param>
    /// <returns>The delegate that was passed to the service.</returns>
    internal static Delegate ChangeFocusHandler(string methodName, Func<object, EventArgs, bool> handler)
    {
        var method = typeof(KeyTipService).GetMethod(methodName, Internal)!;
        var registered = Delegate.CreateDelegate(method.GetParameters()[0].ParameterType, handler.Target, handler.Method);
        _ = method.Invoke(Service, [registered]);
        return registered;
    }

    /// <summary>Stages a key that goes down: the tunneling event and then the bubbling one.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifier keys that are held, the key itself included.</param>
    /// <returns>True when the bubbling event was handled.</returns>
    internal bool Press(Key key, ModifierKeys modifiers = ModifierKeys.None) =>
        Stage(new(key, modifiers), Keyboard.PreviewKeyDownEvent, Keyboard.KeyDownEvent);

    /// <summary>Stages a key that goes up: the tunneling event and then the bubbling one.</summary>
    /// <param name="key">The key.</param>
    /// <param name="modifiers">The modifier keys that are still held.</param>
    /// <returns>True when the bubbling event was handled.</returns>
    internal bool Release(Key key, ModifierKeys modifiers = ModifierKeys.None) =>
        Stage(new(key, modifiers), Keyboard.PreviewKeyUpEvent, Keyboard.KeyUpEvent);

    /// <summary>Presses and releases the left Alt key, which enters key tip mode and shows the key tips.</summary>
    internal void TapAlt()
    {
        _ = Press(Key.LeftAlt, ModifierKeys.Alt);
        _ = Release(Key.LeftAlt);
    }

    /// <summary>Stages text that was typed.</summary>
    /// <param name="text">The text.</param>
    /// <returns>True when the text was handled.</returns>
    internal bool Type(string text) => Stage(new TextCompositionEventArgs(text), TextCompositionManager.PreviewTextInputEvent);

    /// <summary>Finds the key tip control that is showing at an element, after the layout of the window is up to date.</summary>
    /// <param name="adornedElement">The element the key tip is placed at.</param>
    /// <returns>The key tip control; null when the element shows none.</returns>
    internal KeyTipControl? FindKeyTip(UIElement adornedElement)
    {
        Window.UpdateLayout();
        return Decorator.AdornerLayer.GetAdorners(adornedElement) is [var adorner, ..] ? VisualTreeHelper.GetChild(adorner, 0) as KeyTipControl : null;
    }

    /// <summary>Finds the key tip control an adorner shows.</summary>
    /// <param name="child">A child of the adorner layer.</param>
    /// <returns>The key tip control; null when the child is no adorner of a key tip.</returns>
    private static KeyTipControl? FindKeyTipOf(object child) =>
        child is Adorner adorner && VisualTreeHelper.GetChildrenCount(adorner) > 0 ? VisualTreeHelper.GetChild(adorner, 0) as KeyTipControl : null;

    /// <summary>Stages input for the target.</summary>
    /// <param name="args">The input.</param>
    /// <param name="routedEvent">The event to raise.</param>
    /// <returns>True when the input was handled.</returns>
    private bool Stage(InputEventArgs args, RoutedEvent routedEvent)
    {
        args.RoutedEvent = routedEvent;
        args.Source = Target;
        _ = InputManager.Current.ProcessInput(args);
        return args.Handled;
    }

    /// <summary>Stages the tunneling event of a key and then its bubbling event, which starts out handled when the tunneling one was.</summary>
    /// <param name="preview">The key event, which is staged as the tunneling event.</param>
    /// <param name="previewEvent">The tunneling event.</param>
    /// <param name="bubbleEvent">The bubbling event.</param>
    /// <returns>True when the bubbling event was handled.</returns>
    private bool Stage(KeyEventArgs preview, RoutedEvent previewEvent, RoutedEvent bubbleEvent)
    {
        var handled = Stage(preview, previewEvent);
        var bubble = new KeyEventArgs(preview.Key, preview.Modifiers, preview.IsRepeat) { Handled = handled };
        return Stage(bubble, bubbleEvent);
    }
}
