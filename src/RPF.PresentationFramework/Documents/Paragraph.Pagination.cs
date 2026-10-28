// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Defines paragraph pagination preferences.</summary>
public partial class Paragraph
{
    /// <summary>Identifies the KeepTogether pagination preference.</summary>
#nullable disable annotations
    public static readonly DependencyProperty KeepTogetherProperty = DependencyProperty.Register(
        nameof(KeepTogether),
        typeof(bool),
        typeof(Paragraph),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
#nullable restore annotations

    /// <summary>Identifies the KeepWithNext pagination preference.</summary>
#nullable disable annotations
    public static readonly DependencyProperty KeepWithNextProperty = DependencyProperty.Register(
        nameof(KeepWithNext),
        typeof(bool),
        typeof(Paragraph),
        new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsParentMeasure));
#nullable restore annotations

    /// <summary>Identifies the MinOrphanLines pagination preference.</summary>
#nullable disable annotations
    public static readonly DependencyProperty MinOrphanLinesProperty = DependencyProperty.Register(
        nameof(MinOrphanLines),
        typeof(int),
        typeof(Paragraph),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentMeasure),
        IsValidPaginationLineCount);
#nullable restore annotations

    /// <summary>Identifies the MinWidowLines pagination preference.</summary>
#nullable disable annotations
    public static readonly DependencyProperty MinWidowLinesProperty = DependencyProperty.Register(
        nameof(MinWidowLines),
        typeof(int),
        typeof(Paragraph),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsParentMeasure),
        IsValidPaginationLineCount);
#nullable restore annotations

    /// <summary>Defines the maximum native widow or orphan line count.</summary>
    private const int MaximumPaginationLineCount = 1_000_000;

    /// <summary>Gets or sets the KeepTogether pagination preference.</summary>
    public bool KeepTogether { get => (bool)GetValue(KeepTogetherProperty)!; set => SetValue(KeepTogetherProperty, value); }

    /// <summary>Gets or sets the KeepWithNext pagination preference.</summary>
    public bool KeepWithNext { get => (bool)GetValue(KeepWithNextProperty)!; set => SetValue(KeepWithNextProperty, value); }

    /// <summary>Gets or sets the MinOrphanLines pagination preference.</summary>
    public int MinOrphanLines { get => (int)GetValue(MinOrphanLinesProperty)!; set => SetValue(MinOrphanLinesProperty, value); }

    /// <summary>Gets or sets the MinWidowLines pagination preference.</summary>
    public int MinWidowLines { get => (int)GetValue(MinWidowLinesProperty)!; set => SetValue(MinWidowLinesProperty, value); }

    /// <summary>Checks the inclusive native paragraph line-count limits.</summary>
    /// <param name="value">The proposed line count.</param>
    /// <returns>Whether the count is supported.</returns>
    private static bool IsValidPaginationLineCount(object value) => value is int count && count >= 0 && count <= MaximumPaginationLineCount;
}
