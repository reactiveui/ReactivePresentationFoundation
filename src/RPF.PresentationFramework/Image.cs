// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace System.Windows.Controls;

/// <summary>Displays a bitmap with optional aspect preserving scaling.</summary>
public partial class Image : FrameworkElement
{
    /// <summary>Identifies the source property.</summary>
    public static readonly DependencyProperty SourceProperty = DependencyProperty.Register(nameof(Source), typeof(ImageSource), typeof(Image));

    /// <summary>Identifies the stretch property.</summary>
    public static readonly DependencyProperty StretchProperty = DependencyProperty.Register(nameof(Stretch), typeof(Stretch), typeof(Image), new(Stretch.Uniform));

    /// <summary>Divides the remaining space equally between both sides.</summary>
    private const double CenterDivisor = 2;

    /// <summary>Gets or sets the image source.</summary>
    public ImageSource? Source { get => (ImageSource?)GetValue(SourceProperty); set => SetValue(SourceProperty, value); }

    /// <summary>Gets or sets the scaling mode.</summary>
    public Stretch Stretch { get => (Stretch)GetValue(StretchProperty)!; set => SetValue(StretchProperty, value); }

    /// <inheritdoc/>
    protected override Automation.Peers.AutomationPeer? OnCreateAutomationPeer() => new Automation.Peers.ImageAutomationPeer(this);

    /// <inheritdoc/>
    protected override Size MeasureOverride(Size availableSize) => GetImageSize(availableSize);

    /// <inheritdoc/>
    protected override void OnPropertyChanged(DependencyPropertyChangedEventArgs e)
    {
        base.OnPropertyChanged(e);
        InvalidateVisual();
    }

    /// <inheritdoc/>
    protected override void OnRender(DrawingContext drawingContext)
    {
        if (Source is not { } source || source.Width <= 0 || source.Height <= 0)
        {
            return;
        }

        var size = GetImageSize(new(ActualWidth, ActualHeight));
        drawingContext.PushClip(new Rect(0, 0, ActualWidth, ActualHeight));
        drawingContext.DrawImage(source, new((ActualWidth - size.Width) / CenterDivisor, (ActualHeight - size.Height) / CenterDivisor, size.Width, size.Height));
        drawingContext.Pop();
    }

    /// <summary>Computes scale factors while preserving unconstrained dimensions.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <param name="source">The image source.</param>
    /// <returns>The horizontal and vertical scale factors.</returns>
    private static Size GetScaleFactors(Size availableSize, ImageSource source)
    {
        var scaleX = double.IsPositiveInfinity(availableSize.Width) ? double.NaN : availableSize.Width / source.Width;
        var scaleY = double.IsPositiveInfinity(availableSize.Height) ? double.NaN : availableSize.Height / source.Height;
        if (double.IsNaN(scaleX))
        {
            scaleX = double.IsNaN(scaleY) ? 1 : scaleY;
        }

        if (double.IsNaN(scaleY))
        {
            scaleY = scaleX;
        }

        return new(scaleX, scaleY);
    }

    /// <summary>Computes the scaled image size.</summary>
    /// <param name="availableSize">The available space.</param>
    /// <returns>The scaled size.</returns>
    private Size GetImageSize(Size availableSize)
    {
        if (Source is not { } source || source.Width <= 0 || source.Height <= 0)
        {
            return default;
        }

        if (Stretch == Stretch.None)
        {
            return new(source.Width, source.Height);
        }

        var scale = GetScaleFactors(availableSize, source);
        var scaleX = scale.Width;
        var scaleY = scale.Height;
        if (Stretch == Stretch.Uniform)
        {
            scaleX = Math.Min(scaleX, scaleY);
            scaleY = scaleX;
        }
        else if (Stretch == Stretch.UniformToFill)
        {
            scaleX = Math.Max(scaleX, scaleY);
            scaleY = scaleX;
        }

        return new(source.Width * scaleX, source.Height * scaleY);
    }
}
