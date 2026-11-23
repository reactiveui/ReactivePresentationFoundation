// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;

namespace System.Windows.Input;

#nullable disable annotations

/// <summary>Coordinates the input pipeline of the current thread, including menu mode and the primary devices.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "RCS1159", Justification = "WPF exposes custom input pipeline delegates that must keep their canonical names.")]
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2304", Justification = "WPF exposes custom input pipeline delegates that must keep their canonical names.")]
public sealed partial class InputManager : Threading.DispatcherObject
{
    /// <summary>Stores the input manager for the current thread.</summary>
    [ThreadStatic]
    private static InputManager _current;

    /// <summary>Stores the menu sites in the order that menu mode was entered.</summary>
    private readonly Stack<PresentationSource> _menuSites = new();

    /// <summary>Stores the operation that raises <see cref="HitTestInvalidatedAsync"/>, or null when none is queued.</summary>
    private Threading.DispatcherOperation _hitTestInvalidatedAsyncOperation;

    /// <summary>Initializes a new instance of the <see cref="InputManager"/> class.</summary>
    private InputManager()
    {
    }

    /// <summary>Occurs when the first menu site enters menu mode.</summary>
    public event EventHandler EnterMenuMode;

    /// <summary>Occurs, after layout and at an input priority, when the result of a hit test may have changed.</summary>
    public event EventHandler HitTestInvalidatedAsync;

    /// <summary>Occurs when the last menu site leaves menu mode.</summary>
    public event EventHandler LeaveMenuMode;

    /// <summary>Occurs after an input item is processed, to notify observers.</summary>
    public event NotifyInputEventHandler PostNotifyInput;

    /// <summary>Occurs after an input item is routed.</summary>
    public event ProcessInputEventHandler PostProcessInput;

    /// <summary>Occurs before an input item is processed, to notify observers.</summary>
    public event NotifyInputEventHandler PreNotifyInput;

    /// <summary>Occurs before an input item is routed, and can cancel it.</summary>
    public event PreProcessInputEventHandler PreProcessInput;

    /// <summary>Gets the input manager for the current thread.</summary>
    public static InputManager Current => _current ??= Create();

    /// <summary>Gets the input providers registered with the manager, which is empty until a provider is registered.</summary>
    public ICollection InputProviders { get; } = new List<object>();

    /// <summary>Gets whether a menu site is currently in menu mode.</summary>
    public bool IsInMenuMode => _menuSites.Count > 0;

    /// <summary>Gets the device that produced the most recent input.</summary>
    public InputDevice MostRecentInputDevice => Keyboard.MostRecentInputWasKeyboard ? Keyboard.PrimaryDevice : Mouse.PrimaryDevice;

    /// <summary>Gets the primary keyboard device.</summary>
    public KeyboardDevice PrimaryKeyboardDevice => Keyboard.PrimaryDevice;

    /// <summary>Gets the primary mouse device.</summary>
    public MouseDevice PrimaryMouseDevice => Mouse.PrimaryDevice;

    /// <summary>Enters menu mode for a menu site.</summary>
    /// <param name="menuSite">The presentation source that hosts the menu.</param>
    public void PushMenuMode(PresentationSource menuSite)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(menuSite);
        var wasInMenuMode = IsInMenuMode;
        _menuSites.Push(menuSite);
        if (wasInMenuMode)
        {
            return;
        }

        EnterMenuMode?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Leaves menu mode for the innermost menu site.</summary>
    /// <param name="menuSite">The presentation source that hosts the menu.</param>
    /// <exception cref="InvalidOperationException">The menu site is not the innermost menu site.</exception>
    public void PopMenuMode(PresentationSource menuSite)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(menuSite);
        if (!IsInMenuMode || !ReferenceEquals(_menuSites.Peek(), menuSite))
        {
            throw new InvalidOperationException("The menu site is not the innermost menu site.");
        }

        _ = _menuSites.Pop();
        if (IsInMenuMode)
        {
            return;
        }

