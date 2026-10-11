// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Documents;

/// <summary>Defines the shared text-content padding contract.</summary>
public abstract partial class Block
{
    /// <summary>Identifies the inset between the block's border and content.</summary>
    public static readonly DependencyProperty PaddingProperty = DependencyProperty.Register(
        nameof(Padding),
        typeof(Thickness),
        typeof(Block),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsMeasure),
        IsValidPadding);

    /// <summary>The largest native text-content inset.</summary>
    private const double MaximumPadding = 1_000_000;

    /// <summary>Gets or sets the inset between the block's border and content.</summary>
    public Thickness Padding { get => (Thickness)GetValue(PaddingProperty)!; set => SetValue(PaddingProperty, value); }

    /// <summary>Validates independent native text-content insets, including automatic components.</summary>
    /// <param name="value">The requested padding.</param>
    /// <returns>Whether every component is accepted.</returns>
    private static bool IsValidPadding(object? value) => value is Thickness padding &&
        IsValidPaddingComponent(padding.Left) && IsValidPaddingComponent(padding.Top) &&
        IsValidPaddingComponent(padding.Right) && IsValidPaddingComponent(padding.Bottom);

    /// <summary>Checks the native finite range or automatic sentinel.</summary>
    /// <param name="value">The requested component.</param>
    /// <returns>Whether this component is accepted.</returns>
    private static bool IsValidPaddingComponent(double value) => double.IsNaN(value) || (value >= 0 && value <= MaximumPadding);
}
