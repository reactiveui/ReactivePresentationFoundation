// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Describes the implemented keyboard and routed-event input contract.</summary>
/// <remarks>This is a partial interface; the remaining mouse, stylus and focus members are pending.</remarks>
public interface IInputElement
{
#nullable disable annotations
    /// <summary>Occurs when a physical key is pressed.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.KeyEventHandler KeyDown;

    /// <summary>Occurs when a physical key is released.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.KeyEventHandler KeyUp;

    /// <summary>Occurs when text is committed.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.TextCompositionEventHandler TextInput;

    /// <summary>Occurs when wheel input bubbles through this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseWheelEventHandler MouseWheel;

    /// <summary>Occurs when wheel input tunnels through this element.</summary>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "Preserves the WPF input event delegate contract.")]
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "Preserves the WPF input event delegate contract.")]
    event Input.MouseWheelEventHandler PreviewMouseWheel;

    /// <summary>Gets whether this element is enabled.</summary>
    bool IsEnabled { get; }

    /// <summary>Gets whether this element holds keyboard focus.</summary>
    bool IsKeyboardFocused { get; }

    /// <summary>Gets whether this element is the remembered target of a logical focus scope.</summary>
    bool IsFocused { get; }

    /// <summary>Gets or sets whether keyboard focus is permitted.</summary>
    bool Focusable { get; set; }

    /// <summary>Requests keyboard focus.</summary>
    /// <returns>Whether this element received focus.</returns>
    bool Focus();

    /// <summary>Adds a typed routed-event handler.</summary>
    /// <param name="routedEvent">The event identity.</param>
    /// <param name="handler">The callback.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1716", Justification = "Preserves the WPF input method name.")]
    void AddHandler(RoutedEvent routedEvent, Delegate handler);

    /// <summary>Removes a typed routed-event handler.</summary>
    /// <param name="routedEvent">The event identity.</param>
    /// <param name="handler">The callback.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1716", Justification = "Preserves the WPF input method name.")]
    void RemoveHandler(RoutedEvent routedEvent, Delegate handler);

    /// <summary>Raises an event through the element's route.</summary>
    /// <param name="e">The routed event arguments.</param>
    [global::System.Diagnostics.CodeAnalysis.SuppressMessage("Naming", "CA1716", Justification = "Preserves the WPF input method name.")]
    void RaiseEvent(RoutedEventArgs e);
#nullable restore annotations
}
