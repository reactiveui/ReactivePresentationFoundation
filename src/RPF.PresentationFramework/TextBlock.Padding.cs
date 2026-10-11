// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Controls;

/// <summary>Resolves text content insets independently of the host background and reported baseline.</summary>
public partial class TextBlock
{
    /// <summary>Identifies the inset around the text content.</summary>
    public static readonly DependencyProperty PaddingProperty = Documents.Block.PaddingProperty.AddOwner(
        typeof(TextBlock),
        new FrameworkPropertyMetadata(default(Thickness), FrameworkPropertyMetadataOptions.AffectsMeasure));

    /// <summary>Retains the full parent constraint for embedded children in subsequent layout phases.</summary>
    private Size _inlineMeasureConstraint = new(double.PositiveInfinity, double.PositiveInfinity);

    /// <summary>Retains the padding belonging to the committed line snapshot.</summary>
    private Thickness _inlineContentPadding;

    /// <summary>Gets or sets the inset around the text content.</summary>
    public Thickness Padding { get => (Thickness)GetValue(PaddingProperty)!; set => SetValue(PaddingProperty, value); }

    /// <summary>Subtracts horizontal insets before formatting the line content.</summary>
    /// <param name="width">The allocated outer width.</param>
    /// <param name="padding">The captured text-content insets.</param>
    /// <returns>The nonnegative content width.</returns>
    private static double GetInlineContentWidth(double width, Thickness padding)
    {
        var contentWidth = Math.Max(0, width - (padding.Left + padding.Right));
        if (double.IsNaN(contentWidth))
        {
            throw new ArgumentOutOfRangeException(nameof(width));
        }

        return contentWidth;
    }

    /// <summary>Adds insets to the measured text extent without shifting its reported baseline.</summary>
    /// <param name="width">The measured content width.</param>
    /// <param name="height">The measured content height.</param>
    /// <param name="padding">The captured text-content insets.</param>
    /// <returns>The unbounded desired outer size.</returns>
    private static Size AddInlinePadding(double width, double height, Thickness padding)
    {
        var size = new Size(width + (padding.Left + padding.Right), height + (padding.Top + padding.Bottom));
        if (double.IsNaN(size.Height))
        {
            throw new InvalidOperationException("The text content produced an invalid desired height.");
        }

        return size;
    }

    /// <summary>Uses the original parent constraint for every embedded child, independently of its line position.</summary>
    /// <param name="padding">The captured text-content insets.</param>
    /// <returns>The original full content constraint.</returns>
    private Size GetInlineChildConstraint(Thickness padding) => new(
        GetInlineContentWidth(_inlineMeasureConstraint.Width, padding),
        Math.Max(0, _inlineMeasureConstraint.Height - (padding.Top + padding.Bottom)));
}
