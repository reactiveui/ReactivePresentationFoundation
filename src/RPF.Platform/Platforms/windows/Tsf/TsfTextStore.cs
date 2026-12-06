// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextStore.cs.
using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The text store of a window: it implements <c>ITextStoreACP</c> and <c>ITfContextOwnerCompositionSink</c> for native code over a <see cref="TsfTextStoreModel"/>.</summary>
internal sealed unsafe partial class TsfTextStore : IComTarget, IDisposable
{
    /// <summary>The function table of <c>ITextStoreACP</c>.</summary>
    private static readonly nint* StoreVtable = BuildStoreVtable();

    /// <summary>The function table of <c>ITfContextOwnerCompositionSink</c>.</summary>
    private static readonly nint* CompositionVtable = BuildCompositionVtable();

    /// <summary>The object that native code calls through for the text store, created when native code first asks for it.</summary>
    private ComCallable? _store;

    /// <summary>The object that native code calls through for the composition sink, which shares the references of the store.</summary>
    private ComCallable? _composition;

    /// <summary>The reference that keeps the sink of the text services alive, or null while none is advised.</summary>
    private ComReference? _sinkReference;

    /// <summary>The sink of the text services, or zero while none is advised.</summary>
    private nint _sink;

    /// <summary>Whether a write lock was asked for while a read lock was held.</summary>
    private bool _pendingWrite;

    /// <summary>Initializes a new instance of the <see cref="TsfTextStore"/> class.</summary>
    /// <param name="model">The document that the store shows.</param>
    /// <param name="window">The window handle that <c>GetWnd</c> answers.</param>
    internal TsfTextStore(TsfTextStoreModel model, nint window)
    {
        Model = model;
        Window = window;
        ReadViewExtent = TsfRanges.ReadExtent;
    }

    /// <summary>Gets the document that the store shows.</summary>
    internal TsfTextStoreModel Model { get; }

    /// <summary>Gets the window handle that <c>GetWnd</c> answers.</summary>
    internal nint Window { get; }

    /// <summary>Gets or sets the reader of the extent of a composition view or range, which tests replace.</summary>
    internal Func<nint, bool, (int Start, int End)?> ReadViewExtent { get; set; }

    /// <summary>Gets or sets the caret rectangle in screen pixels, or null when the layout is not known.</summary>
    internal NativeRect? CaretScreenRectangle { get; set; }

    /// <summary>Gets or sets the client area of the window in screen pixels.</summary>
    internal NativeRect ClientScreenRectangle { get; set; }

    /// <summary>Gets the interface pointer of <c>ITextStoreACP</c>; the store owns one reference.</summary>
    internal nint Pointer => Callable.Pointer;

    /// <summary>Gets the object that native code calls through for the text store.</summary>
    internal ComCallable Callable => _store ??= CreateStore();

    /// <summary>Gets the object that native code calls through for the composition sink.</summary>
    internal ComCallable CompositionCallable => _composition ??= new(this, CompositionVtable, Callable);

    /// <summary>Gets a value indicating whether the text services advised a sink.</summary>
    internal bool HasSink => _sinkReference is not null;

    /// <inheritdoc />
    public bool Implements(in Guid iid) => iid == OleConstants.IUnknown || iid == TsfConstants.TextStoreAcp || iid == TsfConstants.ContextOwnerCompositionSink;

    /// <inheritdoc />
    public ComCallable? Find(in Guid iid, ComCallable self)
    {
        if (iid == OleConstants.IUnknown || iid == TsfConstants.TextStoreAcp)
        {
            return Callable;
        }

        return iid == TsfConstants.ContextOwnerCompositionSink ? CompositionCallable : null;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _sinkReference?.Dispose();
        _sinkReference = null;
        _sink = 0;
        _ = Callable.Release();
    }

