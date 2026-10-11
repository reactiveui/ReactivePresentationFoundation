// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Connects the drag and drop of the operating system to the window.</summary>
public sealed partial class PlatformWpfWindow : INativeDropSink, INativeDragSource, INativeDropKeyStates
{
    /// <summary>Raises the drag events on the elements of the window, or null when the backend has no drag and drop.</summary>
    private NativeDropTarget? _dropTarget;

    /// <summary>The data of the drag that is over the window.</summary>
    private NativeDropSession? _dropSession;

    /// <summary>The keys and buttons the backend reported with the drag, or null to read the keyboard.</summary>
    private DragDropKeyStates? _nativeKeyStates;

    /// <summary>Gets whether a new native callback must be ignored.</summary>
    private bool IsNativeDropSuppressed => IsDialogInputSuppressed || !_window.IsEnabled;

    /// <summary>Gets the keys and buttons held down during a drag.</summary>
    /// <returns>The left button, since a drag runs while it is held, and the modifier keys.</returns>
    private static DragDropKeyStates ReadKeyboardDragKeyStates()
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
    /// <param name="renderers">Receives the functions that produce the bytes of records read on demand: streams, and objects that raise <see cref="NotSupportedException"/> when serialized.</param>
    /// <returns>The records of the formats that hold text, bytes, streams, images, the paths of files or serialized objects.</returns>
    private static List<(string Name, byte[] Data)> ToRecords(IDataObject data, Dictionary<string, Func<byte[]>> renderers)
    {
        List<(string Name, byte[] Data)> records = [];
        foreach (var format in data.GetFormats(false))
        {
            AddRecord(records, renderers, data, format);
        }

        return records;
    }

    /// <summary>Adds the record of one format of dragged data.</summary>
    /// <param name="records">The records to add to.</param>
    /// <param name="renderers">Receives the function that renders the record when it is asked for.</param>
    /// <param name="data">The dragged data.</param>
    /// <param name="format">The name of the format.</param>
    private static void AddRecord(List<(string Name, byte[] Data)> records, Dictionary<string, Func<byte[]>> renderers, IDataObject data, string format)
    {
        var value = data.GetData(format, false);
        if (format == RPF.Platform.Windows.OleFormatMap.FileContents && StreamRecords.TryAddFileContents(records, renderers, value))
        {
            return;
        }

        if (value is Stream { CanRead: true } stream)
        {
            StreamRecords.AddRendered(records, renderers, format, stream);
            return;
        }

        var bytes = value switch
        {
            string text => Encoding.UTF8.GetBytes(text),
            byte[] buffer => buffer,
            string[] paths when format == DataFormats.FileDrop => Encoding.UTF8.GetBytes(string.Join('\n', paths)),
            System.Windows.Media.Imaging.BitmapSource image when format == DataFormats.Bitmap => image.GetEncodedBytes(),
            _ => null,
        };
        if (bytes is null && RPF.Presentation.DataObjectSerialization.TryEncode(data, format, out var serialized))
        {
            bytes = serialized;
        }

        if (bytes is not null)
        {
            records.Add((format, bytes));
        }
        else if (RPF.Presentation.DataObjectSerialization.IsUnsupported(data, format))
        {
            records.Add((format, []));
            renderers[format] = () => RPF.Presentation.DataObjectSerialization.Encode(data, format);
        }
    }

    /// <inheritdoc/>
    void INativeDropKeyStates.SetNativeKeyStates(DragDropKeyStates? states) => _nativeKeyStates = states;

    /// <inheritdoc/>
    DragDropEffects INativeDropSink.DragEnter(INativeDropData data, Point point, DragDropEffects allowedEffects)
    {
        if (IsNativeDropSuppressed || _dropTarget is null)
        {
            return DragDropEffects.None;
        }

        RetireNativeDropSession();
        var session = new NativeDropSession(new(_window), new(data));
        session.Target = new(_window, () =>
            (ReferenceEquals(_dropSession, session) && !session.Retired) ||
            (_dropSession is null && (session.Terminal || session.LeaveRequested)));
        _dropSession = session;
        session.CallbackDepth++;
        var routedSuccessfully = false;
        try
        {
            var effect = session.Target.DragEnter(session.Data, GetDragKeyStates(), ToClient(point), allowedEffects);
            routedSuccessfully = true;
            return session.Retired ? DragDropEffects.None : effect;
        }
        finally
        {
            CompleteNativeDropCallback(session, routedSuccessfully);
        }
    }

    /// <inheritdoc/>
    DragDropEffects INativeDropSink.DragOver(Point point, DragDropEffects allowedEffects)
    {
        var session = _dropSession;
        if (IsNativeDropSuppressed || session is null)
        {
            return DragDropEffects.None;
        }

        session.CallbackDepth++;
        var routedSuccessfully = false;
        try
        {
            var effect = session.Target.DragOver(GetDragKeyStates(), ToClient(point), allowedEffects);
            routedSuccessfully = true;
            return session.Retired ? DragDropEffects.None : effect;
        }
        finally
        {
            CompleteNativeDropCallback(session, routedSuccessfully);
        }
    }

