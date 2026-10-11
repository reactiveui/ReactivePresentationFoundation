// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Annotations/Component/AnnotationHighlightLayer.cs.
using System.Windows.Annotations;
using RPF.Presentation;

namespace MS.Internal.Annotations.Component;

/// <summary>
/// The highlights of the annotations of a text container. Highlights may overlap: where they do, the active highlight that was activated first is drawn,
/// and without one the highlight with the highest priority, the one that was added first among equals. The text boxes that show the container draw the spans.
/// </summary>
internal sealed class AnnotationHighlightLayer
{
    /// <summary>The highlights, the ones with the highest priority first.</summary>
    private readonly List<IHighlightRange> _owners = [];

    /// <summary>The active highlights, in the order they were activated.</summary>
    private readonly List<IHighlightRange> _active = [];

    /// <summary>Occurs when a highlight was added, removed, changed or activated.</summary>
    internal event EventHandler? Changed;

    /// <summary>Gets a value indicating whether the layer has no highlights.</summary>
    internal bool IsEmpty => _owners.Count == 0;

    /// <summary>Finds the brush of the highlight that covers characters.</summary>
    /// <param name="spans">The spans of the layer.</param>
    /// <param name="start">The offset of the first character.</param>
    /// <param name="end">The offset after the last character.</param>
    /// <returns>The brush, or null when no highlight covers them.</returns>
    internal static Brush? FindBrush(HighlightSpan[] spans, int start, int end)
    {
        foreach (var span in spans)
        {
            if (span.Start < end && span.End > start)
            {
                return span.Brush;
            }
        }

        return null;
    }

    /// <summary>Adds a highlight. A highlight without characters is not drawn and not kept.</summary>
    /// <param name="highlightRange">The highlight.</param>
    internal void AddRange(IHighlightRange highlightRange)
    {
        ArgumentNullException.ThrowIfNull(highlightRange);
        if (highlightRange.Range.IsEmpty || _owners.Contains(highlightRange))
        {
            return;
        }

        var index = 0;
        while (index < _owners.Count && _owners[index].Priority >= highlightRange.Priority)
        {
            index++;
        }

        _owners.Insert(index, highlightRange);
        OnChanged();
    }

    /// <summary>Removes a highlight, and its active state.</summary>
    /// <param name="highlightRange">The highlight.</param>
    internal void RemoveRange(IHighlightRange highlightRange)
    {
        ArgumentNullException.ThrowIfNull(highlightRange);
        _ = _active.Remove(highlightRange);
        if (!_owners.Remove(highlightRange))
        {
            return;
        }

        OnChanged();
    }

    /// <summary>Tells the layer that the colours of a highlight changed.</summary>
    /// <param name="highlightRange">The highlight.</param>
    internal void ModifiedRange(IHighlightRange highlightRange)
    {
        ArgumentNullException.ThrowIfNull(highlightRange);
        if (!_owners.Contains(highlightRange))
        {
            return;
        }

        OnChanged();
    }

    /// <summary>Activates or deactivates a highlight, which draws it in its active colour.</summary>
    /// <param name="highlightRange">The highlight.</param>
    /// <param name="activate">True to activate it.</param>
    internal void ActivateRange(IHighlightRange highlightRange, bool activate)
    {
        ArgumentNullException.ThrowIfNull(highlightRange);
        if (!_owners.Contains(highlightRange) || activate == _active.Contains(highlightRange))
        {
            return;
        }

        if (activate)
        {
            _active.Add(highlightRange);
        }
        else
        {
            _ = _active.Remove(highlightRange);
        }

        OnChanged();
    }

    /// <summary>Gets the highlights with the colour each is drawn in now, in the order that decides which is drawn.</summary>
    /// <returns>The active highlights first, then the others by priority; the first one that covers text is the one that is drawn.</returns>
    internal List<HighlightPaint> GetPaintOrder()
    {
        List<HighlightPaint> order = [with(_active.Count + _owners.Count)];
        foreach (var owner in _active)
        {
            order.Add(new(owner, owner.SelectedBackground));
        }

        foreach (var owner in _owners)
        {
            order.Add(new(owner, owner.Background));
        }

        return order;
    }

    /// <summary>Resolves the highlights to the characters they cover now, in the order that decides which is drawn.</summary>
    /// <param name="shift">The number added to the offsets of the container to get the offsets of the text box.</param>
    /// <returns>The spans, the first one that covers a character is the one that is drawn.</returns>
    internal HighlightSpan[] CreateSpans(int shift)
    {
        List<HighlightSpan> spans = [];
        foreach (var owner in _active)
        {
            AddSpans(spans, owner, owner.SelectedBackground, shift);
        }

        foreach (var owner in _owners)
        {
            AddSpans(spans, owner, owner.Background, shift);
        }

        return [.. spans];
    }

    /// <summary>Adds the spans of the segments of a highlight.</summary>
    /// <param name="spans">The list that receives the spans.</param>
    /// <param name="owner">The highlight.</param>
    /// <param name="color">The colour that fills the segments.</param>
    /// <param name="shift">The number added to the offsets of the container.</param>
    private static void AddSpans(List<HighlightSpan> spans, IHighlightRange owner, Color color, int shift)
    {
        if (owner.Range is not TextAnchor anchor)
        {
            return;
        }

        Brush? brush = null;
        foreach (var segment in anchor.TextSegments)
        {
            var start = segment.Start.Utf16Offset + shift;
            var end = segment.End.Utf16Offset + shift;
            if (end <= start)
            {
                continue;
            }

            brush ??= FrozenBrushes.Create(color);
            spans.Add(new(start, end, brush));
        }
    }

    /// <summary>Raises <see cref="Changed"/>.</summary>
    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
