// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using RPF.Platform.Windows.Interop;

namespace RPF.Platform.Windows;

/// <summary>The shell's drag and drop helper, which draws the drag image next to the pointer as Explorer shows it. Tests replace it.</summary>
internal interface IShellDragHelper : IDisposable
{
    /// <summary>Gives the shell the image of a drag that this process starts, through <c>IDragSourceHelper::InitializeFromBitmap</c>.</summary>
    /// <param name="image">The drag image.</param>
    /// <param name="dataObject">The <c>IDataObject</c> interface pointer of the drag; the shell stores its private formats in it.</param>
    /// <returns><see langword="true"/> when the shell accepted the image.</returns>
    bool InitializeSource(in DragImageRecord image, nint dataObject);

    /// <summary>Tells the shell that a drag entered the target, through <c>IDropTargetHelper::DragEnter</c>.</summary>
    /// <param name="window">The window that is the target.</param>
    /// <param name="dataObject">The <c>IDataObject</c> interface pointer of the drag.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The <c>DROPEFFECT_</c> the target applies.</param>
    void TargetEnter(nint window, nint dataObject, PointL point, uint effect);

    /// <summary>Tells the shell that a drag moved over the target, through <c>IDropTargetHelper::DragOver</c>.</summary>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The <c>DROPEFFECT_</c> the target applies.</param>
    void TargetOver(PointL point, uint effect);

    /// <summary>Tells the shell that a drag left the target, through <c>IDropTargetHelper::DragLeave</c>.</summary>
    void TargetLeave();

    /// <summary>Tells the shell that the data was dropped on the target, through <c>IDropTargetHelper::Drop</c>.</summary>
    /// <param name="dataObject">The <c>IDataObject</c> interface pointer of the drag.</param>
    /// <param name="point">The screen point.</param>
    /// <param name="effect">The <c>DROPEFFECT_</c> the target applied.</param>
    void TargetDrop(nint dataObject, PointL point, uint effect);
}
