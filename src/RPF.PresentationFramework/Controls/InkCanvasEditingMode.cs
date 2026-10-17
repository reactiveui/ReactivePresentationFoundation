// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary> Specifies the editing mode for the <c>System.Windows.Controls.InkCanvas</c> . </summary>
public enum InkCanvasEditingMode
{
    /// <summary> Indicates that no action is taken when the pen sends data to the <c>System.Windows.Controls.InkCanvas</c> . </summary>
    None = 0,

    /// <summary> Indicates that ink appears on the <c>System.Windows.Controls.InkCanvas</c> when the pen sends data to it. </summary>
    Ink = 1,

    /// <summary> Indicates that the <c>System.Windows.Controls.InkCanvas</c> responds to gestures, and does not receive ink. </summary>
    GestureOnly = 2,

    /// <summary> Indicates that the <c>System.Windows.Controls.InkCanvas</c> responds to gestures, and receives ink. </summary>
    InkAndGesture = 3,

    /// <summary> Indicates that the pen selects strokes and elements on the <c>System.Windows.Controls.InkCanvas</c> . </summary>
    Select = 4,

    /// <summary> Indicates that the pen erases part of a stroke when the pen intersects the stroke. </summary>
    EraseByPoint = 5,

    /// <summary> Indicates that the pen erases an entire stroke when the pen intersects the stroke. </summary>
    EraseByStroke = 6,
}