    /// <inheritdoc/>
    void INativeDropSink.DragLeave()
    {
        var session = _dropSession;
        _dropSession = null;
        if (session is null)
        {
            return;
        }

        session.Retired = true;
        session.LeaveRequested = !IsNativeDropSuppressed;
        if (session.CallbackDepth != 0)
        {
            return;
        }

        if (!session.LeaveRequested)
        {
            session.Target.Retire();
            return;
        }

        try
        {
            session.Target.DragLeave();
        }
        finally
        {
            session.Target.Retire(_dropSession?.Target);
        }
    }

    /// <inheritdoc/>
    DragDropEffects INativeDropSink.Drop(Point point, DragDropEffects effects)
    {
        if (IsNativeDropSuppressed)
        {
            return DragDropEffects.None;
        }

        var session = _dropSession;
        _dropSession = null;
        if (session is null)
        {
            return DragDropEffects.None;
        }

        // A dispatched Drop owns its result even when its handlers open a dialog.
        // Detaching first also protects a new drag entered by a nested callback.
        session.Terminal = true;
        session.CallbackDepth++;
        try
        {
            return session.Target.Drop(session.Data, GetDragKeyStates(), ToClient(point), effects);
        }
        finally
        {
            CompleteNativeDropCallback(session, true);
        }
    }

    /// <summary>Detaches hover state before non-input feedback cleanup.</summary>
    private void RetireNativeDropSession()
    {
        var session = _dropSession;
        _dropSession = null;
        if (session is null)
        {
            return;
        }

        session.Retired = true;
        if (session.CallbackDepth != 0)
        {
            return;
        }

        session.Target.Retire();
    }

    /// <summary>Retires interrupted hover feedback after the full routed event finishes.</summary>
    /// <param name="session">The callback's original native session.</param>
    /// <param name="routedSuccessfully">Whether the callback completed without an error already being propagated.</param>
    private void CompleteNativeDropCallback(NativeDropSession session, bool routedSuccessfully)
    {
        session.CallbackDepth--;
        if (session.CallbackDepth != 0 || (!session.Retired && !session.Terminal))
        {
            return;
        }

        try
        {
            if (routedSuccessfully && session.LeaveRequested && !IsNativeDropSuppressed && !session.Terminal && _dropSession is null)
            {
                session.Target.DragLeave();
            }
        }
        finally
        {
            session.Target.Retire(_dropSession?.Target);
        }
    }

    /// <summary>Gets the keys and buttons of the drag: the ones the backend reported, else the ones of the keyboard.</summary>
    /// <returns>The states.</returns>
    private DragDropKeyStates GetDragKeyStates() => _nativeKeyStates ?? ReadKeyboardDragKeyStates();

    /// <inheritdoc/>
    bool INativeDragSource.TryBegin(IDataObject data, DragDropEffects allowedEffects, INativeDragProgress progress)
    {
        Dictionary<string, Func<byte[]>> renderers = [];
        var records = ToRecords(data, renderers);
        return !IsNativeDropSuppressed && CanPump && _backend is INativeDragDropBackend backend && records.Count > 0
            && backend.BeginDrag(_handle, records, renderers, allowedEffects, new DragProgress(progress));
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
        RetireNativeDropSession();
    }

    /// <summary>Converts a point in device pixels of the window to a point of its client area.</summary>
    /// <param name="point">The point in device pixels.</param>
    /// <returns>The point in device independent units.</returns>
    private Point ToClient(Point point) => new(point.X / _scale, point.Y / _scale);

    /// <summary>Separates a callback's data and target from later reentrant native sessions.</summary>
    /// <param name="target">The event target for this native drag.</param>
    /// <param name="data">The data for this native drag.</param>
    private sealed class NativeDropSession(NativeDropTarget target, NativeDropDataObject data)
    {
        /// <summary>Gets or sets the event target.</summary>
        internal NativeDropTarget Target { get; set; } = target;

        /// <summary>Gets the dragged data.</summary>
        internal NativeDropDataObject Data { get; } = data;

        /// <summary>Gets or sets the number of callbacks still routing.</summary>
        internal int CallbackDepth { get; set; }

        /// <summary>Gets or sets whether the native hover was interrupted.</summary>
        internal bool Retired { get; set; }

        /// <summary>Gets or sets whether a Drop has already been dispatched.</summary>
        internal bool Terminal { get; set; }

        /// <summary>Gets or sets whether a deferred native leave should raise its routed event.</summary>
        internal bool LeaveRequested { get; set; }
    }

    /// <summary>Hands the progress of a native drag to the framework.</summary>
    /// <param name="progress">Receives the progress.</param>
    private sealed class DragProgress(INativeDragProgress progress) : INativeDragSourceSink, INativeDragSourceCallbacks
    {
        /// <inheritdoc/>
        public void EffectChanged(DragDropEffects effect) => progress.EffectChanged(effect);

        /// <inheritdoc/>
        public void Completed(DragDropEffects effect) => progress.Completed(effect);

        /// <inheritdoc/>
        public void Cancelled() => progress.Cancelled();

        /// <inheritdoc/>
        public DragAction QueryContinueDrag(bool escapePressed, DragDropKeyStates keyStates) => progress.QueryContinueDrag(escapePressed, keyStates);

        /// <inheritdoc/>
        public bool GiveFeedback(DragDropEffects effect) => progress.GiveFeedback(effect);
    }
}
