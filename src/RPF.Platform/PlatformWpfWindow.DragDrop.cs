// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Connects the drag and drop of the operating system to the window.</summary>
public sealed partial class PlatformWpfWindow : INativeDropSink, INativeDragSource
{
    /// <summary>Raises the drag events on the elements of the window, or null when the backend has no drag and drop.</summary>
    private NativeDropTarget? _dropTarget;

    /// <summary>The data of the drag that is over the window.</summary>
    private NativeDropDataObject? _dropData;

    /// <summary>Gets the keys and buttons held down during a drag.</summary>
    /// <returns>The left button, since a drag runs while it is held, and the modifier keys.</returns>
    private static DragDropKeyStates GetDragKeyStates()
    {
        var states = DragDropKeyStates.LeftMouseButton;
        var modifiers = Keyboard.Modifiers;
        if ((modifiers & ModifierKeys.Shift) != 0)
        {
            states |= DragDropKeyStates.ShiftKey;
        }

        if ((modifiers & ModifierKeys.Control) != 0)
        {
            states |= DragDropKeyStates.ControlKey;
        }

        return (modifiers & ModifierKeys.Alt) != 0 ? states | DragDropKeyStates.AltKey : states;
    }

    /// <summary>Converts dragged data to the records the operating system carries: names of data formats and bytes.</summary>
    /// <param name="data">The dragged data.</param>
    /// <returns>The records of the formats that hold text, bytes or the paths of files.</returns>
    private static List<(string Name, byte[] Data)> ToRecords(IDataObject data)
    {
        List<(string Name, byte[] Data)> records = [];
        foreach (var format in data.GetFormats(false))
        {
            var bytes = data.GetData(format, false) switch
            {
                string text => Encoding.UTF8.GetBytes(text),
                byte[] buffer => buffer,
                string[] paths when format == DataFormats.FileDrop => Encoding.UTF8.GetBytes(string.Join('\n', paths)),
                _ => null,
            };
            if (bytes is not null)
            {
                records.Add((format, bytes));
            }
        }

        return records;
    }

    /// <inheritdoc/>
    DragDropEffects INativeDropSink.DragEnter(INativeDropData data, Point point, DragDropEffects allowedEffects)
    {
        _dropData = new(data);
        return _dropTarget?.DragEnter(_dropData, GetDragKeyStates(), ToClient(point), allowedEffects) ?? DragDropEffects.None;
    }

    /// <inheritdoc/>
    DragDropEffects INativeDropSink.DragOver(Point point, DragDropEffects allowedEffects) =>
        _dropTarget?.DragOver(GetDragKeyStates(), ToClient(point), allowedEffects) ?? DragDropEffects.None;

    /// <inheritdoc/>
    void INativeDropSink.DragLeave()
    {
        _dropTarget?.DragLeave();
        _dropData = null;
    }

    /// <inheritdoc/>
    DragDropEffects INativeDropSink.Drop(Point point, DragDropEffects effects)
    {
        var data = _dropData;
        _dropData = null;
        return data is null || _dropTarget is null ? DragDropEffects.None : _dropTarget.Drop(data, GetDragKeyStates(), ToClient(point), effects);
    }

    /// <inheritdoc/>
    bool INativeDragSource.TryBegin(IDataObject data, DragDropEffects allowedEffects, INativeDragProgress progress)
    {
        var records = ToRecords(data);
        return CanPump && _backend is INativeDragDropBackend backend && records.Count > 0
            && backend.BeginDrag(_handle, records, allowedEffects, new DragProgress(progress));
    }

    /// <inheritdoc/>
    void INativeDragSource.Cancel()
    {
        (_backend as INativeDragDropBackend)?.CancelDrag();
    }

    /// <summary>Lets the operating system send drags to the window and run the drags that start in it.</summary>
    private void RegisterDragDrop()
    {
        if (_handle == 0 || _backend is not INativeDragDropBackend backend)
        {
            return;
        }

        _dropTarget = new(_window);
        if (!backend.SetDropTarget(_handle, this))
        {
            _dropTarget = null;
            return;
        }

        NativeDragDropHost.Register(_window, this);
    }

    /// <summary>Stops the operating system from sending drags to the window.</summary>
    /// <param name="handle">The native window handle.</param>
    private void UnregisterDragDrop(ulong handle)
    {
        if (_dropTarget is null || _backend is not INativeDragDropBackend backend)
        {
            return;
        }

        _ = backend.SetDropTarget(handle, null);
        NativeDragDropHost.Unregister(_window);
        _dropTarget = null;
        _dropData = null;
    }

    /// <summary>Converts a point in device pixels of the window to a point of its client area.</summary>
    /// <param name="point">The point in device pixels.</param>
    /// <returns>The point in device independent units.</returns>
    private Point ToClient(Point point) => new(point.X / _scale, point.Y / _scale);

    /// <summary>Hands the progress of a native drag to the framework.</summary>
    /// <param name="progress">Receives the progress.</param>
    private sealed class DragProgress(INativeDragProgress progress) : INativeDragSourceSink
    {
        /// <inheritdoc/>
        public void EffectChanged(DragDropEffects effect) => progress.EffectChanged(effect);

        /// <inheritdoc/>
        public void Completed(DragDropEffects effect) => progress.Completed(effect);

        /// <inheritdoc/>
        public void Cancelled() => progress.Cancelled();
    }
}
