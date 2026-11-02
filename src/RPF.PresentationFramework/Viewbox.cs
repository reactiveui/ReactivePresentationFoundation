// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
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
        new(Stretch.Uniform));

    /// <summary>Identifies the StretchDirection dependency property.</summary>
    public static readonly DependencyProperty StretchDirectionProperty = DependencyProperty.Register(
        nameof(StretchDirection),
        typeof(StretchDirection),
        typeof(Viewbox),
        new(StretchDirection.Both));

    /// <summary>The scale used when the child is not scaled.</summary>
    private const double NoScale = 1;

    /// <summary>The horizontal scale applied to the child.</summary>
    private double _scaleX = NoScale;

    /// <summary>The vertical scale applied to the child.</summary>
    private double _scaleY = NoScale;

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

    /// <summary>Measures the child without bounds and returns the size of the scaled child that fits the constraint.</summary>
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
        ComputeScale(constraint, content);
        return new(Math.Min(content.Width * _scaleX, constraint.Width), Math.Min(content.Height * _scaleY, constraint.Height));
    }

    /// <summary>Arranges the child at its desired size and scales it to the arranged space.</summary>
    /// <param name="arrangeSize">The space given to the viewbox.</param>
    /// <returns>The space used by the viewbox.</returns>
    protected override Size ArrangeOverride(Size arrangeSize)
    {
        if (Child is null)
        {
            return arrangeSize;
        }

        var content = Child.DesiredSize;
        ComputeScale(arrangeSize, content);
        if (Child is FrameworkElement element)
        {
            element.LayoutTransform = new ScaleTransform(_scaleX, _scaleY);
        }

        Child.Arrange(new(default, content));
        return arrangeSize;
    }

    /// <summary>Gets the scale that makes a length fit the available length.</summary>
    /// <param name="available">The available length, which may be infinite.</param>
    /// <param name="content">The length of the child.</param>
    /// <returns>The scale, which is 1 when the available length is infinite or the child has no length.</returns>
    private static double ScaleFor(double available, double content) =>
        double.IsFinite(available) && content > 0 ? available / content : NoScale;

    /// <summary>Computes the scale for the child from the space available and its size, applying the stretch and its direction.</summary>
    /// <param name="available">The space available to the viewbox.</param>
    /// <param name="content">The size of the child.</param>
    private void ComputeScale(Size available, Size content)
    {
        var scaleX = ScaleFor(available.Width, content.Width);
        var scaleY = ScaleFor(available.Height, content.Height);
        if (Stretch == Stretch.None)
        {
            scaleX = NoScale;
            scaleY = NoScale;
        }
        else if (Stretch == Stretch.Uniform)
        {
            scaleX = Math.Min(scaleX, scaleY);
            scaleY = scaleX;
        }
        else if (Stretch == Stretch.UniformToFill)
        {
            scaleX = Math.Max(scaleX, scaleY);
            scaleY = scaleX;
        }

        if (StretchDirection == StretchDirection.UpOnly)
        {
            scaleX = Math.Max(scaleX, NoScale);
            scaleY = Math.Max(scaleY, NoScale);
        }
        else if (StretchDirection == StretchDirection.DownOnly)
        {
            scaleX = Math.Min(scaleX, NoScale);
            scaleY = Math.Min(scaleY, NoScale);
        }

        _scaleX = scaleX;
        _scaleY = scaleY;
    }
}

#nullable restore annotations
