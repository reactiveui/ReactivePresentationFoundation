// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Platform;

/// <summary>Describes one notification from a native input method, with text positions counted in UTF-16 code units.</summary>
/// <param name="Kind">The kind of notification.</param>
/// <param name="Text">The preedit or committed text, which is empty for a deletion.</param>
/// <param name="Caret">The caret index in the preedit text, or -1 when the caret goes to the end.</param>
/// <param name="Runs">The clause styles of the preedit text, or null when the input method gives none.</param>
/// <param name="DeleteBefore">The number of code units to delete before the caret.</param>
/// <param name="DeleteAfter">The number of code units to delete after the caret.</param>
internal readonly record struct NativeTextInputEvent(
    NativeTextInputEventKind Kind,
    string Text,
    int Caret,
    IReadOnlyList<ImePreeditRun>? Runs,
    int DeleteBefore,
    int DeleteAfter)
{
    /// <summary>Creates a notification for a changed preedit text.</summary>
    /// <param name="text">The preedit text.</param>
    /// <param name="caret">The caret index in the preedit text, or -1.</param>
    /// <param name="runs">The clause styles, or null.</param>
    /// <returns>The notification.</returns>
    internal static NativeTextInputEvent Preedit(string text, int caret = -1, IReadOnlyList<ImePreeditRun>? runs = null) =>
        new(NativeTextInputEventKind.Preedit, text, caret, runs, 0, 0);

    /// <summary>Creates a notification for committed text.</summary>
    /// <param name="text">The committed text.</param>
    /// <returns>The notification.</returns>
    internal static NativeTextInputEvent Commit(string text) => new(NativeTextInputEventKind.Commit, text, -1, null, 0, 0);

    /// <summary>Creates a notification that asks to delete text around the caret.</summary>
    /// <param name="before">The number of code units to delete before the caret.</param>
    /// <param name="after">The number of code units to delete after the caret.</param>
    /// <returns>The notification.</returns>
    internal static NativeTextInputEvent Delete(int before, int after) =>
        new(NativeTextInputEventKind.DeleteSurroundingText, string.Empty, -1, null, before, after);
}
