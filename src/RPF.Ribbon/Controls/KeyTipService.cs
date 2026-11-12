// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Represents the key tip service.</summary>
public class KeyTipService
{
    /// <summary>Identifies the activating key tip routed event.</summary>
    public static readonly RoutedEvent ActivatingKeyTipEvent =
        EventManager.RegisterRoutedEvent("ActivatingKeyTip", RoutingStrategy.Bubble, typeof(ActivatingKeyTipEventHandler), typeof(KeyTipService));

    /// <summary>Identifies the is key tip scope dependency property.</summary>
    public static readonly DependencyProperty IsKeyTipScopeProperty = DependencyProperty.RegisterAttached("IsKeyTipScope", typeof(bool), typeof(KeyTipService));

    /// <summary>Identifies the key tip accessed routed event.</summary>
    public static readonly RoutedEvent KeyTipAccessedEvent =
        EventManager.RegisterRoutedEvent("KeyTipAccessed", RoutingStrategy.Bubble, typeof(KeyTipAccessedEventHandler), typeof(KeyTipService));

    /// <summary>Identifies the key tip dependency property.</summary>
    public static readonly DependencyProperty KeyTipProperty = DependencyProperty.RegisterAttached("KeyTip", typeof(string), typeof(KeyTipService));

    /// <summary>Identifies the key tip style dependency property.</summary>
    public static readonly DependencyProperty KeyTipStyleProperty = DependencyProperty.RegisterAttached("KeyTipStyle", typeof(Style), typeof(KeyTipService));

    /// <summary>Identifies the preview key tip accessed routed event.</summary>
    public static readonly RoutedEvent PreviewKeyTipAccessedEvent =
        EventManager.RegisterRoutedEvent("PreviewKeyTipAccessed", RoutingStrategy.Tunnel, typeof(KeyTipAccessedEventHandler), typeof(KeyTipService));

    /// <summary>Initializes a new instance of the <see cref="KeyTipService"/> class.</summary>
    internal KeyTipService()
    {
    }

    /// <summary>Performs the add activating key tip handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void AddActivatingKeyTipHandler(DependencyObject element, ActivatingKeyTipEventHandler handler) =>
        EventTarget(element).AddHandler(ActivatingKeyTipEvent, handler);

    /// <summary>Performs the add key tip accessed handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void AddKeyTipAccessedHandler(DependencyObject element, KeyTipAccessedEventHandler handler) => EventTarget(element).AddHandler(KeyTipAccessedEvent, handler);

    /// <summary>Performs the add preview key tip accessed handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void AddPreviewKeyTipAccessedHandler(DependencyObject element, KeyTipAccessedEventHandler handler) =>
        EventTarget(element).AddHandler(PreviewKeyTipAccessedEvent, handler);

    /// <summary>Performs the dismiss key tips operation.</summary>
    public static void DismissKeyTips() => throw new NotSupportedException("KeyTipService.DismissKeyTips is not implemented by RPF yet.");

    /// <summary>Gets the is key tip scope.</summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
    public static bool GetIsKeyTipScope(DependencyObject element) => (bool)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(IsKeyTipScopeProperty);

    /// <summary>Gets the key tip.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The string.</returns>
    public static string GetKeyTip(DependencyObject element) => (string)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(KeyTipProperty);

    /// <summary>Gets the key tip style.</summary>
    /// <param name="element">The element.</param>
    /// <returns>The style.</returns>
    public static Style GetKeyTipStyle(DependencyObject element) => (Style)(element ?? throw new ArgumentNullException(nameof(element))).GetValue(KeyTipStyleProperty);

    /// <summary>Performs the remove activating key tip handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveActivatingKeyTipHandler(DependencyObject element, ActivatingKeyTipEventHandler handler) =>
        EventTarget(element).RemoveHandler(ActivatingKeyTipEvent, handler);

    /// <summary>Performs the remove key tip accessed handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void RemoveKeyTipAccessedHandler(DependencyObject element, KeyTipAccessedEventHandler handler) =>
        EventTarget(element).RemoveHandler(KeyTipAccessedEvent, handler);

    /// <summary>Performs the remove preview key tip accessed handler operation.</summary>
    /// <param name="element">The element.</param>
    /// <param name="handler">The handler.</param>
    public static void RemovePreviewKeyTipAccessedHandler(DependencyObject element, KeyTipAccessedEventHandler handler) =>
        EventTarget(element).RemoveHandler(PreviewKeyTipAccessedEvent, handler);

    /// <summary>Sets the is key tip scope.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetIsKeyTipScope(DependencyObject element, bool value) =>
        (element ?? throw new ArgumentNullException(nameof(element))).SetValue(IsKeyTipScopeProperty, value);

    /// <summary>Sets the key tip.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetKeyTip(DependencyObject element, string value) => (element ?? throw new ArgumentNullException(nameof(element))).SetValue(KeyTipProperty, value);

    /// <summary>Sets the key tip style.</summary>
    /// <param name="element">The element.</param>
    /// <param name="value">The value.</param>
    public static void SetKeyTipStyle(DependencyObject element, Style value) => (element ?? throw new ArgumentNullException(nameof(element))).SetValue(KeyTipStyleProperty, value);

    /// <summary>Gets the element that owns routed event handlers for an attached event.</summary>
    /// <param name="element">The element to attach to.</param>
    /// <returns>The element as a routed event source.</returns>
    private static UIElement EventTarget(DependencyObject element) =>
        element as UIElement ?? throw new ArgumentException("The element must be a UIElement.", nameof(element));
}