    /// <summary>Tells the text services that the text and selection of the document were replaced by the control.</summary>
    /// <param name="oldLength">The length of the document before.</param>
    internal void NotifyReplaced(int oldLength)
    {
        if (_sink == 0 || Model.IsComposing)
        {
            return;
        }

        _ = TsfClient.OnTextChange(_sink, 0, oldLength, Model.Length);
        _ = TsfClient.OnSelectionChange(_sink);
    }

    /// <summary>Tells the text services that the layout changed, so that they ask for the caret rectangle again.</summary>
    internal void NotifyLayoutChanged()
    {
        if (_sink != 0)
        {
            _ = TsfClient.OnLayoutChange(_sink, 0);
        }
    }

    /// <summary>Keeps the sink that the text services advised.</summary>
    /// <param name="interfaceId">The interface the sink implements.</param>
    /// <param name="sink">The sink, which the store takes a reference to.</param>
    /// <returns>The result code.</returns>
    internal int AdviseSink(Guid interfaceId, nint sink)
    {
        if (interfaceId != TsfConstants.TextStoreAcpSink)
        {
            return OleConstants.NoInterface;
        }

        if (_sinkReference is not null)
        {
            return TsfConstants.AdviseLimit;
        }

        var hr = ComClient.QueryInterface(sink, TsfConstants.TextStoreAcpSink, out var found);
        if (OleConstants.Failed(hr))
        {
            return hr;
        }

        _sinkReference = ComReference.Acquire(found);
        _sink = found;
        _ = ComClient.Release(found);
        return OleConstants.Ok;
    }

    /// <summary>Forgets the sink.</summary>
    /// <returns>The result code.</returns>
    internal int UnadviseSink()
    {
        if (_sinkReference is not { } reference)
        {
            return OleConstants.Unexpected;
        }

        reference.Dispose();
        _sinkReference = null;
        _sink = 0;
        return OleConstants.Ok;
    }

    /// <summary>Grants a lock to the text services, as <c>ITextStoreACP::RequestLock</c> does.</summary>
    /// <param name="flags">The lock flags.</param>
    /// <param name="result">Receives the result of the sink, or <c>TS_S_ASYNC</c> when the lock is granted later.</param>
    /// <returns>The result code of the request.</returns>
    internal int RequestLock(int flags, out int result)
    {
        result = OleConstants.Ok;
        if (_sink == 0 || flags == 0)
        {
            return _sink == 0 ? OleConstants.Unexpected : OleConstants.InvalidArgument;
        }

        if (Model.Lock != 0)
        {
            // The caller holds a read lock and asks for a write lock: it is granted when the read lock call returns.
            if ((Model.Lock & TsfConstants.LockWrite) != 0 || (flags & TsfConstants.LockWrite) == 0 || (flags & TsfConstants.LockSync) != 0)
            {
                return OleConstants.Unexpected;
            }

            _pendingWrite = true;
            result = TsfConstants.AsyncLock;
            return OleConstants.Ok;
        }

        result = Grant(flags & TsfConstants.LockReadWrite);
        while (_pendingWrite)
        {
            _pendingWrite = false;
            _ = Grant(TsfConstants.LockReadWrite);
        }

        return OleConstants.Ok;
    }

    /// <summary>Creates the object that native code calls through for the text store.</summary>
    /// <returns>The object, which frees the composition sink with it.</returns>
    private ComCallable CreateStore() => new(this, StoreVtable) { Destroyed = FreeComposition };

    /// <summary>Frees the composition sink object when the last reference to the store is released.</summary>
    private void FreeComposition() => _composition?.FreeShared();

    /// <summary>Calls the sink with a lock and takes the lock back.</summary>
    /// <param name="flags">The lock flags.</param>
    /// <returns>The result of the sink.</returns>
    private int Grant(int flags)
    {
        Model.Acquire(flags);
        try
        {
            return TsfClient.OnLockGranted(_sink, flags);
        }
        finally
        {
            Model.Release();
        }
    }
}
