// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <content>Runs asynchronous CLR accessors without moving binding state off its dispatcher.</content>
internal sealed partial class BindingValueObserver
{
    /// <summary>Retains the requests belonging to the current source resolution.</summary>
    private AsyncRead?[]? _asyncReads;

    /// <summary>Preserves completed path slots while an asynchronous continuation transfers its value.</summary>
    private bool _continuingAsync;

    /// <summary>Identifies the latest source write admitted on the dispatcher.</summary>
    private ulong _asyncWriteRevision;

    /// <summary>Gets whether a source accessor is awaiting a worker result.</summary>
    internal bool IsAsyncPending => _asyncReads is not null && Array.Exists(_asyncReads, static read => read is { Complete: false });

    /// <summary>Gets whether an unresolved intermediate owner prevents a source write.</summary>
    internal bool IsAsyncIntermediatePending => IsAsyncPending && !IsAsyncLeafPending;

    /// <summary>Gets whether an admitted worker result is being transferred.</summary>
    internal bool IsAsyncCompletion => _continuingAsync;

    /// <summary>Gets whether the pending request is the resolved writable leaf rather than an intermediate owner.</summary>
    private bool IsAsyncLeafPending => _asyncReads is { Length: > 0 } && _asyncReads[^1] is { Complete: false } && _owner is not null && _leaf is not null;

    /// <summary>Schedules a CLR source write and returns its result to the dispatcher.</summary>
    /// <param name="value">The converted proposal.</param>
    /// <param name="completed">The dispatcher completion handler.</param>
    /// <returns>Whether a worker accepted the write.</returns>
    internal bool TrySetAsyncValue(object? value, Action<Exception?> completed)
    {
        if (_owner is null || _leaf is null || !UsesAsyncAccessor(_owner, _leaf))
        {
            return false;
        }

        var owner = _owner;
        var accessor = _leaf;
        var revision = ++_asyncWriteRevision;
        var direct = owner is not INotifyPropertyChanged && ResolveParameterAccessor(_segments.Length - 1) is not Reflection.PropertyInfo;
        var dispatcher = _target.Dispatcher;
        _ = System.Threading.ThreadPool.QueueUserWorkItem(
            static state =>
            {
                var (observer, owner, accessor, value, direct, revision, dispatcher, completed) = state;
                Exception? failure = null;
                try
                {
                    SetAccessorValue(accessor, owner, value, direct);
                }
                catch (Exception exception)
                {
                    failure = exception;
                }

                QueueAsyncCompletion(dispatcher, () =>
                {
                    if (observer._disposed || revision != observer._asyncWriteRevision || !ReferenceEquals(owner, observer._owner) || !ReferenceEquals(accessor, observer._leaf))
                    {
                        return;
                    }

                    completed(failure);
                });
            },
            (this, owner, accessor, value, direct, revision, dispatcher, completed),
            preferLocal: false);
        return true;
    }

    /// <summary>Schedules worker completion only while its dispatcher accepts work.</summary>
    /// <param name="dispatcher">The target's captured dispatcher.</param>
    /// <param name="completed">The owner-thread continuation.</param>
    private static void QueueAsyncCompletion(Threading.Dispatcher dispatcher, Action completed)
    {
        if (dispatcher.HasShutdownStarted || dispatcher.HasShutdownFinished)
        {
            return;
        }

        try
        {
            _ = dispatcher.BeginInvoke(completed);
        }
        catch (InvalidOperationException) when (dispatcher.HasShutdownStarted)
        {
            // The dispatcher stopped between the lifetime check and queue admission.
        }
    }

    /// <summary>Retires outstanding reads before resolving a newly requested source value.</summary>
    private void ResetAsyncReads()
    {
        if (_continuingAsync)
        {
            return;
        }

        _asyncReads = null;
    }

