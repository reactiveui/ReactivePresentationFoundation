// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/TextEditorCharacters.cs.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Runs the character commands that change the size and the script position of the selected text, and enters line breaks.</summary>
public partial class RichTextBox
{
    /// <summary>Switches the font variant of the selection between one of the script variants and the normal one.</summary>
    /// <param name="variant">The script variant of the command.</param>
    private void ToggleScript(FontVariants variant)
    {
        var current = Selection.GetPropertyValue(Typography.VariantsProperty);
        Selection.ApplyPropertyValue(Typography.VariantsProperty, current is FontVariants active && active == variant ? FontVariants.Normal : variant);
    }

    /// <summary>Changes the font size by one step: of the typing that follows when nothing is selected, otherwise of each run of the selection.</summary>
    /// <param name="step">The change of the size.</param>
    private void ChangeFontSize(double step)
    {
        if (SelectedLength == 0)
        {
            ChangeTypingFontSize(step);
            return;
        }

        var start = SelectedStart;
        var end = start + SelectedLength;
        var changes = new List<(int Start, int Length, double Size)>();
        foreach (var segment in Document.GetSegments())
        {
            if (segment.IsParagraphBreak || segment.Element is not Run run)
            {
                continue;
            }

            var from = Math.Max(start, segment.Start);
            var to = Math.Min(end, segment.Start + segment.Text.Length);
            var size = (double)run.GetValue(TextElement.FontSizeProperty)!;
            var changed = Math.Clamp(size + step, OneFontPoint, MaxFontPoint);
            if (from < to && Math.Abs(changed - size) > double.Epsilon)
            {
                changes.Add((from, to - from, changed));
            }
        }

        if (changes.Count == 0)
        {
            return;
        }

        EditStructure(
            document =>
            {
                foreach (var (from, length, size) in changes)
                {
                    document.ApplyProperty(from, length, TextElement.FontSizeProperty, size);
                }
            });
    }

    /// <summary>Changes the font size of the text that is typed next.</summary>
    /// <param name="step">The change of the size.</param>
    private void ChangeTypingFontSize(double step)
    {
        var property = TextElement.FontSizeProperty;
        if (!Selection.TypingFormatting.TryGetValue(property, out var value))
        {
            var segment = FlowDocument.FindCaretSegment(Document.GetSegments(), Selection.Start.Utf16Offset);
            var source = segment?.Element ?? Document;
            value = source.GetValue(property);
            if (source.ReadInheritanceContribution(property) == InheritanceContribution.Absent)
            {
                value = GetValue(FontSizeProperty);
            }
        }

        if (value is not double size)
        {
            return;
        }

        var changed = Math.Clamp(size + step, OneFontPoint, MaxFontPoint);
        if (Math.Abs(changed - size) <= double.Epsilon)
        {
            return;
        }

        Selection.ApplyPropertyValue(TextElement.FontSizeProperty, changed);
    }

    /// <summary>Selects the character after the caret when the typed text replaces it in overtype mode.</summary>
    /// <param name="text">The typed text.</param>
    private void ExtendSelectionForOvertype(string text)
    {
        if (!IsOvertype)
        {
            return;
        }

        var length = OvertypeLength(Text, CaretOffset, SelectedLength, text);
        if (length <= 0)
        {
            return;
        }

        SelectOffsets(CaretOffset, length, true);
    }

    /// <summary>Replaces the selection with a line break element, which ends the line and not the paragraph.</summary>
    private void EnterLineBreakCore()
    {
        VerifyAccess();
        _previous = Capture();
        _editingSelection = true;
        var after = 0;
        try
        {
            Document.BeginChange();
            try
            {
                if (SelectedLength > 0)
                {
                    Selection.Text = string.Empty;
                }

                after = Selection.Start.InsertLineBreak().Utf16Offset;
            }
            finally
            {
                Document.EndChange();
            }

            SelectOffsets(after, 0, true, Documents.LogicalDirection.Forward);
        }
        finally
        {
            _editingSelection = false;
        }

        _previous = Capture();
    }
}
