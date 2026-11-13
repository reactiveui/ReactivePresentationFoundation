// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Exposes the computed last-line baseline and attached embedded-object baseline adjustment.</summary>
public partial class TextBlock
{
    /// <summary>Identifies the baseline adjustment used when an element is embedded in text.</summary>
    public static readonly DependencyProperty BaselineOffsetProperty = DependencyProperty.RegisterAttached(
        nameof(BaselineOffset),
        typeof(double),
        typeof(TextBlock),
        new FrameworkPropertyMetadata(double.NaN, OnBaselineOffsetChanged));

    /// <summary>Stores the distance from the text block top to its last measured line's baseline.</summary>
    private double _measuredBaselineOffset;

    /// <summary>Tracks publication of an automatically measured baseline.</summary>
    private bool _publishingMeasuredBaseline;

    /// <summary>Identifies parent measurement while embedded children publish automatic baselines.</summary>
    private int _inlineMeasurementDepth;

    /// <summary>Initializes the text block's automatic baseline coercion.</summary>
    static TextBlock() => BaselineOffsetProperty.OverrideMetadata(
        typeof(TextBlock),
        new FrameworkPropertyMetadata(propertyChangedCallback: null, coerceValueCallback: CoerceBaselineOffset));

    /// <summary>Gets or sets the baseline adjustment, automatically computed when its requested value is NaN.</summary>
    public double BaselineOffset { get => (double)GetValue(BaselineOffsetProperty)!; set => SetValue(BaselineOffsetProperty, value); }

    /// <summary>Writes an element's attached baseline adjustment.</summary>
    /// <param name="element">The element whose baseline is adjusted.</param>
    /// <param name="value">The baseline offset, or NaN to use the element's default.</param>
    public static void SetBaselineOffset(DependencyObject element, double value)
    {
        ArgumentNullException.ThrowIfNull(element);
        element.SetValue(BaselineOffsetProperty, value);
    }

    /// <summary>Reads an element's attached baseline adjustment.</summary>
    /// <param name="element">The element whose baseline is read.</param>
    /// <returns>The effective baseline offset.</returns>
    public static double GetBaselineOffset(DependencyObject element)
    {
        ArgumentNullException.ThrowIfNull(element);
        return (double)element.GetValue(BaselineOffsetProperty)!;
    }

    /// <summary>Determines whether a designer should serialize an explicitly requested baseline adjustment.</summary>
    /// <returns>Whether a non-NaN local baseline value exists.</returns>
    [EditorBrowsable(EditorBrowsableState.Never)]
    public bool ShouldSerializeBaselineOffset()
    {
        var value = ReadLocalValue(BaselineOffsetProperty);
        return !ReferenceEquals(value, DependencyProperty.UnsetValue) && !double.IsNaN((double)value);
    }

    /// <summary>Excludes automatic baseline publication from measurement invalidation.</summary>
    /// <param name="change">The effective property change.</param>
    /// <returns>Whether measurement should be invalidated.</returns>
    internal override bool ShouldInvalidatePropertyMeasure(DependencyPropertyChangedEventArgs change) =>
        !_publishingMeasuredBaseline || !ReferenceEquals(change.Property, BaselineOffsetProperty) ||
        change.NewValue is not double value || BitConverter.DoubleToInt64Bits(value) != BitConverter.DoubleToInt64Bits(_measuredBaselineOffset);

    /// <summary>Measures again when baseline publication callbacks replace the source content.</summary>
    /// <param name="availableSize">The original full parent constraint.</param>
    /// <returns>The current measured text extent.</returns>
    private Size MeasureInlineContent(Size availableSize)
    {
        _inlineTextProjectionActive = true;
        _inlineMeasureConstraint = availableSize;
        _inlineMeasurementDepth++;
        try
        {
            for (var pass = 0; pass < InlineProjectionPassLimit; pass++)
            {
                var size = MeasureInlineLines(availableSize.Width);
                var revision = _inlineLayoutRevision;
                var generation = _inlineLayoutGeneration;
                UpdateMeasuredBaselineOffset();
                if (revision == _inlineLayoutRevision && generation == _inlineLayoutGeneration)
                {
                    return size;
                }
            }

            throw new InvalidOperationException("The inline content continuously changed during baseline publication.");
        }
        finally
        {
            _inlineMeasurementDepth--;
        }
    }

    /// <summary>Publishes the canonical top-to-last-baseline distance after measurement.</summary>
    private void UpdateMeasuredBaselineOffset()
    {
        var baseline = _inlineLines.Count == 0 ? 0 : _inlineLines[^1].Y + _inlineLines[^1].Baseline;
        if (AreBaselineOffsetsClose(_measuredBaselineOffset, baseline) && HasEffectiveValueStorage(BaselineOffsetProperty))
        {
            return;
        }

        _measuredBaselineOffset = baseline;
        var wasPublishing = _publishingMeasuredBaseline;
        _publishingMeasuredBaseline = true;
        try
        {
            CoerceValue(BaselineOffsetProperty);
        }
        finally
        {
            _publishingMeasuredBaseline = wasPublishing;
        }
    }
}
