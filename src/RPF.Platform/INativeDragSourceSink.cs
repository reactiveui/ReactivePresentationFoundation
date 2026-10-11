// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Platform;

/// <summary>Receives the progress of a drag that was started from a window.</summary>
internal interface INativeDragSourceSink
{
    /// <summary>Reports the effect the destination would apply when the data is dropped now.</summary>
    /// <param name="effect">The effect.</param>
    void EffectChanged(DragDropEffects effect);

    /// <summary>Reports that the data was dropped and taken.</summary>
    /// <param name="effect">The effect the destination applied.</param>
    void Completed(DragDropEffects effect);

    /// <summary>Reports that the drag was cancelled.</summary>
    void Cancelled();
}
