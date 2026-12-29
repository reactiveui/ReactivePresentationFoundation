// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Builds documents with a fixed font and records what an editor draws, for the tests of the flow layout.</summary>
internal static class FlowLayoutTestSupport
{
    /// <summary>The font size of the documents; with the fixed measurer a character is this wide and this tall.</summary>
    internal const double FontSize = 10;

    /// <summary>The height of a line: the line layout uses 1.4 times the font size.</summary>
    internal const double LineHeight = 14;

    /// <summary>The height of two lines.</summary>
    internal const double TwoLines = LineHeight + LineHeight;

    /// <summary>The height of half a line.</summary>
    internal const double HalfLine = 7;

    /// <summary>The width of a text of two characters.</summary>
    internal const double PairWidth = FontSize + FontSize;

    /// <summary>The width the editors are laid out in.</summary>
    internal const double EditorWidth = 200;

    /// <summary>The height the editors are laid out in.</summary>
    internal const double EditorHeight = 600;

    /// <summary>The border of the editor template, which is where the document starts.</summary>
    internal const double Inset = RichTextBoxTestViews.TemplateBorder;

    /// <summary>The width of the area the document is laid out in.</summary>
    internal const double ContentWidth = EditorWidth - Inset - Inset;

    /// <summary>The number of UTF-16 units that a paragraph of two characters takes: the characters and the paragraph break.</summary>
    internal const int PairLength = 4;

    /// <summary>The tolerance for coordinates that were computed from shares.</summary>
    internal const double Tolerance = 0.01;

    /// <summary>Creates two words per strip so placement tests exercise natural wrapping.</summary>
    /// <param name="length">The number of characters, including spaces.</param>
    /// <param name="strip">The number of characters beside the anchor.</param>
    /// <returns>Text with a break opportunity halfway across and at the end of each strip.</returns>
    internal static string BreakableText(int length, int strip) => string.Create(length, strip, static (text, width) =>
    {
        const int halves = 2;
        for (var index = 0; index < text.Length; index++)
        {
            var column = (index % width) + 1;
            text[index] = column == width || column == width / halves ? ' ' : 'x';
        }
    });

    /// <summary>Creates a document with the fixed font size.</summary>
    /// <param name="blocks">The blocks.</param>
    /// <returns>The document.</returns>
    internal static FlowDocument Document(params Block[] blocks)
    {
        var document = new FlowDocument { FontSize = FontSize };
        foreach (var block in blocks)
        {
            document.Blocks.Add(block);
        }

        return document;
    }

    /// <summary>Creates a paragraph without margins.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The paragraph.</returns>
    internal static Paragraph TextParagraph(string text) => new(new Run(text)) { Margin = default };

    /// <summary>Creates an editor for a document and lays it out.</summary>
    /// <param name="document">The document.</param>
    /// <returns>The arranged editor.</returns>
    internal static RichTextBox Create(FlowDocument document)
    {
        var editor = new RichTextBox(document)
        {
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
        };
        editor.Measure(new(EditorWidth, EditorHeight));
        editor.Arrange(new(0, 0, EditorWidth, EditorHeight));
        return editor;
    }

    /// <summary>Records the rectangles the editor draws, in the order they are drawn.</summary>
    /// <param name="editor">The arranged editor.</param>
    /// <returns>The rectangles in the coordinates of the editor.</returns>
    internal static List<DrawnRectangle> DrawnRectangles(RichTextBox editor)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(editor, drawing);
        var origin = RichTextBoxTestViews.Origin(editor);
        var result = new List<DrawnRectangle>();
        foreach (var command in drawing.Commands)
        {
            if (command is RectangleDrawCommand rectangle)
            {
                result.Add(new(rectangle.Brush, rectangle.Rect.X + origin.X, rectangle.Rect.Y + origin.Y, rectangle.Rect.Width, rectangle.Rect.Height));
            }
        }

