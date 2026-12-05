// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using System.Windows;
using RPF.Wayland.Protocol;

namespace RPF.Platform.Linux;

/// <summary>Takes part in the drag and drop of the compositor.</summary>
internal sealed partial class WaylandNativeWindowBackend : INativeDragDropBackend
{
    /// <summary>The drop sink of each window that receives drags.</summary>
    private readonly Dictionary<ulong, INativeDropSink> _dropSinks = [];

    /// <summary>The channel the drag handlers are attached to, or null.</summary>
    private WaylandDragDrop? _dragDrop;

    /// <summary>Receives the progress of the drag that was started here, or null.</summary>
    private INativeDragSourceSink? _dragSink;

    /// <summary>The sink of the window the drag is over, or null.</summary>
    private INativeDropSink? _activeSink;

    /// <summary>The scale of the window the drag is over.</summary>
    private double _activeScale = 1;

    /// <summary>The effect the window applied at the last position of the drag.</summary>
    private DragDropEffects _activeEffect;

    /// <summary>The position of the drag over the window, in device pixels.</summary>
    private Point _activePoint;

    /// <summary>The formats of the data of the drag that is over a window.</summary>
    private IReadOnlyList<string> _activeFormats = [];

    /// <summary>The effect the destination selected for the drag that was started here.</summary>
    private DragDropEffects _sourceEffect;

    /// <inheritdoc/>
    public bool SetDropTarget(ulong handle, INativeDropSink? sink)
    {
        if (sink is null)
        {
            return _dropSinks.Remove(handle);
        }

        if (!_windows.ContainsKey(handle) || Client().GetDragDrop() is not { } dragDrop)
        {
            return false;
        }

        Attach(dragDrop);
        _dropSinks[handle] = sink;
        return true;
    }

    /// <inheritdoc/>
    public bool BeginDrag(ulong handle, List<(string Name, byte[] Data)> records, DragDropEffects allowedEffects, INativeDragSourceSink sink)
    {
        ArgumentNullException.ThrowIfNull(sink);
        _ = DragImageRecord.Extract(records);
        var actions = ToActions(allowedEffects);
        if (actions == DragActions.None || !_windows.TryGetValue(handle, out var window) || Client().GetDragDrop() is not { } dragDrop)
        {
            return false;
        }

        Attach(dragDrop);
        _dragSink = sink;
        _sourceEffect = DragDropEffects.None;
        if (dragDrop.BeginDrag(ToDragRecords(records), actions, window.SurfaceId))
        {
            return true;
        }

        _dragSink = null;
        return false;
    }

    /// <inheritdoc/>
    public void CancelDrag()
    {
        _dragSink = null;
        _dragDrop?.CancelDrag();
    }

    /// <summary>Converts the drag actions of the protocol to drag effects.</summary>
    /// <param name="actions">The actions, as a mask of <see cref="DragActions"/>.</param>
    /// <returns>The effects.</returns>
    internal static DragDropEffects ToEffects(uint actions)
    {
        var effects = DragDropEffects.None;
        if ((actions & DragActions.Copy) != 0)
        {
            effects |= DragDropEffects.Copy;
        }

        return (actions & DragActions.Move) != 0 ? effects | DragDropEffects.Move : effects;
    }

    /// <summary>Converts drag effects to the drag actions of the protocol.</summary>
    /// <param name="effects">The effects.</param>
    /// <returns>The actions, as a mask of <see cref="DragActions"/>.</returns>
    internal static uint ToActions(DragDropEffects effects)
    {
        var actions = DragActions.None;
        if ((effects & DragDropEffects.Copy) != 0)
        {
            actions |= DragActions.Copy;
        }

        return (effects & DragDropEffects.Move) != 0 ? actions | DragActions.Move : actions;
    }

    /// <summary>Converts the records of the framework to the records of a drag: the paths of dropped files become a URI list.</summary>
    /// <param name="records">The records.</param>
    /// <returns>The records of the drag.</returns>
    private static List<(string Name, byte[] Data)> ToDragRecords(List<(string Name, byte[] Data)> records)
    {
        List<(string Name, byte[] Data)> converted = [];
        foreach (var (name, data) in records)
        {
            if (name != DragMimeMap.FileDropFormat)
            {
                converted.Add((name, data));
                continue;
            }

            var paths = Encoding.UTF8.GetString(data).Split('\n', StringSplitOptions.RemoveEmptyEntries);
            if (Array.TrueForAll(paths, Path.IsPathFullyQualified))
            {
                converted.Add((name, DragMimeMap.EncodeUriList(paths)));
            }
        }

        return converted;
    }

    /// <summary>Starts receiving the events of the drag channel once.</summary>
    /// <param name="dragDrop">The drag channel.</param>
    private void Attach(WaylandDragDrop dragDrop)
    {
        if (ReferenceEquals(_dragDrop, dragDrop))
        {
            return;
        }

        _dragDrop = dragDrop;
        dragDrop.Entered = OnDragEntered;
        dragDrop.Moved = OnDragMoved;
        dragDrop.Left = OnDragLeft;
        dragDrop.Dropped = OnDragDropped;
        dragDrop.SourceTargeted = OnSourceTargeted;
        dragDrop.SourceActionSelected = OnSourceActionSelected;
        dragDrop.SourceFinished = OnSourceFinished;
        dragDrop.SourceCancelled = OnSourceCancelled;
    }

