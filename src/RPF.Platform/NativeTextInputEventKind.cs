// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform;

/// <summary>Names the kinds of notification that a native input method sends to a window.</summary>
internal enum NativeTextInputEventKind
{
    /// <summary>The preedit text changed.</summary>
    Preedit = 1,

    /// <summary>The input method committed text.</summary>
    Commit = 2,

    /// <summary>The input method asks to delete text around the caret.</summary>
    DeleteSurroundingText = 3,

    /// <summary>The user changed the open status, the conversion mode or the sentence mode of the input method.</summary>
    ModeChanged = 4,
}
