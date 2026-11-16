// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows;

/// <summary>Chooses the standard cursor that shows the effect of a drag.</summary>
internal static class DragDropCursors
{
    /// <summary>Gets the cursor for an effect of a drag.</summary>
    /// <param name="effects">The effect the target applies.</param>
    /// <returns>The no-drop cursor when nothing can be dropped; otherwise, the arrow.</returns>
    internal static Cursor For(DragDropEffects effects) => effects == DragDropEffects.None ? Cursors.No : Cursors.Arrow;
}
