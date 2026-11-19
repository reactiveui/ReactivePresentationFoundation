// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Reaches the view that shows the document of a rich text box inside the content host of its template, as the tests of the editor use it.</summary>
internal static class RichTextBoxTestViews
{
    /// <summary>The name of the template part that hosts the document.</summary>
    internal const string ContentHostName = "PART_ContentHost";

    /// <summary>The thickness of the border of the Aero2 template, which is where the document starts inside the rich text box.</summary>
    internal const double TemplateBorder = 1;

    /// <summary>Gets the view that shows the document.</summary>
    /// <param name="editor">The rich text box.</param>
    /// <returns>The view.</returns>
    internal static UIElement View(RichTextBox editor)
    {
        _ = editor.ApplyTemplate();
        var host = (ScrollViewer)editor.Template!.FindName(ContentHostName, editor)!;
        return (UIElement)host.Content;
    }

    /// <summary>Gets the position of the top left corner of the view in the coordinates of the rich text box.</summary>
    /// <param name="editor">The rich text box.</param>
    /// <returns>The position.</returns>
    internal static Point Origin(RichTextBox editor) => View(editor).TranslatePoint(default, editor);

    /// <summary>Records the drawing of the view, moved to where the view sits in the rich text box.</summary>
    /// <param name="editor">The arranged rich text box.</param>
    /// <param name="drawing">The recording.</param>
    internal static void RenderDocument(RichTextBox editor, DrawingRecorder drawing)
    {
        var origin = Origin(editor);
        drawing.PushTransform(new TranslateTransform(origin.X, origin.Y));
        View(editor).RenderDrawing(drawing);
        drawing.Pop();
    }

    /// <summary>Records the drawing of the view in its own coordinates.</summary>
    /// <param name="editor">The arranged rich text box.</param>
    /// <param name="drawing">The recording.</param>
    internal static void RenderView(RichTextBox editor, DrawingRecorder drawing) => View(editor).RenderDrawing(drawing);
}
