// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation;

/// <summary>Provides drawing context behavior.</summary>
public partial class DrawingRecorder : DrawingContext
{
    /// <summary>Stores the commands.</summary>
    private readonly List<DrawCommand> _commands = [];

    /// <summary>Stores the complete.</summary>
    private readonly Action<IReadOnlyList<DrawCommand>>? _complete;

    /// <summary>Stores the closed.</summary>
    private int _closed;

    /// <summary>Initializes a new instance of the <see cref = "DrawingRecorder"/> class.</summary>
    public DrawingRecorder()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "DrawingRecorder"/> class.</summary>
    /// <param name = "complete">The complete value.</param>
    internal DrawingRecorder(Action<IReadOnlyList<DrawCommand>> complete)
    {
        _complete = complete;
    }

    /// <summary>Gets the commands.</summary>
    public new IReadOnlyList<DrawCommand> Commands => _commands;

    /// <summary>Closes and publishes this drawing transaction.</summary>
    public override void Close()
    {
        VerifyApiNonstructuralChange();
        ((IDisposable)this).Dispose();
    }

    /// <summary>Closes this recorder once and publishes its retained commands.</summary>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2300", Justification = "This convenience method delegates to WPF's explicit IDisposable implementation and its DisposeCore hook.")]
    public void Dispose() => ((IDisposable)this).Dispose();

    /// <summary>Discards the recorded commands and opens the recorder again, so that one recorder can record the drawings of many visuals in turn.</summary>
    /// <exception cref="InvalidOperationException">The recorder publishes a drawing when it closes, as the one that <see cref="DrawingVisual.RenderOpen"/> returns does.</exception>
    public void Reset()
    {
        VerifyAccess();
        if (_complete is not null)
        {
            throw new InvalidOperationException("A recorder that publishes a drawing cannot be reset.");
        }

        _commands.Clear();
        _stateDepth = 0;
        IncludeHiddenContent = false;
        Volatile.Write(ref _closed, 0);
    }

    /// <summary>Performs the draw rectangle operation.</summary>
    /// <param name = "brush">The brush value.</param>
    /// <param name = "pen">The pen value.</param>
    /// <param name = "rectangle">The rectangle value.</param>
    public override void DrawRectangle(Brush? brush, Pen? pen, Rect rectangle) => DrawRoundedRectangle(brush, pen, rectangle, 0, 0);

    /// <summary>Performs the draw rounded rectangle operation.</summary>
    /// <param name = "brush">The brush value.</param>
    /// <param name = "pen">The pen value.</param>
    /// <param name = "rectangle">The rectangle value.</param>
    /// <param name = "radiusX">The radiusX value.</param>
    /// <param name = "radiusY">The radiusY value.</param>
    public override void DrawRoundedRectangle(Brush? brush, Pen? pen, Rect rectangle, double radiusX, double radiusY)
    {
        VerifyApiNonstructuralChange();
        _commands.Add(new RectangleDrawCommand(brush, pen, rectangle, radiusX, radiusY));
    }

    /// <summary>Draws a live geometry with an optional fill and stroke.</summary>
    /// <param name="brush">The optional fill brush.</param>
    /// <param name="pen">The optional stroke pen.</param>
    /// <param name="geometry">The geometry to retain.</param>
    public override void DrawGeometry(Brush? brush, Pen? pen, Geometry geometry)
    {
        VerifyApiNonstructuralChange();
        ArgumentNullException.ThrowIfNull(geometry);
        _commands.Add(new GeometryDrawCommand(brush, pen, geometry));
    }

    /// <summary>Draws an image into a rectangle.</summary>
    /// <param name="imageSource">The image source.</param>
    /// <param name="rectangle">The destination rectangle.</param>
    public override void DrawImage(ImageSource imageSource, Rect rectangle)
    {
        VerifyApiNonstructuralChange();
        if (imageSource is null)
        {
            return;
        }

        _commands.Add(new ImageDrawCommand(imageSource, rectangle));
    }

    /// <summary>Draws the latest due video frame from a shared player.</summary>
    /// <param name="player">The playback source.</param>
    /// <param name="rectangle">The destination rectangle.</param>
    public override void DrawVideo(MediaPlayer player, Rect rectangle) => DrawVideo(player, rectangle, null);

