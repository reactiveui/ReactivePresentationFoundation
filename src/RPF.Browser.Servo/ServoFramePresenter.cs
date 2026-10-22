// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using RPF.Presentation;

namespace RPF.Browser.Servo;

/// <summary>Displays the latest Servo frame through the presentation drawing pipeline.</summary>
public sealed class ServoFramePresenter : System.Windows.FrameworkElement
{
    /// <summary>Identifies the frame displayed by this presenter.</summary>
    public static readonly System.Windows.DependencyProperty FrameProperty = System.Windows.DependencyProperty.Register(
        nameof(Frame),
        typeof(ServoFrame),
        typeof(ServoFramePresenter),
        new System.Windows.FrameworkPropertyMetadata(
            null,
            System.Windows.FrameworkPropertyMetadataOptions.AffectsRender,
            static (owner, args) => ((ServoFramePresenter)owner).OnFrameChanged((ServoFrame?)args.OldValue, (ServoFrame?)args.NewValue)));

    /// <summary>The immutable presentation copy used for drawing.</summary>
    private RPF.Presentation.RgbaBitmapSource? _source;

    /// <summary>Gets or sets the latest Servo frame.</summary>
    public ServoFrame? Frame
    {
        get => (ServoFrame?)GetValue(FrameProperty);
        set => SetValue(FrameProperty, value);
    }

    /// <inheritdoc/>
    protected override System.Windows.Size MeasureCore(System.Windows.Size availableSize) =>
        _source is { } source ? new(source.PixelWidth, source.PixelHeight) : default;

    /// <inheritdoc/>
    protected override void OnRender(System.Windows.Media.DrawingContext drawingContext)
    {
        drawingContext.PushClip(new System.Windows.Rect(0, 0, ActualWidth, ActualHeight));
        if (_source is { } source)
        {
            drawingContext.DrawImage(source, new(0, 0, ActualWidth, ActualHeight));
        }

        drawingContext.Pop();
    }

    /// <summary>Reads a frame's natural extent without retaining its pixels.</summary>
    /// <param name="frame">The optional frame.</param>
    /// <returns>The frame extent or an empty size.</returns>
    private static System.Windows.Size GetFrameSize(ServoFrame? frame) => frame is { } value ? new(value.Width, value.Height) : default;

    /// <summary>Updates retained pixels and layout after the dependency property changes.</summary>
    /// <param name="previousFrame">The previous frame.</param>
    /// <param name="nextFrame">The next frame.</param>
    private void OnFrameChanged(ServoFrame? previousFrame, ServoFrame? nextFrame)
    {
        if (ReferenceEquals(previousFrame, nextFrame))
        {
            return;
        }

        var previousSize = GetFrameSize(previousFrame);
        _source = nextFrame?.CreateBitmapSource();
        if (!previousSize.Equals(GetFrameSize(nextFrame)))
        {
            InvalidateMeasure();
        }

        InvalidateVisual();
    }
}
