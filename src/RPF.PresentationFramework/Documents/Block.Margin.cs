// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Defines the margin preference surrounding flow blocks.</summary>
public abstract partial class Block
{
    /// <summary>Identifies the margin surrounding a flow block.</summary>
    public static readonly DependencyProperty MarginProperty = DependencyProperty.Register(
        nameof(Margin),
        typeof(Thickness),
        typeof(Block),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsValidMargin);

    /// <summary>Defines the maximum native margin component.</summary>
    private const double MaximumMargin = 1_000_000D;

    /// <summary>Gets or sets the margin surrounding a flow block.</summary>
    public Thickness Margin { get => (Thickness)GetValue(MarginProperty)!; set => SetValue(MarginProperty, value); }

    /// <summary>Checks each independent native margin component.</summary>
    /// <param name="value">The requested margin.</param>
    /// <returns>Whether all four components are automatic or in the accepted range.</returns>
    private static bool IsValidMargin(object? value) => value is Thickness margin &&
        IsValidMarginComponent(margin.Left) && IsValidMarginComponent(margin.Top) &&
        IsValidMarginComponent(margin.Right) && IsValidMarginComponent(margin.Bottom);

    /// <summary>Checks the inclusive native range or the automatic sentinel.</summary>
    /// <param name="value">The requested component.</param>
    /// <returns>Whether the component is accepted.</returns>
    private static bool IsValidMarginComponent(double value) => double.IsNaN(value) || (value >= 0 && value <= MaximumMargin);
}
