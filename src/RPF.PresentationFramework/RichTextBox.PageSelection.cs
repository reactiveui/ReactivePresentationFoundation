// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <content>Draws the selection that the page views of a flow document share, instead of the selection of the text box.</content>
public partial class RichTextBox
{
    /// <summary>Gets or sets the selection of the flow document whose column this text box shows, or null for a text box that draws its own selection.</summary>
    internal FlowPageSelection? PageSelection { get; set; }

    /// <summary>Gets whether a range of the text of the document that the column shows touches this column, so that a change of it has to be drawn here.</summary>
    /// <param name="start">The offset of the first character of the range.</param>
    /// <param name="end">The offset after the last character of the range.</param>
    /// <returns>Whether the range has characters in the column.</returns>
    internal bool TouchesColumn(int start, int end) =>
        end > start && end + HighlightOffset > HighlightRangeStart && start + HighlightOffset < HighlightRangeEnd;
}
