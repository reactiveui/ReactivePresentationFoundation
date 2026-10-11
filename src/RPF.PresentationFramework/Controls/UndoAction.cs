// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary> How the undo stack caused or is affected by a text change. </summary>
public enum UndoAction
{
    /// <summary> This change will not affect the undo stack at all. </summary>
    None = 0,

    /// <summary> This change will merge into the previous undo unit. </summary>
    Merge = 1,

    /// <summary> This change is the result of a call to Undo(). </summary>
    Undo = 2,

    /// <summary> This change is the result of a call to Redo(). </summary>
    Redo = 3,

    /// <summary> This change will clear the undo stack. </summary>
    Clear = 4,

    /// <summary> This change will create a new undo unit. </summary>
    Create = 5,
}