    /// <summary>Starts a drag over a window.</summary>
    /// <param name="surface">The id of the surface the drag entered.</param>
    /// <param name="x">The horizontal position in logical pixels.</param>
    /// <param name="y">The vertical position in logical pixels.</param>
    /// <param name="formats">The formats of the data.</param>
    /// <param name="sourceActions">The actions the source allows, as a mask of <see cref="DragActions"/>.</param>
    private void OnDragEntered(uint surface, double x, double y, IReadOnlyList<string> formats, uint sourceActions)
    {
        _activeSink = null;
        foreach (var (handle, window) in _windows)
        {
            if (window.SurfaceId == surface && _dropSinks.TryGetValue(handle, out var sink))
            {
                _activeSink = sink;
                _activeScale = window.ScaleFactor;
                break;
            }
        }

        var dragDrop = _dragDrop;
        if (_activeSink is null || dragDrop is null)
        {
            dragDrop?.Accept(null, DragActions.None, DragActions.None);
            return;
        }

        _activeFormats = formats;
        _activePoint = new(x * _activeScale, y * _activeScale);
        _activeEffect = _activeSink.DragEnter(new DropData(dragDrop, formats), _activePoint, ToEffects(sourceActions));
        AcceptEffect(dragDrop);
    }

    /// <summary>Moves a drag over a window.</summary>
    /// <param name="x">The horizontal position in logical pixels.</param>
    /// <param name="y">The vertical position in logical pixels.</param>
    private void OnDragMoved(double x, double y)
    {
        if (_activeSink is null || _dragDrop is not { } dragDrop)
        {
            return;
        }

        _activePoint = new(x * _activeScale, y * _activeScale);
        _activeEffect = _activeSink.DragOver(_activePoint, ToEffects(dragDrop.GetSourceActions()));
        AcceptEffect(dragDrop);
    }

    /// <summary>Ends a drag over a window without a drop.</summary>
    private void OnDragLeft()
    {
        _activeSink?.DragLeave();
        _activeSink = null;
    }

    /// <summary>Drops the data on a window and tells the source whether the data was taken.</summary>
    private void OnDragDropped()
    {
        var sink = _activeSink;
        _activeSink = null;
        if (sink is null || _dragDrop is not { } dragDrop)
        {
            _dragDrop?.End(false);
            return;
        }

        var effect = sink.Drop(_activePoint, _activeEffect);
        dragDrop.End(effect != DragDropEffects.None);
    }

    /// <summary>Tells the source what the window accepts at the position of the drag.</summary>
    /// <param name="dragDrop">The drag channel.</param>
    private void AcceptEffect(WaylandDragDrop dragDrop)
    {
        if (_activeEffect == DragDropEffects.None || _activeFormats.Count == 0)
        {
            dragDrop.Accept(null, DragActions.None, DragActions.None);
            return;
        }

        var preferred = (_activeEffect & DragDropEffects.Move) != 0 ? DragActions.Move : DragActions.Copy;
        dragDrop.Accept(_activeFormats[0], ToActions(_activeEffect), preferred);
    }

    /// <summary>Reports that the destination of the drag started here accepts a format or none.</summary>
    /// <param name="mime">The accepted MIME type, or null.</param>
    private void OnSourceTargeted(string? mime)
    {
        if (mime is not null)
        {
            return;
        }

        _sourceEffect = DragDropEffects.None;
        _dragSink?.EffectChanged(DragDropEffects.None);
    }

    /// <summary>Reports the action the compositor selected for the drag started here.</summary>
    /// <param name="action">The action, as <see cref="DragActions"/>.</param>
    private void OnSourceActionSelected(uint action)
    {
        _sourceEffect = ToEffects(action);
        _dragSink?.EffectChanged(_sourceEffect);
    }

    /// <summary>Reports that the destination of the drag started here took the data.</summary>
    private void OnSourceFinished()
    {
        var sink = _dragSink;
        _dragSink = null;
        sink?.Completed(_sourceEffect);
    }

    /// <summary>Reports that the drag started here was cancelled.</summary>
    private void OnSourceCancelled()
    {
        var sink = _dragSink;
        _dragSink = null;
        sink?.Cancelled();
    }

    /// <summary>The data of a drag of the compositor, read through the pipe of its offer.</summary>
    /// <param name="dragDrop">The drag channel.</param>
    /// <param name="formats">The formats of the data.</param>
    private sealed class DropData(WaylandDragDrop dragDrop, IReadOnlyList<string> formats) : INativeDropData
    {
        /// <inheritdoc/>
        public IReadOnlyList<string> Formats => formats;

        /// <inheritdoc/>
        public byte[]? Read(string format)
        {
            var bytes = dragDrop.Read(format);
            return bytes is null || format != DragMimeMap.FileDropFormat ? bytes : Encoding.UTF8.GetBytes(string.Join('\n', DragMimeMap.DecodeUriList(bytes)));
        }
    }
}
