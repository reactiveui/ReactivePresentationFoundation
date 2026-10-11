// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Provider;

namespace RPF.UiaCore;

/// <summary>Lets a text provider report where its caret is, as <c>ITextProvider2::GetCaretRange</c> of Windows UI Automation does.</summary>
/// <remarks>This additive RPF capability has no WPF counterpart. A text provider that does not implement it reports the start of its first selected range as the caret.</remarks>
public interface ITextCaretProvider
{
    /// <summary>Gets the range at the caret.</summary>
    /// <param name="isActive"><see langword="true"/> when the text control has the keyboard focus and shows the caret.</param>
    /// <returns>The empty range at the caret, or <see langword="null"/> when the control has no caret.</returns>
    ITextRangeProvider? GetCaretRange(out bool isActive);
}
