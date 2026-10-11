// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/ActiveXContainer.cs.
using RPF.Platform.Windows.Interop;
using RPF.Presentation;

namespace RPF.Platform.Windows;

/// <summary>The container of a hosted ActiveX control: the object that implements <c>IOleContainer</c> and <c>IOleInPlaceFrame</c> for it.</summary>
internal sealed unsafe partial class ActiveXContainer : IComInterfaceSource, IDisposable
{
    /// <summary>The host the container reports to.</summary>
    private readonly IActiveXControlOwner _owner;

    /// <summary>The control the container holds.</summary>
    private readonly ActiveXNativeControl _control;

    /// <summary>The <c>IOleContainer</c> interface, which also answers <c>IUnknown</c>.</summary>
    private ComCallable? _container;

    /// <summary>The <c>IOleInPlaceFrame</c> interface.</summary>
    private ComCallable? _frame;

    /// <summary>Records that the control has the user interface.</summary>
    private bool _isUIActive;

    /// <summary>Records that the interfaces were released.</summary>
    private bool _isDisposed;

    /// <summary>Initializes a new instance of the <see cref="ActiveXContainer"/> class.</summary>
    /// <param name="owner">The host the container reports to.</param>
    /// <param name="control">The control the container holds.</param>
    internal ActiveXContainer(IActiveXControlOwner owner, ActiveXNativeControl control)
    {
        _owner = owner;
        _control = control;
    }

    /// <summary>Gets whether the control has the user interface.</summary>
    internal bool IsUIActive => _isUIActive;

    /// <summary>Gets the <c>IOleContainer</c> interface pointer, which the container owns.</summary>
    internal nint ContainerPointer => Container.Pointer;

    /// <summary>Gets the <c>IOleInPlaceFrame</c> interface pointer, which the container owns.</summary>
    internal nint FramePointer => Frame.Pointer;

    /// <summary>Gets the <c>IOleContainer</c> callable, which is created on first use.</summary>
    private ComCallable Container => _container ??= new(this, ContainerTable);

    /// <summary>Gets the <c>IOleInPlaceFrame</c> callable, which is created on first use.</summary>
    private ComCallable Frame => _frame ??= new(this, FrameTable);

    /// <inheritdoc/>
    public bool Implements(in Guid iid) => Find(iid) != 0;

    /// <inheritdoc/>
    public nint Find(in Guid iid)
    {
        if (iid == OleConstants.IUnknown || iid == ActiveXOle.IOleContainer || iid == ActiveXOle.IParseDisplayName)
        {
            return Container.Pointer;
        }

        return iid == ActiveXOle.IOleInPlaceFrame || iid == ActiveXOle.IOleInPlaceUIWindow || iid == ActiveXOle.IOleWindow ? Frame.Pointer : 0;
    }

    /// <summary>Releases the interfaces of the container.</summary>
    public void Dispose()
    {
        if (_isDisposed)
        {
            return;
        }

        _isDisposed = true;
        _ = _container?.Release();
        _ = _frame?.Release();
    }

    /// <summary>Records that the control took the user interface.</summary>
    internal void OnUIActivate() => _isUIActive = true;

    /// <summary>Records that the control gave up the user interface.</summary>
    internal void OnUIDeactivate() => _isUIActive = false;

    /// <summary>Answers <c>IOleWindow::GetWindow</c> for the frame: the frame window is the parent window of the control.</summary>
    /// <param name="window">Receives the parent window.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int GetWindow(nint* window)
    {
        if (window is null)
        {
            return OleConstants.InvalidPointer;
        }

        *window = _owner.ParentHandle;
        return OleConstants.Ok;
    }

    /// <summary>Answers <c>IOleContainer::EnumObjects</c> with the control, which is the only embedded object, when it is asked for embeddings or is running.</summary>
    /// <param name="flags">The <c>OLECONTF_</c> flags.</param>
    /// <param name="enumerator">Receives the <c>IEnumUnknown</c> interface.</param>
    /// <returns>The <c>HRESULT</c>.</returns>
    internal int EnumObjects(uint flags, nint* enumerator)
    {
        if (enumerator is null)
        {
            return OleConstants.InvalidPointer;
        }

        var unknown = _control.Unknown;
        var listed = unknown != 0
            && ((flags & ActiveXOle.ContainedEmbeddings) != 0 || ((flags & ActiveXOle.ContainedOnlyIfRunning) != 0 && _owner.State == ActiveXHostState.Running));
        *enumerator = ActiveXEnumUnknown.Create(listed ? [unknown] : []);
        return OleConstants.Ok;
    }
}
