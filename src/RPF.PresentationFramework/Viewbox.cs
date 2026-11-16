// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ViewBox.cs.
using System.Windows.Media;

namespace System.Windows.Controls;

#nullable disable annotations

/// <summary>Scales its child so that the child fits the space that the viewbox is given.</summary>
public class Viewbox : Decorator
{
    /// <summary>Identifies the Stretch dependency property.</summary>
    public static readonly DependencyProperty StretchProperty = DependencyProperty.Register(
        nameof(Stretch),
        typeof(Stretch),
        typeof(Viewbox),
        new FrameworkPropertyMetadata(Stretch.Uniform, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => value is Stretch.Uniform or Stretch.None or Stretch.Fill or Stretch.UniformToFill);

    /// <summary>Identifies the StretchDirection dependency property.</summary>
    public static readonly DependencyProperty StretchDirectionProperty = DependencyProperty.Register(
        nameof(StretchDirection),
        typeof(StretchDirection),
        typeof(Viewbox),
        new FrameworkPropertyMetadata(StretchDirection.Both, FrameworkPropertyMetadataOptions.AffectsMeasure),
        static value => value is StretchDirection.Both or StretchDirection.DownOnly or StretchDirection.UpOnly);

    /// <summary>The scale used when the child is not scaled.</summary>
    private const double NoScale = 1;

    /// <summary>Gets or sets how the child is stretched to fill the viewbox.</summary>
    public Stretch Stretch
    {
        get => (Stretch)GetValue(StretchProperty);
        set => SetValue(StretchProperty, value);
    }

    /// <summary>Gets or sets whether the child may be scaled up, down, or both.</summary>
    public StretchDirection StretchDirection
    {
        get => (StretchDirection)GetValue(StretchDirectionProperty);
        set => SetValue(StretchDirectionProperty, value);
    }

    /// <summary>Computes the factors that scale content of a size to fit the available size under a stretch and a stretch direction.</summary>
    /// <param name="availableSize">The space available to the viewbox, which may be infinite.</param>
    /// <param name="contentSize">The size of the content.</param>
    /// <param name="stretch">How the content is stretched.</param>
    /// <param name="stretchDirection">Whether the content may be scaled up, down, or both.</param>
    /// <returns>The horizontal and vertical scale factors.</returns>
    internal static Size ComputeScaleFactor(Size availableSize, Size contentSize, Stretch stretch, StretchDirection stretchDirection)
    {
        var isConstrainedWidth = !double.IsPositiveInfinity(availableSize.Width);
        var isConstrainedHeight = !double.IsPositiveInfinity(availableSize.Height);
        if (stretch == Stretch.None || (!isConstrainedWidth && !isConstrainedHeight))
        {
            return new(NoScale, NoScale);
        }

        var scale = new Size(
            LayoutTransformMath.IsZero(contentSize.Width) ? 0 : availableSize.Width / contentSize.Width,
            LayoutTransformMath.IsZero(contentSize.Height) ? 0 : availableSize.Height / contentSize.Height);
        scale = ApplyStretch(scale, stretch, isConstrainedWidth, isConstrainedHeight);
        return stretchDirection switch
        {
            StretchDirection.UpOnly => new(Math.Max(scale.Width, NoScale), Math.Max(scale.Height, NoScale)),
            StretchDirection.DownOnly => new(Math.Min(scale.Width, NoScale), Math.Min(scale.Height, NoScale)),
            _ => scale,
        };
    }

    /// <summary>Measures the child without bounds and returns the size of the scaled child.</summary>
    /// <param name="constraint">The space available to the viewbox.</param>
    /// <returns>The size of the scaled child.</returns>
    protected override Size MeasureOverride(Size constraint)
    {
        if (Child is null)
        {
            return default;
        }

        Child.Measure(new(double.PositiveInfinity, double.PositiveInfinity));
        var content = Child.DesiredSize;
        var scale = ComputeScaleFactor(constraint, content, Stretch, StretchDirection);
        return new(scale.Width * content.Width, scale.Height * content.Height);
    }

    /// <summary>Arranges the child at its desired size and scales it to the arranged space.</summary>
    /// <param name="arrangeSize">The space given to the viewbox.</param>
    /// <returns>The size of the scaled child.</returns>
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (Child is null)
        {
            return arrangeSize;
        }

        var content = Child.DesiredSize;
        var scale = ComputeScaleFactor(arrangeSize, content, Stretch, StretchDirection);
        if (Child is FrameworkElement element)
        {
            element.SetParentContentScale(scale.Width, scale.Height);
        }

        Child.Arrange(new(default, content));
        return new(scale.Width * content.Width, scale.Height * content.Height);
    }

    /// <summary>Applies the stretch to the scales that fill the width and the height of the space.</summary>
    /// <param name="scale">The scales that fill the width and the height.</param>
    /// <param name="stretch">How the content is stretched.</param>
    /// <param name="isConstrainedWidth">Whether the width is finite.</param>
    /// <param name="isConstrainedHeight">Whether the height is finite.</param>
    /// <returns>The scale factors.</returns>
    private static Size ApplyStretch(Size scale, Stretch stretch, bool isConstrainedWidth, bool isConstrainedHeight)
    {
        if (!isConstrainedWidth || !isConstrainedHeight)
        {
            var only = isConstrainedWidth ? scale.Width : scale.Height;
            return new(only, only);
        }

        var uniform = stretch == Stretch.Uniform ? Math.Min(scale.Width, scale.Height) : Math.Max(scale.Width, scale.Height);
        return stretch is Stretch.Uniform or Stretch.UniformToFill ? new(uniform, uniform) : scale;
    }
}

#nullable restore annotations
