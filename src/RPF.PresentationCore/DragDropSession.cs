// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/DragDrop.cs.
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace System.Windows;

#nullable disable annotations

/// <summary>Runs a drag operation inside the process: it blocks in a nested dispatcher frame and follows the pointer over the windows of the process.</summary>
internal sealed class DragDropSession
{
    /// <summary>The drag operation that is running on this thread.</summary>
    [ThreadStatic]
    private static DragDropSession _current;

    /// <summary>Raises the events of the drag source.</summary>
    private readonly DragDropSource _source;

    /// <summary>Raises the events of the drop targets.</summary>
    private readonly DragDropTarget _target = new();

    /// <summary>The dragged data.</summary>
    private readonly IDataObject _data;

    /// <summary>The effects the drag source allows.</summary>
    private readonly DragDropEffects _allowed;

    /// <summary>The nested frame that blocks the caller of the drag.</summary>
    private readonly DispatcherFrame _frame = new();

    /// <summary>The cursor an application had set as the override cursor before the drag.</summary>
    private Cursor _savedOverrideCursor;

    /// <summary>The position of the pointer on the screen.</summary>
    private Point _screen;

    /// <summary>The effect the target applied at the last pointer position.</summary>
    private DragDropEffects _effect;

    /// <summary>The effect the drag returns.</summary>
    private DragDropEffects _result;

    /// <summary>Whether the left button is held down.</summary>
    private bool _leftDown;

    /// <summary>Whether the Escape key is held down.</summary>
    private bool _escape;

    /// <summary>Whether the pointer position is known.</summary>
    private bool _hasPoint;

    /// <summary>Whether the target was told that the drag entered.</summary>
    private bool _entered;

    /// <summary>Whether the data holds a format that can be read.</summary>
    private bool _dataAvailable = true;

    /// <summary>Whether the button release was taken by the drag instead of being routed to an element.</summary>
    private bool _releaseTaken;

    /// <summary>Whether the drag has ended.</summary>
    private bool _ended;

    /// <summary>Whether a step is running, so that input raised by the handlers of that step is not answered recursively.</summary>
    private bool _stepping;

    /// <summary>Initializes a new instance of the <see cref="DragDropSession"/> class.</summary>
    /// <param name="dragSource">The element the drag starts from.</param>
    /// <param name="data">The dragged data.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    private DragDropSession(DependencyObject dragSource, IDataObject data, DragDropEffects allowedEffects)
    {
        _source = new(dragSource);
        _data = data;
        _allowed = allowedEffects;
    }

    /// <summary>Gets a value indicating whether a drag runs on this thread.</summary>
    internal static bool IsActive => _current is not null;

    /// <summary>Runs a drag and returns when it ends.</summary>
    /// <param name="dragSource">The element the drag starts from.</param>
    /// <param name="data">The dragged data.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <returns>The effect the target applied, or none when the drag was cancelled or no target took the data.</returns>
    internal static DragDropEffects Run(DependencyObject dragSource, IDataObject data, DragDropEffects allowedEffects)
    {
        dragSource.VerifyAccess();
        if (_current is null && NativeDragSession.TryRun(dragSource, data, allowedEffects, out var nativeEffect))
        {
            return nativeEffect;
        }

        return _current is not null ? DragDropEffects.None : new DragDropSession(dragSource, data, allowedEffects).Execute();
    }

    /// <summary>Hands pointer input to the running drag instead of routing it to the element under the pointer.</summary>
    /// <param name="element">The element the pointer input was dispatched to.</param>
    /// <param name="position">The pointer position in the coordinates of that element.</param>
    /// <param name="released">Whether the left button was released.</param>
    /// <returns><see langword="true"/> when a drag took the input.</returns>
    internal static bool TryHandlePointer(UIElement element, Point position, bool released)
    {
        if (_current is not { _ended: false } session)
        {
            return false;
        }

        session.OnPointer(element, position, released);
        return true;
    }

    /// <summary>Runs the drag until it ends and restores the input state.</summary>
    /// <returns>The effect the drag returns.</returns>
    private DragDropEffects Execute()
    {
        _current = this;
        _savedOverrideCursor = Mouse.OverrideCursor;
        var overrideChanged = false;
        InputManager.Current.PreProcessInput += OnPreProcessInput;
        try
        {
            SeedState();
            Step();
            overrideChanged = !ReferenceEquals(Mouse.OverrideCursor, _savedOverrideCursor);
            if (!_ended)
            {
                Dispatcher.PushFrame(_frame);
            }
        }
        finally
        {
            InputManager.Current.PreProcessInput -= OnPreProcessInput;
            _ended = true;
            _current = null;
            Restore(overrideChanged);
        }

        return _result;
    }

    /// <summary>Restores the button state and the cursor that the drag changed.</summary>
    /// <param name="overrideChanged">Whether the drag changed the override cursor before it ended.</param>
    private void Restore(bool overrideChanged)
    {
        if (_releaseTaken)
        {
            Mouse.PrimaryDevice.SetButtonState(MouseButton.Left, MouseButtonState.Released);
        }

        if (!overrideChanged && ReferenceEquals(Mouse.OverrideCursor, _savedOverrideCursor))
        {
            return;
        }

        Mouse.OverrideCursor = _savedOverrideCursor;
    }

