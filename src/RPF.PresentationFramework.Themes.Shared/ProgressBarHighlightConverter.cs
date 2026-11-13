// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/Themes/PresentationFramework.Aero/Microsoft/Windows/Themes/ProgressBarHighlightConverter.cs.
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Microsoft.Windows.Themes;

#nullable disable annotations

/// <summary>Creates the brush that sweeps a highlight across the indicator of a progress bar.</summary>
public class ProgressBarHighlightConverter : IMultiValueConverter
{
    /// <summary>The number of values the converter expects: the highlight brush, the width and the height.</summary>
    private const int ValueCount = 3;

    /// <summary>The index of the width in the values.</summary>
    private const int WidthIndex = 1;

    /// <summary>The index of the height in the values.</summary>
    private const int HeightIndex = 2;

    /// <summary>The speed of the highlight in pixels per second.</summary>
    private const double PixelsPerSecond = 200;

    /// <summary>The factor that turns the indicator width into the distance the highlight travels.</summary>
    private const double TravelFactor = 2;

    /// <summary>The pause between two sweeps.</summary>
    private static readonly TimeSpan Pause = TimeSpan.FromSeconds(1);

    /// <summary>Creates an animated brush that moves the highlight across an indicator of the given size.</summary>
    /// <param name="values">The highlight brush, the indicator width and the indicator height.</param>
    /// <param name="targetType">The requested type, which is not used.</param>
    /// <param name="parameter">The converter parameter, which is not used.</param>
    /// <param name="culture">The culture, which is not used.</param>
    /// <returns>The animated brush, or null when the values do not describe a visible indicator.</returns>
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values is not { Length: ValueCount } || values[0] is not Brush brush || values[WidthIndex] is not double width || values[HeightIndex] is not double height
            || width <= 0 || !double.IsFinite(width) || height <= 0 || !double.IsFinite(height))
        {
            return null;
        }

        var travel = width * TravelFactor;
        var area = new Rect(-width, 0, travel, height);
        var drawing = new DrawingGroup();
        using (var context = drawing.Open())
        {
            context.DrawRectangle(brush, null, new(-width, 0, width, height));
        }

        var translateTime = TimeSpan.FromSeconds(travel / PixelsPerSecond);
        var animation = new DoubleAnimationUsingKeyFrames
        {
            BeginTime = TimeSpan.Zero,
            Duration = new(translateTime + Pause),
            RepeatBehavior = RepeatBehavior.Forever,
        };
        _ = animation.KeyFrames.Add(new LinearDoubleKeyFrame(travel, translateTime));
        var translation = new TranslateTransform();
        translation.BeginAnimation(TranslateTransform.XProperty, animation);
        return new DrawingBrush
        {
            Viewport = area,
            Viewbox = area,
            ViewportUnits = BrushMappingMode.Absolute,
            ViewboxUnits = BrushMappingMode.Absolute,
            TileMode = TileMode.None,
            Stretch = Stretch.None,
            Transform = translation,
            Drawing = drawing,
        };
    }

    /// <summary>Does not convert back.</summary>
    /// <param name="value">The value, which is not used.</param>
    /// <param name="targetTypes">The requested types, which are not used.</param>
    /// <param name="parameter">The converter parameter, which is not used.</param>
    /// <param name="culture">The culture, which is not used.</param>
    /// <returns>Always null.</returns>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2306", Justification = "WPF returns null from this converter to report that it does not convert back.")]
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => null;
}
