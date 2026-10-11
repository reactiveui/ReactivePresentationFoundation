// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRangeBase.cs.
namespace System.Windows.Controls.Primitives;

/// <summary>Holds the overtype mode of a text editing control, which the Insert key switches.</summary>
public abstract partial class TextBoxBase
{
    /// <summary>Gets or sets whether typed text replaces the character after the caret instead of moving it on.</summary>
    internal bool IsOvertype { get; set; }

    /// <summary>Gets the number of characters that text typed at the caret replaces: the character after an empty selection in overtype mode, except at a line end.</summary>
    /// <param name="text">The text of the control.</param>
    /// <param name="caret">The caret offset.</param>
    /// <param name="selectionLength">The length of the selection.</param>
    /// <param name="typed">The typed text.</param>
    /// <returns>The number of UTF-16 units to replace, which is zero outside overtype mode.</returns>
    internal int OvertypeLength(string text, int caret, int selectionLength, string typed) =>
        IsOvertype && selectionLength == 0 && !string.Equals(typed, "\t", StringComparison.Ordinal) ? Documents.TextEditorWordBreaker.OvertypeLength(text, caret) : 0;
}
