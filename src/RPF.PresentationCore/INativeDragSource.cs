// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation;

/// <summary>Starts a drag with the service of the operating system.</summary>
public interface INativeDragSource
{
    /// <summary>Starts a drag with the data and reports its progress.</summary>
    /// <param name="data">The dragged data.</param>
    /// <param name="allowedEffects">The effects the drag source allows.</param>
    /// <param name="progress">Receives the progress of the drag.</param>
    /// <returns><see langword="true"/> when the operating system started the drag; otherwise, the drag runs inside the process.</returns>
    bool TryBegin(IDataObject data, DragDropEffects allowedEffects, INativeDragProgress progress);

    /// <summary>Cancels the drag that was started.</summary>
    void Cancel();
}
