// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <summary>Maps one rendered line to its original editable text range.</summary>
/// <param name="Start">The original UTF-16 start offset.</param>
/// <param name="Length">The original UTF-16 length.</param>
/// <param name="EndsParagraph">Whether this is the final visual line before an explicit line break or document end.</param>
internal readonly record struct TextBoxVisualLine(int Start, int Length, bool EndsParagraph)
{
    /// <summary>Gets the exclusive original-text end offset.</summary>
    internal int End => Start + Length;
}
