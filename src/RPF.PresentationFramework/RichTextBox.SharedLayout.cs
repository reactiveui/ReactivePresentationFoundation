// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Controls;

/// <content>Lets the column views of a paginated flow document show one layout of the document instead of laying it out again.</content>
public partial class RichTextBox
{
    /// <summary>Stores the number of document layouts that the current thread built, which the tests of the paginator read.</summary>
    [ThreadStatic]
    private static long _layoutBuildCount;

    /// <summary>Stores the text box whose document and layout this text box shows, or null when it lays out its own document.</summary>
    private RichTextBox? _layoutSource;

    /// <summary>Stores whether text boxes show the layout of this text box.</summary>
    private bool _isLayoutSource;

    /// <summary>Stores the top of the vertical band of the document that is drawn.</summary>
    private double _renderBandTop = double.NegativeInfinity;

    /// <summary>Stores the bottom of the vertical band of the document that is drawn.</summary>
    private double _renderBandBottom = double.PositiveInfinity;

    /// <summary>Gets the number of document layouts that text boxes built on the current thread.</summary>
    internal static long LayoutBuildCount => _layoutBuildCount;

    /// <summary>
    /// Gets or sets the text box whose document and layout this text box shows, or null to lay out its own document.
    /// A text box with a source never lays out a document: it draws the part of the layout of the source that lies in its render band
    /// (<see cref="SetRenderBand"/>), and its <see cref="Document"/> is the document of the source. It is for read-only column views.
    /// </summary>
    internal RichTextBox? LayoutSource
    {
        get => _layoutSource;
        set
        {
            if (ReferenceEquals(_layoutSource, value))
            {
                return;
            }

            _layoutSource = value;
            if (value is not null)
            {
                value._isLayoutSource = true;
            }

            InvalidateRichLayout();
            InvalidateContentMeasure();
            InvalidateContent();
        }
    }

    /// <summary>Gets the text box that edits and selects the document this text box shows: the text box that owns the layout of a column view, otherwise this text box.</summary>
    internal RichTextBox SelectionHost => _layoutSource ?? this;

    /// <summary>Limits what the text box draws to a vertical band of the document, in the coordinates the document is laid out in.</summary>
    /// <param name="top">The top of the band.</param>
    /// <param name="bottom">The bottom of the band.</param>
    internal void SetRenderBand(double top, double bottom)
    {
        _renderBandTop = top;
        _renderBandBottom = bottom;
        InvalidateContent();
    }

    /// <summary>Counts a document layout.</summary>
    private static void CountLayoutBuild() => _layoutBuildCount++;

    /// <summary>Checks whether something at a vertical position may be seen in the band that the text box draws.</summary>
    /// <param name="y">The top of the thing.</param>
    /// <param name="height">The height of the thing, which is also the room that is added on both sides for what is drawn outside the box of the thing.</param>
    /// <returns>Whether the thing is drawn.</returns>
    private bool IsInRenderBand(double y, double height) => y + height + height >= _renderBandTop && y - height <= _renderBandBottom;
}
