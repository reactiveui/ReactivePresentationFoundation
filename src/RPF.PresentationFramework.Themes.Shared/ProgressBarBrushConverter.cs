// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/Shared/Microsoft/Windows/Themes/ProgressBarBrushConverter.cs.
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Creates the brush that draws a progress bar indicator as a row of blocks.</summary>
public class ProgressBarBrushConverter : IMultiValueConverter
{
    /// <summary>The number of values the converter expects.</summary>
    private const int ValueCount = 5;

    /// <summary>The index of the indeterminate flag in the values.</summary>
    private const int IndeterminateIndex = 1;

    /// <summary>The index of the indicator width in the values.</summary>
    private const int WidthIndex = 2;

    /// <summary>The index of the indicator height in the values.</summary>
    private const int HeightIndex = 3;

    /// <summary>The index of the track width in the values.</summary>
    private const int TrackWidthIndex = 4;

    /// <summary>The width of one block.</summary>
    private const double BlockWidth = 6;

    /// <summary>The distance from the start of one block to the start of the next.</summary>
    private const double BlockTotal = BlockWidth + 2;

    /// <summary>The share of the bar that the moving run of blocks covers while indeterminate.</summary>
    private const double IndeterminateShare = 0.3;

    /// <summary>The time the moving run of blocks spends on each position, in milliseconds.</summary>
    private const double MillisecondsPerBlock = 100;

    /// <summary>The tolerance within which the indicator is as wide as its track.</summary>
    private const double FullWidthTolerance = 1e-5;

    /// <summary>Creates a block brush for an indicator, animated while the progress bar is indeterminate.</summary>
    /// <param name="values">The block brush, the indeterminate flag, the indicator width, the indicator height and the track width.</param>
    /// <param name="targetType">The requested type, which is not used.</param>
    /// <param name="parameter">The converter parameter, which is not used.</param>
    /// <param name="culture">The culture, which is not used.</param>
    /// <returns>The block brush, or null when the values do not describe a visible indicator.</returns>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values is not { Length: ValueCount } || values[0] is not Brush brush || values[IndeterminateIndex] is not bool isIndeterminate
            || values[TrackWidthIndex] is not double trackWidth || !IsVisibleLength(values[WidthIndex], out var width) || !IsVisibleLength(values[HeightIndex], out var height))
        {
            return null;
        }

        var result = new DrawingBrush
        {
            Viewport = new(0, 0, width, height),
            Viewbox = new(0, 0, width, height),
            ViewportUnits = BrushMappingMode.Absolute,
            ViewboxUnits = BrushMappingMode.Absolute,
            TileMode = TileMode.None,
            Stretch = Stretch.None,
        };
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            if (isIndeterminate)
            {
                // Only the moving run, 30% of the bar, is drawn; it starts off-screen to the left.
                var blocks = (int)Math.Ceiling(width / BlockTotal);
                var left = -blocks * BlockTotal;
                width *= IndeterminateShare;
                var area = new Rect(left, 0, width - left, height);
                result.Viewport = area;
                result.Viewbox = area;
                result.Transform = CreateStepAnimation(blocks);
                _ = DrawBlocks(context, brush, left, width, height);
            }

            var drawnWidth = DrawBlocks(context, brush, 0, width, height);
            if (!isIndeterminate)
            {
                DrawRemainder(context, brush, drawnWidth, width, height, trackWidth);
            }
        }

        result.Drawing = drawing;
        return result;
    }

    /// <summary>Does not convert back.</summary>
    /// <param name="value">The value, which is not used.</param>
    /// <param name="targetTypes">The requested types, which are not used.</param>
    /// <param name="parameter">The converter parameter, which is not used.</param>
    /// <param name="culture">The culture, which is not used.</param>
    /// <returns>Always null.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "WPF returns null from this converter to report that it does not convert back.")]
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => null;

    /// <summary>Reads a length that is positive and finite.</summary>
    /// <param name="value">The candidate value.</param>
    /// <param name="length">The length, when the value is one.</param>
    /// <returns><see langword="true"/> when the value is a visible length; otherwise, <see langword="false"/>.</returns>
    private static bool IsVisibleLength(object value, out double length)
    {
        length = value is double number ? number : 0;
        return length > 0 && double.IsFinite(length);
    }

    /// <summary>Draws whole blocks from an origin until the next block would pass the given width.</summary>
    /// <param name="context">The drawing context.</param>
    /// <param name="brush">The block brush.</param>
    /// <param name="origin">The left edge of the first block.</param>
    /// <param name="width">The width available to the blocks.</param>
    /// <param name="height">The height of the blocks.</param>
    /// <returns>The width covered, including the gap after the last block.</returns>
    private static double DrawBlocks(DrawingContext context, Brush brush, double origin, double width, double height)
    {
        var drawnWidth = 0D;
        while (drawnWidth + BlockWidth < width)
        {
            context.DrawRectangle(brush, null, new(origin + drawnWidth, 0, BlockWidth, height));
            drawnWidth += BlockTotal;
        }

        return drawnWidth;
    }

    /// <summary>Fills the space after the last whole block when the indicator spans its whole track.</summary>
    /// <param name="context">The drawing context.</param>
    /// <param name="brush">The block brush.</param>
    /// <param name="drawnWidth">The width already covered by whole blocks.</param>
    /// <param name="width">The indicator width.</param>
    /// <param name="height">The indicator height.</param>
    /// <param name="trackWidth">The track width.</param>
    private static void DrawRemainder(DrawingContext context, Brush brush, double drawnWidth, double width, double height, double trackWidth)
    {
        var remainder = width - drawnWidth;
        if (remainder <= 0 || Math.Abs(width - trackWidth) >= FullWidthTolerance)
        {
            return;
        }

        context.DrawRectangle(brush, null, new(drawnWidth, 0, remainder, height));
    }

    /// <summary>Creates the transform that steps the moving run one block at a time across the bar, forever.</summary>
    /// <param name="blocks">The number of block positions across the bar.</param>
    /// <returns>The animated transform.</returns>
    private static TranslateTransform CreateStepAnimation(int blocks)
    {
        var animation = new DoubleAnimationUsingKeyFrames
        {
            Duration = new(TimeSpan.FromMilliseconds(blocks * MillisecondsPerBlock)),
            RepeatBehavior = RepeatBehavior.Forever,
        };
        for (var index = 1; index <= blocks; index++)
        {
            _ = animation.KeyFrames.Add(new DiscreteDoubleKeyFrame(index * BlockTotal, KeyTime.Uniform));
        }

        var translation = new TranslateTransform();
        translation.BeginAnimation(TranslateTransform.XProperty, animation);
        return translation;
    }
}