    /// <summary>Keeps dependency object access, including ordinary CLR wrappers, on the dispatcher.</summary>
    /// <param name="owner">The source owner.</param>
    /// <param name="accessor">The resolved accessor.</param>
    /// <returns>Whether the accessor runs on a worker.</returns>
    private bool UsesAsyncAccessor(object owner, object accessor) => _binding.IsAsync && owner is not DependencyObject && accessor is not DependencyProperty;

    /// <summary>Returns an admitted worker result or schedules the accessor once.</summary>
    /// <param name="accessor">The immutable accessor identity.</param>
    /// <param name="owner">The captured source owner.</param>
    /// <param name="index">The path slot.</param>
    /// <returns>The available value or the pending sentinel.</returns>
    private object? ReadAsyncAccessor(object accessor, object owner, int index)
    {
        _asyncReads ??= new AsyncRead?[_segments.Length];
        if (_asyncReads[index] is { } cached && ReferenceEquals(cached.Owner, owner) && ReferenceEquals(cached.Accessor, accessor))
        {
            return cached.Complete ? cached.Value : DependencyProperty.UnsetValue;
        }

        var request = new AsyncRead(owner, accessor, index, _readSourceOnlyLeaf);
        _asyncReads[index] = request;
        var dispatcher = _target.Dispatcher;
        var receiver = new WeakReference<BindingValueObserver>(this);
        _ = System.Threading.ThreadPool.QueueUserWorkItem(
            static state =>
            {
                var (request, dispatcher, receiver) = state;
                object? value;
                Exception? failure = null;
                try
                {
                    value = GetAccessorValue(request.Accessor, request.Owner);
                }
                catch (Exception exception)
                {
                    value = DependencyProperty.UnsetValue;
                    failure = exception;
                }

                QueueAsyncCompletion(dispatcher, () =>
                {
                    if (!receiver.TryGetTarget(out var observer))
                    {
                        return;
                    }

                    observer.CompleteAsyncRead(request, value, failure);
                });
            },
            (request, dispatcher, receiver),
            preferLocal: false);
        return DependencyProperty.UnsetValue;
    }

    /// <summary>Admits a result only while its owner and request remain selected.</summary>
    /// <param name="request">The completed worker request.</param>
    /// <param name="value">The worker result.</param>
    /// <param name="failure">The captured getter failure.</param>
    private void CompleteAsyncRead(AsyncRead request, object? value, Exception? failure)
    {
        if (_disposed || _asyncReads is null || !ReferenceEquals(_asyncReads[request.Index], request))
        {
            return;
        }

        if (failure is not null)
        {
            if (BindingExpression.IsCriticalException(failure))
            {
                Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
            }

            // WPF retains the pending fallback after an asynchronous getter fails.
            return;
        }

        request.Complete = true;
        request.Value = value;
        _continuingAsync = true;
        try
        {
            Refresh(readSourceOnlyLeaf: request.ReadSourceOnlyLeaf);
            _changed();
        }
        finally
        {
            _continuingAsync = false;
        }
    }

    /// <summary>Captures a worker read independently of mutable source-path state.</summary>
    /// <param name="owner">The source owner.</param>
    /// <param name="accessor">The source accessor.</param>
    /// <param name="index">The path slot.</param>
    /// <param name="readSourceOnlyLeaf">Whether an explicit source-only read includes the leaf.</param>
    private sealed class AsyncRead(object owner, object accessor, int index, bool readSourceOnlyLeaf)
    {
        /// <summary>Gets the captured source owner.</summary>
        internal object Owner { get; } = owner;

        /// <summary>Gets the captured source accessor.</summary>
        internal object Accessor { get; } = accessor;

        /// <summary>Gets the path slot.</summary>
        internal int Index { get; } = index;

        /// <summary>Gets whether this read belongs to an explicit source-only target update.</summary>
        internal bool ReadSourceOnlyLeaf { get; } = readSourceOnlyLeaf;

        /// <summary>Gets or sets whether the worker result has been admitted.</summary>
        internal bool Complete { get; set; }

        /// <summary>Gets or sets the admitted worker result.</summary>
        internal object? Value { get; set; }
    }
}