    /// <summary>Draws video into an optionally animated destination rectangle.</summary>
    /// <param name="player">The playback source.</param>
    /// <param name="rectangle">The base rectangle.</param>
    /// <param name="rectangleAnimations">An optional rectangle clock.</param>
    public override void DrawVideo(MediaPlayer player, Rect rectangle, AnimationClock? rectangleAnimations)
    {
        VerifyApiNonstructuralChange();
        ArgumentNullException.ThrowIfNull(player);
        if (rectangleAnimations is not null && rectangleAnimations.Timeline.TargetPropertyType != typeof(Rect))
        {
            throw new ArgumentException("The animation must produce rectangles.", nameof(rectangleAnimations));
        }

        _commands.Add(new VideoDrawCommand(player, rectangle, rectangleAnimations));
    }

    /// <summary>Restores the previous drawing state.</summary>
    public override void Pop()
    {
        VerifyApiNonstructuralChange();
        RecordState(new PopDrawCommand());
    }

    /// <summary>Pushes a geometry clip through the canonical WPF drawing API.</summary>
    /// <param name="clipGeometry">The clip geometry.</param>
    public override void PushClip(Geometry clipGeometry)
    {
        VerifyApiNonstructuralChange();
        if (clipGeometry is null)
        {
            RecordState(new TransformDrawCommand(null));
            return;
        }

        clipGeometry.VerifyAccess();
        RecordState(new ClipDrawCommand(clipGeometry.Bounds, clipGeometry));
    }

    /// <summary>Records formatted text.</summary>
    /// <param name="formattedText">The text descriptor.</param>
    /// <param name="origin">The text origin.</param>
    internal void RecordText(FormattedText formattedText, Point origin)
    {
        VerifyApiNonstructuralChange();
        _commands.Add(new FormattedTextDrawCommand(formattedText, origin) { Shaping = formattedText.GetPlainShapingOptions(), ShapedText = formattedText.GetPlainShapedText() });
    }

    /// <summary>Records presentation-specific text.</summary>
    /// <param name="text">The text.</param>
    /// <param name="foreground">The brush.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="origin">The origin.</param>
    internal new void RecordText(string text, Brush foreground, double fontSize, Point origin)
    {
        VerifyApiNonstructuralChange();
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(foreground);
        _commands.Add(new TextDrawCommand(text, foreground, fontSize, origin));
    }

    /// <summary>Records presentation-specific text that is shaped in one direction.</summary>
    /// <param name="text">The text.</param>
    /// <param name="foreground">The brush.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="origin">The top-left origin.</param>
    /// <param name="rightToLeft">Whether the text is shaped from right to left.</param>
    internal new void RecordText(string text, Brush foreground, double fontSize, Point origin, bool rightToLeft)
    {
        VerifyApiNonstructuralChange();
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(foreground);
        _commands.Add(new TextDrawCommand(text, foreground, fontSize, origin) { IsRightToLeft = rightToLeft });
    }

    /// <summary>Records an attached visual.</summary>
    /// <param name="visual">The visual.</param>
    internal new void RecordVisual(Visual visual)
    {
        VerifyApiNonstructuralChange();
        ArgumentNullException.ThrowIfNull(visual);
        _commands.Add(new VisualDrawCommand(visual));
    }

    /// <summary>Records a rectangular clip.</summary>
    /// <param name="rectangle">The clip.</param>
    internal new void RecordClip(Rect rectangle)
    {
        VerifyApiNonstructuralChange();
        RecordState(new ClipDrawCommand(rectangle));
    }

    /// <summary>Replays retained live-source drawing identity without capturing a transient native pointer.</summary>
    /// <param name="command">The retained drawing command.</param>
    internal void Record(DrawCommand command)
    {
        VerifyApiNonstructuralChange();
        RecordState(command);
    }

    /// <summary>Publishes the recorder during explicit disposal.</summary>
    protected override void DisposeCore() => Dispose(true);

    /// <summary>Verifies the owning thread and that recording remains open.</summary>
    protected override void VerifyApiNonstructuralChange()
    {
        VerifyAccess();
        ObjectDisposedException.ThrowIf(Volatile.Read(ref _closed) != 0, this);
    }

    /// <summary>Closes this context once and publishes managed commands only during explicit disposal.</summary>
    /// <param name="disposing">Whether managed drawing publication is permitted.</param>
    protected virtual void Dispose(bool disposing)
    {
        VerifyAccess();
        if (Interlocked.Exchange(ref _closed, 1) != 0)
        {
            return;
        }

        if (!disposing)
        {
            return;
        }

        while (_stateDepth > 0)
        {
            RecordState(new PopDrawCommand());
        }

        _complete?.Invoke(_commands.ToArray());
    }
}
