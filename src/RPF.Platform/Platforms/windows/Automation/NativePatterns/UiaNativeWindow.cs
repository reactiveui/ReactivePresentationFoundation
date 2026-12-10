// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Windows.Automation;
using System.Windows.Automation.Provider;

namespace RPF.Platform.Windows;

/// <summary>A managed <see cref="IWindowProvider"/> over a native <c>IWindowProvider</c>.</summary>
/// <param name="pattern">The native pattern.</param>
internal sealed class UiaNativeWindow(UiaNativePattern pattern) : IWindowProvider
{
    /// <summary>The slot of <c>IWindowProvider::SetVisualState</c>.</summary>
    private const int StateSlot = 3;

    /// <summary>The slot of <c>IWindowProvider::Close</c>.</summary>
    private const int CloseSlot = 4;

    /// <summary>The slot of <c>IWindowProvider::WaitForInputIdle</c>.</summary>
    private const int IdleSlot = 5;

    /// <summary>The slot of <c>IWindowProvider::get_CanMaximize</c>.</summary>
    private const int MaximizableSlot = 6;

    /// <summary>The slot of <c>IWindowProvider::get_CanMinimize</c>.</summary>
    private const int MinimizableSlot = 7;

    /// <summary>The slot of <c>IWindowProvider::get_IsModal</c>.</summary>
    private const int ModalSlot = 8;

    /// <summary>The slot of <c>IWindowProvider::get_WindowVisualState</c>.</summary>
    private const int VisualStateSlot = 9;

    /// <summary>The slot of <c>IWindowProvider::get_WindowInteractionState</c>.</summary>
    private const int InteractionSlot = 10;

    /// <summary>The slot of <c>IWindowProvider::get_IsTopmost</c>.</summary>
    private const int TopmostSlot = 11;

    /// <inheritdoc/>
    public bool Maximizable => pattern.GetBool(MaximizableSlot);

    /// <inheritdoc/>
    public bool Minimizable => pattern.GetBool(MinimizableSlot);

    /// <inheritdoc/>
    public bool IsModal => pattern.GetBool(ModalSlot);

    /// <inheritdoc/>
    public WindowVisualState VisualState => (WindowVisualState)pattern.GetInt(VisualStateSlot);

    /// <inheritdoc/>
    public WindowInteractionState InteractionState => (WindowInteractionState)pattern.GetInt(InteractionSlot);

    /// <inheritdoc/>
    public bool IsTopmost => pattern.GetBool(TopmostSlot);

    /// <inheritdoc/>
    public void SetVisualState(WindowVisualState state) => pattern.CallInt(StateSlot, (int)state);

    /// <inheritdoc/>
    public void Close() => pattern.Call(CloseSlot);

    /// <inheritdoc/>
    public bool WaitForInputIdle(int milliseconds) => pattern.GetBoolWith(IdleSlot, milliseconds);
}