        LeaveMenuMode?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Processes an input event through the pipeline and routes it to its target.</summary>
    /// <param name="input">The input event to process.</param>
    /// <returns>Whether the input was processed rather than cancelled.</returns>
    public bool ProcessInput(InputEventArgs input)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(input);
        var handled = false;
        return ProcessItem(new(input), ref handled);
    }

    /// <summary>Tells the input manager of the current thread, if there is one, that a hit-test result may have changed.</summary>
    internal static void SafeCurrentNotifyHitTestInvalidated() => _current?.NotifyHitTestInvalidated();

    /// <summary>Processes an input event through the pipeline, including the inputs the pipeline stages behind it.</summary>
    /// <param name="input">The input event to process.</param>
    /// <returns>Whether the input or any input staged behind it was handled.</returns>
    internal bool ProcessInputHandled(InputEventArgs input)
    {
        VerifyAccess();
        ArgumentNullException.ThrowIfNull(input);
        var handled = false;
        _ = ProcessItem(new(input), ref handled);
        return handled;
    }

    /// <summary>Queues the raising of <see cref="HitTestInvalidatedAsync"/> once, below the priority of input, so that a result that keeps changing cannot starve input.</summary>
    internal void NotifyHitTestInvalidated()
    {
        if (_hitTestInvalidatedAsyncOperation is not null || HitTestInvalidatedAsync is null)
        {
            return;
        }

        _hitTestInvalidatedAsyncOperation = Dispatcher.BeginInvoke(Threading.DispatcherPriority.Input, new Threading.DispatcherOperationCallback(RaiseHitTestInvalidated), null);
    }

    /// <summary>Creates the input manager of a thread together with the manager that follows its text composition inputs.</summary>
    /// <returns>The new input manager.</returns>
    private static InputManager Create()
    {
        InputManager manager = new();
        _ = new TextCompositionManager(manager);
        return manager;
    }

    /// <summary>Routes an input event to the element that is its source, or else to the element its device targets, as WPF does.</summary>
    /// <param name="input">The input event to route.</param>
    /// <returns>Whether the input had a target to route to.</returns>
    private static bool Route(InputEventArgs input)
    {
        if (input.RoutedEvent is null)
        {
            return false;
        }

        var target = input.Source is UIElement or UIElement3D or ContentElement ? input.Source : input.Device?.Target;
        if (target is UIElement element)
        {
            element.RaiseEvent(input);
            return true;
        }

        if (target is UIElement3D element3D)
        {
            element3D.RaiseEvent(input);
            return true;
        }

        if (target is not ContentElement content)
        {
            return false;
        }

        content.RaiseEvent(input);
        return true;
    }

    /// <summary>
    /// Makes the modifier keys of the keyboard those of a key event before any monitor of the pipeline looks at the event. In WPF the
    /// keyboard device is the first monitor of its own input, so the others always read the state that goes with the event.
    /// </summary>
    /// <param name="input">The input event that is about to be processed.</param>
    private static void UpdateKeyboardModifiers(InputEventArgs input)
    {
        if (input is not KeyEventArgs keyEvent)
        {
            return;
        }

        var routedEvent = keyEvent.RoutedEvent;
        var isKeyRoute = ReferenceEquals(routedEvent, Keyboard.PreviewKeyDownEvent) || ReferenceEquals(routedEvent, Keyboard.KeyDownEvent) ||
            ReferenceEquals(routedEvent, Keyboard.PreviewKeyUpEvent) || ReferenceEquals(routedEvent, Keyboard.KeyUpEvent);
        if (!isKeyRoute)
        {
            return;
        }

        Keyboard.UpdateModifiers(keyEvent.Modifiers);
    }

    /// <summary>Raises <see cref="HitTestInvalidatedAsync"/>.</summary>
    /// <param name="state">Not used.</param>
    /// <returns>Nothing.</returns>
    private object RaiseHitTestInvalidated(object state)
    {
        _hitTestInvalidatedAsyncOperation = null;
        HitTestInvalidatedAsync?.Invoke(this, EventArgs.Empty);
        return null;
    }

    /// <summary>Notifies observers, routes one staged item, and then processes the inputs staged behind it.</summary>
    /// <param name="item">The staged item.</param>
    /// <param name="handled">Set to true when the item or an input staged behind it is handled.</param>
    /// <returns>Whether the item was processed rather than cancelled.</returns>
    private bool ProcessItem(StagingAreaInputItem item, ref bool handled)
    {
        UpdateKeyboardModifiers(item.Input);
        PreNotifyInput?.Invoke(this, new NotifyInputEventArgs(this, item));
        var preProcess = new PreProcessInputEventArgs(this, item);
        PreProcessInput?.Invoke(this, preProcess);
        if (preProcess.Canceled)
        {
            return false;
        }

        if (_isSynchronizedInput)
        {
            RouteSynchronized(item.Input);
        }
        else
        {
            _ = Route(item.Input);
        }

        var process = new ProcessInputEventArgs(this, item);
        PostProcessInput?.Invoke(this, process);
        handled |= item.Input.Handled;
        for (var next = process.PopInput(); next is not null; next = process.PopInput())
        {
            _ = ProcessItem(next, ref handled);
        }

        PostNotifyInput?.Invoke(this, new NotifyInputEventArgs(this, item));
        return true;
    }
}

#nullable restore annotations
