// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace RPF.Presentation;

/// <summary>Receives the progress of a drag that the operating system runs.</summary>
public interface INativeDragProgress
{
    /// <summary>Reports the effect the destination would apply when the data is dropped now.</summary>
    /// <param name="effect">The effect.</param>
    void EffectChanged(DragDropEffects effect);

    /// <summary>Reports that the data was dropped.</summary>
    /// <param name="effect">The effect the destination applied.</param>
    void Completed(DragDropEffects effect);

    /// <summary>Reports that the drag was cancelled or that nobody took the data.</summary>
    void Cancelled();
}
