// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>
/// The one live selection of a flow document that paginated viewers show. The column views of the pages read the range from here and draw it, so every page view
/// that shows the document shows the same selection, and the selection of the document is the same text selection for each viewer, annotation and automation peer.
/// </summary>
internal sealed class FlowPageSelection
{
    /// <summary>Stores the document that the selection is in.</summary>
    private readonly FlowDocument _document;

    /// <summary>Stores whether the selection is being changed by this object, which leaves the anchor and the caret as they are.</summary>
    private bool _changing;

    /// <summary>Stores whether the selection is hidden while the document prints.</summary>
    private bool _suppressed;

    /// <summary>Stores whether the selection is drawn when the viewer has no focus, or is drawn at all.</summary>
    private bool _visible;

    /// <summary>Initializes a new instance of the <see cref="FlowPageSelection"/> class.</summary>
    /// <param name="document">The document that the selection is in.</param>
    internal FlowPageSelection(FlowDocument document)
    {
        _document = document;
        Selection = new(document.ContentStart, document.ContentStart);
        Selection.Changed += OnSelectionChanged;
    }

    /// <summary>Occurs when the selected range changes.</summary>
    internal event EventHandler<FlowPageSelectionRangeEventArgs>? RangeChanged;

    /// <summary>Occurs when the way the selection is drawn changes.</summary>
    internal event EventHandler? AppearanceChanged;

    /// <summary>Gets the selection that code reads and changes.</summary>
    internal TextSelection Selection { get; }

    /// <summary>Gets the offset of the first selected character.</summary>
    internal int Start { get; private set; }

    /// <summary>Gets the offset after the last selected character.</summary>
    internal int End { get; private set; }

    /// <summary>Gets the offset of the end of the selection that stays when the selection is extended.</summary>
    internal int Anchor { get; private set; }

    /// <summary>Gets the offset of the end of the selection that moves when the selection is extended.</summary>
    internal int Caret { get; private set; }

    /// <summary>Gets the number of selected characters.</summary>
    internal int Length => End - Start;

    /// <summary>Gets the brush that fills the selected text, with the opacity of the selection applied.</summary>
    internal Brush? Fill { get; private set; }

    /// <summary>Gets a value indicating whether the selection is drawn.</summary>
    internal bool IsVisible => _visible && !_suppressed;

    /// <summary>Gets the length of the text of the document.</summary>
    internal int TextLength => _document.PlainText.Length;

    /// <summary>Gets the text of the document, in which the offsets of the selection are.</summary>
    internal string Text => _document.PlainText;

    /// <summary>Hides the selection while the document prints, and shows it again afterwards.</summary>
    /// <param name="suppressed">Whether the selection is hidden.</param>
    internal void Suppress(bool suppressed)
    {
        if (_suppressed == suppressed)
        {
            return;
        }

        _suppressed = suppressed;
        AppearanceChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Tells whether a part of the text is drawn as selected.</summary>
    /// <param name="start">The offset of the first character.</param>
    /// <param name="length">The number of characters.</param>
    /// <returns>Whether the selection is drawn and takes in part of the characters.</returns>
    internal bool Covers(int start, int length) => IsVisible && End > Start && start < End && start + length > Start;

    /// <summary>Sets how the selection is drawn.</summary>
    /// <param name="brush">The selection brush.</param>
    /// <param name="opacity">The selection opacity.</param>
    /// <param name="visible">Whether the selection is drawn: it is in the focused viewer, or in any viewer when the inactive selection is highlighted.</param>
    internal void SetAppearance(Brush? brush, double opacity, bool visible)
    {
        var fill = brush is SolidColorBrush solid ? new SolidColorBrush(solid.Color) { Opacity = solid.Opacity * opacity } : brush;
        if (_visible == visible && Same(Fill, fill))
        {
            return;
        }

        _visible = visible;
        Fill = fill;
        AppearanceChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>Selects a range with the caret at its second end.</summary>
    /// <param name="anchor">The offset of the fixed end.</param>
    /// <param name="caret">The offset of the moving end.</param>
    internal void Select(int anchor, int caret)
    {
        var length = TextLength;
        anchor = Math.Clamp(anchor, 0, length);
        caret = Math.Clamp(caret, 0, length);
        Anchor = anchor;
        Caret = caret;
        _changing = true;
        try
        {
            Selection.Select(TextPointer.FromTextOffset(_document, anchor), TextPointer.FromTextOffset(_document, caret));
        }
        finally
        {
            _changing = false;
        }
    }

    /// <summary>Compares two fill brushes by color and opacity, so that a brush made again from the same values is not a change.</summary>
    /// <param name="first">The first brush.</param>
    /// <param name="second">The second brush.</param>
    /// <returns>Whether the brushes draw the same.</returns>
    private static bool Same(Brush? first, Brush? second) =>
        ReferenceEquals(first, second)
        || (first is SolidColorBrush a && second is SolidColorBrush b && a.Color == b.Color && Math.Abs(a.Opacity - b.Opacity) <= double.Epsilon);

    /// <summary>Takes over a change of the selection that code made, and tells the views which part of the text it touches.</summary>
    /// <param name="sender">The selection.</param>
    /// <param name="e">The event data.</param>
    private void OnSelectionChanged(object? sender, EventArgs e)
    {
        var oldStart = Start;
        var oldEnd = End;
        Start = Selection.Start.Utf16Offset;
        End = Selection.End.Utf16Offset;
        if (!_changing)
        {
            Anchor = Start;
            Caret = End;
        }

        if (oldStart == Start && oldEnd == End)
        {
            return;
        }

        RangeChanged?.Invoke(this, new(oldStart, oldEnd, Start, End));
    }
}
