// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media;

/// <summary>Provides drawing context behavior.</summary>
public partial class DrawingContext : IDisposable
{
    /// <summary>Stores the commands.</summary>
    private readonly List<DrawCommand> _commands = [];

    /// <summary>Stores the complete.</summary>
    private readonly Action<IReadOnlyList<DrawCommand>>? _complete;

    /// <summary>Stores the closed.</summary>
    private int _closed;

    /// <summary>Initializes a new instance of the <see cref = "DrawingContext"/> class.</summary>
    public DrawingContext()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "DrawingContext"/> class.</summary>
    /// <param name = "complete">The complete value.</param>
    internal DrawingContext(Action<IReadOnlyList<DrawCommand>> complete)
    {
        _complete = complete;
    }

    /// <summary>Gets the commands.</summary>
    public IReadOnlyList<DrawCommand> Commands => _commands;

    /// <summary>Gets or sets whether geometric queries include previously retained hidden element content.</summary>
    internal bool IncludeHiddenContent { get; set; }

    /// <summary>Performs the close operation.</summary>
    public void Close() => Dispose();

    /// <summary>Performs the dispose operation.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Performs the draw rectangle operation.</summary>
    /// <param name = "brush">The brush value.</param>
    /// <param name = "pen">The pen value.</param>
    /// <param name = "rectangle">The rectangle value.</param>
    public void DrawRectangle(Brush? brush, Pen? pen, Rect rectangle) => DrawRoundedRectangle(brush, pen, rectangle, 0, 0);

    /// <summary>Performs the draw rounded rectangle operation.</summary>
    /// <param name = "brush">The brush value.</param>
    /// <param name = "pen">The pen value.</param>
    /// <param name = "rectangle">The rectangle value.</param>
    /// <param name = "radiusX">The radiusX value.</param>
    /// <param name = "radiusY">The radiusY value.</param>
    public void DrawRoundedRectangle(Brush? brush, Pen? pen, Rect rectangle, double radiusX, double radiusY)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        _commands.Add(new RectangleDrawCommand(brush, pen, rectangle, radiusX, radiusY));
    }

    /// <summary>Draws a live geometry with an optional fill and stroke.</summary>
    /// <param name="brush">The optional fill brush.</param>
    /// <param name="pen">The optional stroke pen.</param>
    /// <param name="geometry">The geometry to retain.</param>
    public void DrawGeometry(Brush? brush, Pen? pen, Geometry geometry)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        ArgumentNullException.ThrowIfNull(geometry);
        _commands.Add(new GeometryDrawCommand(brush, pen, geometry));
    }

    /// <summary>Draws formatted text.</summary>
    /// <param name = "formattedText">The text descriptor.</param>
    /// <param name = "origin">The top left origin.</param>
    public void DrawText(FormattedText formattedText, Point origin)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        ArgumentNullException.ThrowIfNull(formattedText);
        _commands.Add(new FormattedTextDrawCommand(formattedText, origin));
    }

    /// <summary>Performs the draw text operation.</summary>
    /// <param name = "text">The text value.</param>
    /// <param name = "foreground">The foreground value.</param>
    /// <param name = "fontSize">The fontSize value.</param>
    /// <param name = "origin">The origin value.</param>
    public void DrawText(string text, Brush foreground, double fontSize, Point origin)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(foreground);
        _commands.Add(new TextDrawCommand(text, foreground, fontSize, origin));
    }

    /// <summary>Draws an image into a rectangle.</summary>
    /// <param name="imageSource">The image source.</param>
    /// <param name="rectangle">The destination rectangle.</param>
    public void DrawImage(ImageSource imageSource, Rect rectangle)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        ArgumentNullException.ThrowIfNull(imageSource);
        _commands.Add(new ImageDrawCommand(imageSource, rectangle));
    }

    /// <summary>Draws the latest due video frame from a shared player.</summary>
    /// <param name="player">The playback source.</param>
    /// <param name="rectangle">The destination rectangle.</param>
    public void DrawVideo(MediaPlayer player, Rect rectangle) => DrawVideo(player, rectangle, null);

    /// <summary>Draws video into an optionally animated destination rectangle.</summary>
    /// <param name="player">The playback source.</param>
    /// <param name="rectangle">The base rectangle.</param>
    /// <param name="rectangleAnimations">An optional rectangle clock.</param>
    public void DrawVideo(MediaPlayer player, Rect rectangle, AnimationClock? rectangleAnimations)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        ArgumentNullException.ThrowIfNull(player);
        if (rectangleAnimations is not null && rectangleAnimations.Timeline.TargetPropertyType != typeof(Rect))
        {
            throw new ArgumentException("The animation must produce rectangles.", nameof(rectangleAnimations));
        }

        _commands.Add(new VideoDrawCommand(player, rectangle, rectangleAnimations));
    }

    /// <summary>Draws an attached visual within the current drawing state.</summary>
    /// <param name="visual">The visual.</param>
    public void DrawVisual(Visual visual)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        ArgumentNullException.ThrowIfNull(visual);
        _commands.Add(new VisualDrawCommand(visual));
    }

    /// <summary>Restores the previous drawing state.</summary>
    public void Pop()
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        _commands.Add(new PopDrawCommand());
    }

    /// <summary>Pushes a rectangular clip.</summary>
    /// <param name = "rectangle">The clip rectangle.</param>
    public void PushClip(Rect rectangle)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        _commands.Add(new ClipDrawCommand(rectangle));
    }

    /// <summary>Pushes a geometry clip through the canonical WPF drawing API.</summary>
    /// <param name="clipGeometry">The clip geometry.</param>
    public void PushClip(Geometry clipGeometry)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        ArgumentNullException.ThrowIfNull(clipGeometry);
        _commands.Add(new ClipDrawCommand(clipGeometry.Bounds, clipGeometry));
    }

    /// <summary>Replays retained live-source drawing identity without capturing a transient native pointer.</summary>
    /// <param name="command">The retained drawing command.</param>
    internal void Replay(DrawCommand command)
    {
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
        _commands.Add(command);
    }

    /// <summary>Closes this context once and publishes managed commands only during explicit disposal.</summary>
    /// <param name="disposing">Whether managed drawing publication is permitted.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (Interlocked.Exchange(ref _closed, 1) != 0)
        {
            return;
        }

        if (!disposing)
        {
            return;
        }

        _complete?.Invoke(_commands.ToArray());
    }
}
