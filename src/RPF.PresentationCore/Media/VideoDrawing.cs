// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Draws a media player's video into a destination rectangle.</summary>
public sealed class VideoDrawing : Drawing
{
    /// <summary>Identifies the Player dependency property.</summary>
    public static readonly DependencyProperty PlayerProperty = DependencyProperty.Register(nameof(Player), typeof(MediaPlayer), typeof(VideoDrawing), new((object?)null));

    /// <summary>Identifies the Rect dependency property.</summary>
    public static readonly DependencyProperty RectProperty = DependencyProperty.Register(nameof(Rect), typeof(Rect), typeof(VideoDrawing), new(Rect.Empty));

    /// <summary>Gets or sets the optional media player.</summary>
    public MediaPlayer? Player
    {
        get => (MediaPlayer?)GetValue(PlayerProperty);
        set => SetValue(PlayerProperty, value);
    }

    /// <summary>Gets or sets the destination rectangle.</summary>
    public Rect Rect
    {
        get => (Rect)GetValue(RectProperty)!;
        set => SetValue(RectProperty, value);
    }

    /// <summary>Creates a mutable deep copy of base values.</summary>
    /// <returns>The independent copy.</returns>
    public new VideoDrawing Clone() => (VideoDrawing)base.Clone();

    /// <summary>Creates a mutable deep copy of current values.</summary>
    /// <returns>The independent copy.</returns>
    public new VideoDrawing CloneCurrentValue() => (VideoDrawing)base.CloneCurrentValue();

    /// <inheritdoc/>
    internal override Rect GetBoundsCore()
    {
        if (Player is null)
        {
            return Rect.Empty;
        }

        var rectangle = Rect;
        return double.IsNaN(rectangle.X) || double.IsNaN(rectangle.Y) || double.IsNaN(rectangle.Width) || double.IsNaN(rectangle.Height)
            ? new(double.NegativeInfinity, double.NegativeInfinity, double.PositiveInfinity, double.PositiveInfinity)
            : rectangle;
    }

    /// <inheritdoc/>
    protected override Freezable CreateInstanceCore() => new VideoDrawing();
}
