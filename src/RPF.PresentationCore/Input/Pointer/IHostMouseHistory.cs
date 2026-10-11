// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation.Input;

/// <summary>
/// Supplies the pointer positions that a host saw between two mouse events, for <c>Mouse.GetIntermediatePoints</c>, when it has a finer history than the
/// positions that were dispatched, for example because it merges several native motion events into one. This type is an RPF addition that has no WPF counterpart.
/// </summary>
public interface IHostMouseHistory
{
    /// <summary>Copies the recent pointer positions into an array.</summary>
    /// <param name="root">The top of the visual tree that the pointer is over, which the positions are relative to.</param>
    /// <param name="points">The array that receives the positions, newest first, in device-independent units relative to <paramref name="root"/>.</param>
    /// <returns>The number of positions written, or zero to let the framework answer with the positions it dispatched.</returns>
    int GetIntermediatePoints(Visual root, Point[] points);
}