    /// <summary>Reads the button state and the pointer position from the mouse device.</summary>
    private void SeedState()
    {
        var mouse = Mouse.PrimaryDevice;
        _leftDown = mouse.LeftButton == MouseButtonState.Pressed;
        if (mouse.LastSource is not { } source)
        {
            return;
        }

        _screen = source.PointToScreen(mouse.LastLocalPosition);
        _hasPoint = true;
    }

    /// <summary>Takes a pointer sample.</summary>
    /// <param name="element">The element the pointer input was dispatched to.</param>
    /// <param name="position">The pointer position in the coordinates of that element.</param>
    /// <param name="released">Whether the left button was released.</param>
    private void OnPointer(UIElement element, Point position, bool released)
    {
        _screen = element.PointToScreen(position);
        _hasPoint = true;
        if (released)
        {
            _leftDown = false;
            _releaseTaken = true;
        }

        Step();
    }

    /// <summary>Takes the keyboard input of the drag: Escape and the modifier keys change the drag, every key is kept from the elements.</summary>
    /// <param name="sender">The input manager.</param>
    /// <param name="e">The input that is about to be processed.</param>
    private void OnPreProcessInput(object sender, PreProcessInputEventArgs e)
    {
        if (_ended || e.StagingItem.Input is not KeyEventArgs key)
        {
            return;
        }

        e.Cancel();
        var routed = key.RoutedEvent;
        var isDown = ReferenceEquals(routed, Keyboard.PreviewKeyDownEvent);
        if (!isDown && !ReferenceEquals(routed, Keyboard.PreviewKeyUpEvent))
        {
            return;
        }

        if (key.Key == Key.Escape)
        {
            _escape = isDown;
        }

        Step();
    }

    /// <summary>Gets the keys and buttons that are held down.</summary>
    /// <returns>The key states.</returns>
    private DragDropKeyStates GetKeyStates()
    {
        var states = _leftDown ? DragDropKeyStates.LeftMouseButton : DragDropKeyStates.None;
        var modifiers = Keyboard.Modifiers;
        if ((modifiers & ModifierKeys.Shift) != 0)
        {
            states |= DragDropKeyStates.ShiftKey;
        }

        if ((modifiers & ModifierKeys.Control) != 0)
        {
            states |= DragDropKeyStates.ControlKey;
        }

        if ((modifiers & ModifierKeys.Alt) != 0)
        {
            states |= DragDropKeyStates.AltKey;
        }

        return states;
    }

    /// <summary>Asks the drag source what to do and then moves the drag over the targets or ends it.</summary>
    private void Step()
    {
        if (_ended || _stepping)
        {
            return;
        }

        _stepping = true;
        var completed = false;
        try
        {
            var keys = GetKeyStates();
            var action = _source.QueryContinueDrag(_escape, keys);
            if (action == DragAction.Continue)
            {
                Update(keys);
            }
            else
            {
                End(keys, drop: action == DragAction.Drop);
            }

            completed = true;
        }
        finally
        {
            _stepping = false;
            if (!completed)
            {
                End(DragDropKeyStates.None, drop: false);
            }
        }
    }

    /// <summary>Moves the drag over the element under the pointer and gives the drag source the chance to show feedback.</summary>
    /// <param name="keys">The keys and buttons held down.</param>
    private void Update(DragDropKeyStates keys)
    {
        var effects = _allowed;
        var root = FindRoot(out var point);
        if (!_dataAvailable)
        {
            effects = DragDropEffects.None;
        }
        else if (!_entered)
        {
            _entered = true;
            _dataAvailable = _target.Enter(_data, keys, root, point, ref effects);
        }
        else
        {
            _target.Over(keys, root, point, ref effects);
        }

        _effect = effects;
        if (!_source.GiveFeedback(effects))
        {
            return;
        }

        Mouse.OverrideCursor = DragDropCursors.For(effects);
    }

    /// <summary>Ends the drag with a drop on the element under the pointer or without one.</summary>
    /// <param name="keys">The keys and buttons held down.</param>
    /// <param name="drop">Whether the data is dropped.</param>
    private void End(DragDropKeyStates keys, bool drop)
    {
        _ended = true;
        try
        {
            if (drop && _dataAvailable && _entered && _effect != DragDropEffects.None)
            {
                var effects = _effect;
                var root = FindRoot(out var point);
                _target.Drop(_data, keys, root, point, ref effects);
                _result = effects;
            }
            else
            {
                _target.Leave();
                _result = DragDropEffects.None;
            }
        }
        finally
        {
            _frame.Continue = false;
        }
    }

    /// <summary>Finds the window under the pointer.</summary>
    /// <param name="point">The pointer position in the coordinates of the root visual of that window.</param>
    /// <returns>The root visual of the topmost window that contains the pointer, or null when no window does.</returns>
    private Visual FindRoot(out Point point)
    {
        point = _screen;
        if (!_hasPoint)
        {
            return null;
        }

        Visual found = null;
        foreach (var item in PresentationSource.CurrentSources)
        {
            if (item is not PresentationSource { IsDisposed: false, RootVisual: UIElement { IsVisible: true } root })
            {
                continue;
            }

            var local = root.PointFromScreen(_screen);
            var size = root.RenderSize;
            if (local.X < 0 || local.Y < 0 || local.X >= size.Width || local.Y >= size.Height)
            {
                continue;
            }

            found = root;
            point = local;
        }

        return found;
    }
}

#nullable restore annotations
