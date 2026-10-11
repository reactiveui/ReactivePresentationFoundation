// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections.ObjectModel;

namespace System.Windows.Controls;

/// <summary>Exposes the content represented by accepted text layout.</summary>
public partial class TextBlock
{
    /// <summary>Gets a live traversal of represented content elements and first-level embedded objects.</summary>
#nullable disable annotations
    protected virtual IEnumerator<IInputElement> HostedElementsCore
#nullable restore annotations
    {
        get
        {
            if (_inlineSynchronizationDepth != 0 || _projectingInlineText)
            {
                throw new InvalidOperationException("Cannot enumerate content while the text container is changing.");
            }

            return new InlineHostedElements(_inlines is null ? null : ContentStart);
        }
    }

    /// <inheritdoc/>
    IEnumerator<IInputElement> IContentHost.HostedElements => HostedElementsCore;

    /// <summary>Gets whether accepted text geometry may be queried.</summary>
    private bool IsContentHostLayoutValid => IsMeasureValid && IsArrangeValid && _inlineLines.Count > 0 &&
        _inlineFormattingPhase is not (InlineFormattingPhase.Measure or InlineFormattingPhase.Arrange) &&
        _inlineSynchronizationDepth == 0 && !_projectingInlineText;

    /// <inheritdoc/>
    IInputElement IContentHost.InputHitTest(Point point) => InputHitTestCore(point);

    /// <inheritdoc/>
    ReadOnlyCollection<Rect> IContentHost.GetRectangles(ContentElement child) => GetRectanglesCore(child);

    /// <inheritdoc/>
    void IContentHost.OnChildDesiredSizeChanged(UIElement child) => OnChildDesiredSizeChangedCore(child);

    /// <summary>Finds the innermost inline or embedded object represented at a host-relative point.</summary>
    /// <param name="point">The point relative to this text block.</param>
    /// <returns>The represented input element, or this text block.</returns>
#nullable disable annotations
    protected virtual IInputElement InputHitTestCore(Point point)
#nullable restore annotations
    {
        if (!IsContentHostLayoutValid || double.IsNaN(point.X) || double.IsNaN(point.Y))
        {
            return this;
        }

        var revision = _inlineLayoutRevision;
        var generation = _inlineLayoutGeneration;
        foreach (var line in _inlineLines)
        {
            var y = point.Y - _inlineContentPadding.Top - line.Y;
            if (y < 0 || y >= line.Height)
            {
                continue;
            }

            IInputElement? element = HitInlineLine(line, point.X - _inlineContentPadding.Left);
            return IsContentHostSnapshotCurrent(revision, generation)
                ? element ?? this
                : this;
        }

        return this;
    }

    /// <summary>Gets rectangles from the current shaped content without forcing layout.</summary>
    /// <param name="child">The represented content element.</param>
    /// <returns>The visible rectangles belonging to the element.</returns>
#nullable disable annotations
    protected virtual ReadOnlyCollection<Rect> GetRectanglesCore(ContentElement child)
#nullable restore annotations
    {
        ArgumentNullException.ThrowIfNull(child);
        List<Rect> rectangles = [];
        if (!IsContentHostLayoutValid || _inlines is null)
        {
            return rectangles.AsReadOnly();
        }

        var revision = _inlineLayoutRevision;
        var generation = _inlineLayoutGeneration;
        foreach (var line in _inlineLines)
        {
            List<Rect> lineRectangles = [];
            foreach (var fragment in line.Fragments)
            {
                AppendContentRectangles(child, line, fragment, lineRectangles);
                if (revision != _inlineLayoutRevision || generation != _inlineLayoutGeneration || !IsContentHostLayoutValid)
                {
                    rectangles.Clear();
                    return rectangles.AsReadOnly();
                }
            }

            AppendMergedContentRectangles(lineRectangles, rectangles);
        }

        return rectangles.AsReadOnly();
    }

    /// <summary>Forwards embedded size changes to the inherited layout invalidation hook.</summary>
    /// <param name="child">The element whose desired size changed.</param>
#nullable disable annotations
    protected virtual void OnChildDesiredSizeChangedCore(UIElement child) => OnChildDesiredSizeChanged(child);
#nullable restore annotations

    /// <summary>Verifies that backend callbacks preserved the queried accepted layout.</summary>
    /// <param name="revision">The captured source revision.</param>
    /// <param name="generation">The captured layout generation.</param>
    /// <returns>Whether the accepted layout remains current.</returns>
    private bool IsContentHostSnapshotCurrent(ulong revision, ulong generation) =>
        revision == _inlineLayoutRevision && generation == _inlineLayoutGeneration && IsContentHostLayoutValid;
}
