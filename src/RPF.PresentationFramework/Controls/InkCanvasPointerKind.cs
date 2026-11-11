// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>The kinds of pointer interaction an <see cref="InkCanvas"/> tracks.</summary>
internal enum InkCanvasPointerKind
{
    /// <summary>Collecting a stroke.</summary>
    Ink,

    /// <summary>Erasing strokes.</summary>
    Erase,

    /// <summary>Drawing a selection lasso.</summary>
    Lasso,

    /// <summary>Dragging the selection.</summary>
    Move,

    /// <summary>Resizing the selection.</summary>
    Resize,
}