        return result;
    }

    /// <summary>Records the text the editor draws.</summary>
    /// <param name="editor">The arranged editor.</param>
    /// <returns>The texts with their origins in the coordinates of the document view.</returns>
    internal static List<DrawnText> DrawnTexts(RichTextBox editor)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(editor, drawing);
        var result = new List<DrawnText>();
        foreach (var command in drawing.Commands)
        {
            if (command is FormattedTextDrawCommand text)
            {
                result.Add(new(text.Text.Text, text.Origin.X, text.Origin.Y));
            }
        }

        return result;
    }

    /// <summary>Records the bounds of the geometries the editor draws.</summary>
    /// <param name="editor">The arranged editor.</param>
    /// <returns>The bounds in the coordinates of the document view.</returns>
    internal static List<Rect> DrawnGeometries(RichTextBox editor)
    {
        using var drawing = new DrawingRecorder();
        RichTextBoxTestViews.RenderDocument(editor, drawing);
        var result = new List<Rect>();
        foreach (var command in drawing.Commands)
        {
            if (command is GeometryDrawCommand geometry)
            {
                result.Add(geometry.Geometry.Bounds);
            }
        }

        return result;
    }

    /// <summary>Finds the first drawn text.</summary>
    /// <param name="texts">The drawn texts.</param>
    /// <param name="text">The text.</param>
    /// <returns>The drawn text.</returns>
    internal static DrawnText Find(List<DrawnText> texts, string text)
    {
        foreach (var item in texts)
        {
            if (item.Text == text)
            {
                return item;
            }
        }

        throw new InvalidOperationException($"The text {text} was not drawn.");
    }

    /// <summary>Finds the index of the first rectangle drawn with a brush.</summary>
    /// <param name="rectangles">The drawn rectangles.</param>
    /// <param name="brush">The brush.</param>
    /// <returns>The index, or -1.</returns>
    internal static int IndexOf(List<DrawnRectangle> rectangles, Brush brush)
    {
        for (var index = 0; index < rectangles.Count; index++)
        {
            if (ReferenceEquals(rectangles[index].Brush, brush))
            {
                return index;
            }
        }

        return -1;
    }

    /// <summary>Checks whether a rectangle was drawn with a brush at a place.</summary>
    /// <param name="rectangles">The drawn rectangles.</param>
    /// <param name="brush">The brush.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>Whether such a rectangle exists.</returns>
    internal static bool HasRectangle(List<DrawnRectangle> rectangles, Brush brush, double x, double y, double width, double height)
    {
        foreach (var item in rectangles)
        {
            if (ReferenceEquals(item.Brush, brush) && Math.Abs(item.X - x) < Tolerance && Math.Abs(item.Y - y) < Tolerance
                && Math.Abs(item.Width - width) < Tolerance && Math.Abs(item.Height - height) < Tolerance)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A rectangle that was drawn.</summary>
    /// <param name="Brush">The brush, or null for an outline.</param>
    /// <param name="X">The left edge.</param>
    /// <param name="Y">The top edge.</param>
    /// <param name="Width">The width.</param>
    /// <param name="Height">The height.</param>
    internal readonly record struct DrawnRectangle(Brush? Brush, double X, double Y, double Width, double Height);

    /// <summary>A text that was drawn.</summary>
    /// <param name="Text">The text.</param>
    /// <param name="X">The left edge.</param>
    /// <param name="Y">The top edge.</param>
    internal readonly record struct DrawnText(string Text, double X, double Y);

    /// <summary>Measures characters independently of installed fonts.</summary>
    internal sealed class CharacterMeasurer : ITextMeasurer
    {
        /// <inheritdoc/>
        public Size Measure(string text, double fontSize) => new(text.Length * fontSize, fontSize);
    }

    /// <summary>Provides a fixed size for an embedded element and remembers the size it was offered.</summary>
    /// <param name="size">The desired size.</param>
    internal sealed class SizedChild(Size size) : UIElement
    {
        /// <summary>Stores the size the element asks for.</summary>
        private Size _size = size;

        /// <summary>Gets the size the element was last measured with.</summary>
        internal Size LastAvailable { get; private set; }

        /// <summary>Changes the size the element asks for and invalidates its measure.</summary>
        /// <param name="newSize">The new size.</param>
        internal void Resize(Size newSize)
        {
            _size = newSize;
            InvalidateMeasure();
        }

        /// <inheritdoc/>
        protected override Size MeasureCore(Size availableSize)
        {
            LastAvailable = availableSize;
            return _size;
        }
    }
}
