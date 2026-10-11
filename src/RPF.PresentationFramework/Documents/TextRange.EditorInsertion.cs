// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Preserves the final run when an editor appends text at a run boundary.</summary>
public partial class TextRange
{
    /// <summary>Inserts editor text without replacing the surrounding document topology.</summary>
    /// <param name="text">The appended text.</param>
    internal void InsertEditorText(string text)
    {
        if (!IsEmpty || !SupportsStructuralSelection() || Start.Parent is not Run run)
        {
            throw new InvalidOperationException("An editor insertion requires a collapsed run position.");
        }

        var normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Replace("\n", "\r\n", StringComparison.Ordinal);
        if (normalized.Contains('\n'))
        {
            // WPF's split replaces the opening formatting edge even when the paragraph instance is retained.
            Start.Document.RecordParagraphOpeningReplacement(Start.Paragraph!);
        }

        var offset = Start.SymbolOffset - run.ContentStart.SymbolOffset;
        ReplaceStructuralRun(Start.Paragraph!, false, run, offset, 0, normalized);
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
