// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextRange.cs.
namespace System.Windows.Documents;

/// <content>Tells whether a range selects whole table cells.</content>
public partial class TextRange
{
    /// <summary>Gets whether the range selects whole cells of a table: its ends are in different cells of one row group, or it holds one whole cell.</summary>
    internal bool IsTableCellRange =>
        Start.Container.Document is { } document && TextEditorTables.TryGetCellRange(document, Start.Utf16Offset, End.Utf16Offset, out _);
}
