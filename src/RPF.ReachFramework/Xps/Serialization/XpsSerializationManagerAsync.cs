// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/ReachFramework/Serialization/manager/XpsSerializationManagerAsync.cs.
using System.Diagnostics.CodeAnalysis;
using System.Windows.Threading;

namespace System.Windows.Xps.Serialization;

#nullable disable annotations

/// <summary>
/// Serializes objects as XPS parts in the background of the dispatcher of the thread that created the manager. Saving returns at once;
/// the work is split into pieces below a page (the start of a page, its own drawing, each of its children, its end), each of which is
/// one item of background work, and <see cref="XpsSerializationCompleted"/> reports the end.
/// </summary>
[SuppressMessage("Design", "SST2304", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Design", "RCS1159", Justification = "WPF declares these events with their own delegate types.")]
[SuppressMessage("Naming", "RCS1047", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
[SuppressMessage("Naming", "SST1321", Justification = "WPF declares these event-based asynchronous members with the Async suffix.")]
public sealed class XpsSerializationManagerAsync : XpsSerializationManager
{
    /// <summary>The dispatcher the background work runs on.</summary>
    private readonly Dispatcher _dispatcher = Dispatcher.CurrentDispatcher;

    /// <summary>The saved objects that wait to be written; a null entry is the commit of a batch.</summary>
    private readonly Queue<IEnumerator<bool>> _pending = new();

    /// <summary>Stores the subscribers of the completion event.</summary>
    private XpsSerializationCompletedEventHandler _xpsSerializationCompleted;

    /// <summary>Stores the steps of the object that is being written.</summary>
    private IEnumerator<bool> _current;

    /// <summary>Stores whether the work was canceled or has failed, after which nothing more is written.</summary>
    private bool _isCanceled;

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationManagerAsync"/> class.</summary>
    /// <param name="packagingPolicy">The policy the parts are written through.</param>
    /// <param name="batchMode">True to write every saved visual as a page of one document, which <see cref="Commit"/> completes.</param>
    public XpsSerializationManagerAsync(BasePackagingPolicy packagingPolicy, bool batchMode)
        : base(packagingPolicy, batchMode)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="XpsSerializationManagerAsync"/> class that hands its pages to a sink instead of writing XPS parts.</summary>
    /// <param name="pageSink">The sink the pages go to.</param>
    /// <param name="batchMode">Whether every saved visual becomes a page of one document.</param>
    internal XpsSerializationManagerAsync(IPrintPageSink pageSink, bool batchMode)
        : base(pageSink, batchMode)
    {
    }

    /// <summary>Occurs on the dispatcher when the saved objects have been written, the work was canceled or it has failed.</summary>
    public event XpsSerializationCompletedEventHandler XpsSerializationCompleted
    {
        add => _xpsSerializationCompleted += value;
        remove => _xpsSerializationCompleted -= value;
    }

    /// <summary>Gets a value indicating whether background work is waiting or running.</summary>
    private bool IsWorkPending => !_isCanceled && (_current is not null || _pending.Count > 0);

    /// <summary>Stops the background work. The completion event reports the cancellation.</summary>
    public void CancelAsync()
    {
        _isCanceled = true;
        PostCompleted(new(true, null, null));
    }

    /// <summary>Completes the document and the sequence of a batch, after the visuals saved so far have been written. The call returns when that is done.</summary>
    public override void Commit()
    {
        if (!IsBatchMode || !IsSimulating)
        {
            return;
        }

        WaitForPendingWork();
        _pending.Enqueue(null);
        PostStep();
        WaitForPendingWork();
    }

    /// <summary>Checks an object, opens the parts that wrap it and queues its pages to be written in the background.</summary>
    /// <param name="serializedObject">The object to serialize, as for <see cref="XpsSerializationManager.SaveAsXaml"/>.</param>
    /// <exception cref="XpsSerializationException">The object is of a kind that cannot be serialized.</exception>
    public override void SaveAsXaml(object serializedObject)
    {
        _pending.Enqueue(BeginSave(serializedObject));
        PostStep();
    }

    /// <summary>Ends a dispatcher frame.</summary>
    /// <param name="state">The frame.</param>
    /// <returns>Nothing.</returns>
    private static object ExitFrame(object state)
    {
        ((DispatcherFrame)state).Continue = false;
        return null;
    }

    /// <summary>Queues one step of the background work.</summary>
    private void PostStep() => _ = _dispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(RunStep), null);

    /// <summary>Queues the completion event.</summary>
    /// <param name="e">The outcome.</param>
    private void PostCompleted(XpsSerializationCompletedEventArgs e) =>
        _ = _dispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(RaiseCompleted), e);

    /// <summary>Raises the completion event.</summary>
    /// <param name="state">The outcome.</param>
    /// <returns>Nothing.</returns>
    private object RaiseCompleted(object state)
    {
        _xpsSerializationCompleted?.Invoke(this, (XpsSerializationCompletedEventArgs)state);
        return null;
    }

    /// <summary>Runs one step of the background work. A failure ends the work and is reported by the completion event.</summary>
    /// <param name="state">Not used.</param>
    /// <returns>Nothing.</returns>
    private object RunStep(object state)
    {
        if (_isCanceled)
        {
            return null;
        }

        try
        {
            Step();
        }
        catch (Exception error)
        {
            _isCanceled = true;
            PostCompleted(new(false, null, error));
        }

        return null;
    }

    /// <summary>Writes the next page of the object that is being written, or starts the next saved object.</summary>
    private void Step()
    {
        if (_current is null)
        {
            if (!_pending.TryDequeue(out var next))
            {
                return;
            }

            if (next is null)
            {
                base.Commit();
                PostCompleted(new(false, null, null));
                return;
            }

            _current = next;
        }

        if (_current.MoveNext())
        {
            PostStep();
            return;
        }

        _current.Dispose();
        _current = null;
        if (IsBatchMode)
        {
            // Another visual of the batch may wait for its turn.
            PostStep();
            return;
        }

        PostCompleted(new(false, null, null));
    }

    /// <summary>Lets the dispatcher run its background work until nothing of this manager waits or runs.</summary>
    private void WaitForPendingWork()
    {
        do
        {
            var frame = new DispatcherFrame();
            _ = _dispatcher.BeginInvoke(DispatcherPriority.Background, new DispatcherOperationCallback(ExitFrame), frame);
            Dispatcher.PushFrame(frame);
        }
        while (IsWorkPending);
    }
}
