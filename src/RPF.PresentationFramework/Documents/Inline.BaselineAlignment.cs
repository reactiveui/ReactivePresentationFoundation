// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Provides the base for inline flow content.</summary>
public abstract partial class Inline
{
    /// <summary>Identifies the <see cref="BaselineAlignment"/> dependency property.</summary>
    public static readonly DependencyProperty BaselineAlignmentProperty = DependencyProperty.Register(
        nameof(BaselineAlignment),
        typeof(BaselineAlignment),
        typeof(Inline),
        new FrameworkPropertyMetadata(BaselineAlignment.Baseline, FrameworkPropertyMetadataOptions.AffectsParentMeasure),
        IsValidBaselineAlignment);

    /// <summary>Gets or sets the alignment of this inline relative to its baseline.</summary>
    public BaselineAlignment BaselineAlignment
    {
        get => (BaselineAlignment)GetValue(BaselineAlignmentProperty)!;
        set => SetValue(BaselineAlignmentProperty, value);
    }

    /// <summary>Checks the eight baseline alignments supported by WPF.</summary>
    /// <param name="value">The candidate property value.</param>
    /// <returns>Whether the value is a supported baseline alignment.</returns>
    private static bool IsValidBaselineAlignment(object value) => value is BaselineAlignment.Baseline
        or BaselineAlignment.Bottom
        or BaselineAlignment.Center
        or BaselineAlignment.Subscript
        or BaselineAlignment.Superscript
        or BaselineAlignment.TextBottom
        or BaselineAlignment.TextTop
        or BaselineAlignment.Top;
}
