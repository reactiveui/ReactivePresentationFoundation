// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/StickyNote/StickyNoteContentControl.cs.
namespace MS.Internal.Controls.StickyNote;

/// <summary>Creates the content of sticky notes.</summary>
internal static class StickyNoteContents
{
    /// <summary>Creates the content for a type of note from the part of the template that holds it.</summary>
    /// <param name="type">The type of the note.</param>
    /// <param name="content">The part of the template that holds the content: a rich text box for text, an ink canvas for ink.</param>
    /// <returns>The content.</returns>
    internal static IStickyNoteContent Create(StickyNoteType type, UIElement? content) => type switch
    {
        StickyNoteType.Text when content is RichTextBox textBox => new StickyNoteTextContent(textBox),
        StickyNoteType.Ink when content is InkCanvas canvas => new StickyNoteInkContent(canvas),
        _ => throw new InvalidOperationException(MissingPart(type)),
    };

    /// <summary>Gets the message for a template that lacks the part that holds the content.</summary>
    /// <param name="type">The type of the note.</param>
    /// <returns>The message.</returns>
    private static string MissingPart(StickyNoteType type) =>
        $"The template of the {type} sticky note has no {(type == StickyNoteType.Text ? nameof(RichTextBox) : nameof(InkCanvas))} named {PresentationUIResources.NoteContentName}.";
}
