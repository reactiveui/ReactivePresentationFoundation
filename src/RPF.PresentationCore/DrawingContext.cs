// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Threading;

namespace System.Windows.Media;

#nullable disable annotations

/// <summary>Provides an abstract drawing surface for retained drawing commands.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "SST2300", Justification = "WPF DrawingContext uses explicit IDisposable and protected abstract DisposeCore instead of Dispose(bool).")]
public abstract partial class DrawingContext : DispatcherObject, IDisposable
{
    /// <summary>Initializes a new instance of the <see cref="DrawingContext"/> class.</summary>
    internal DrawingContext()
    {
    }

    /// <summary>Gets retained commands for presentation infrastructure.</summary>
    internal IReadOnlyList<DrawCommand> Commands => Recorder.Commands;

    /// <summary>Gets or sets whether queries include retained hidden content.</summary>
    internal bool IncludeHiddenContent { get; set; }

    /// <summary>Gets the recording implementation used by presentation infrastructure.</summary>
    private RPF.Presentation.DrawingRecorder Recorder => (RPF.Presentation.DrawingRecorder)this;

    /// <summary>Closes this drawing context.</summary>
    public abstract void Close();

    /// <summary>Provides the DrawRectangle drawing operation.</summary>
    /// <param name="brush">The brush value.</param>
    /// <param name="pen">The pen value.</param>
    /// <param name="rectangle">The rectangle value.</param>
    public abstract void DrawRectangle(Brush brush, Pen pen, Rect rectangle);

    /// <summary>Provides the DrawRoundedRectangle drawing operation.</summary>
    /// <param name="brush">The brush value.</param>
    /// <param name="pen">The pen value.</param>
    /// <param name="rectangle">The rectangle value.</param>
    /// <param name="radiusX">The radiusX value.</param>
    /// <param name="radiusY">The radiusY value.</param>
    public abstract void DrawRoundedRectangle(Brush brush, Pen pen, Rect rectangle, double radiusX, double radiusY);

    /// <summary>Provides the DrawGeometry drawing operation.</summary>
    /// <param name="brush">The brush value.</param>
    /// <param name="pen">The pen value.</param>
    /// <param name="geometry">The geometry value.</param>
    public abstract void DrawGeometry(Brush brush, Pen pen, Geometry geometry);

    /// <summary>Provides the DrawImage drawing operation.</summary>
    /// <param name="imageSource">The imageSource value.</param>
    /// <param name="rectangle">The rectangle value.</param>
    public abstract void DrawImage(ImageSource imageSource, Rect rectangle);

    /// <summary>Provides the DrawVideo drawing operation.</summary>
    /// <param name="player">The player value.</param>
    /// <param name="rectangle">The rectangle value.</param>
    public abstract void DrawVideo(MediaPlayer player, Rect rectangle);

    /// <summary>Provides the DrawVideo drawing operation.</summary>
    /// <param name="player">The player value.</param>
    /// <param name="rectangle">The rectangle value.</param>
    /// <param name="rectangleAnimations">The rectangleAnimations value.</param>
    public abstract void DrawVideo(MediaPlayer player, Rect rectangle, AnimationClock rectangleAnimations);

    /// <summary>Provides the Pop drawing operation.</summary>
    public abstract void Pop();

    /// <summary>Provides the PushClip drawing operation.</summary>
    /// <param name="clipGeometry">The clipGeometry value.</param>
    public abstract void PushClip(Geometry clipGeometry);

    /// <summary>Draws formatted text, ignoring a null text descriptor.</summary>
    /// <param name="formattedText">The text descriptor.</param>
    /// <param name="origin">The text origin.</param>
    public void DrawText(FormattedText formattedText, Point origin)
    {
        VerifyApiNonstructuralChange();
        if (formattedText is null)
        {
            return;
        }

        // As FormattedText.Draw of WPF does, the text is drawn from the glyph runs of its formatter lines. Without a font file (or with a
        // measurer that provides no glyphs) single-style text is recorded as one text command that the renderer lays out, and other
        // text as single-style pieces placed by the layout of the measurer.
        if (formattedText.TryDrawLines(this, origin))
        {
            return;
        }

        if (formattedText.IsPlain)
        {
            Recorder.RecordText(formattedText, formattedText.GetPlainOrigin(origin));
            return;
        }

        formattedText.DrawPieces(this, origin);
    }

    /// <summary>Closes the context during explicit disposal.</summary>
    void IDisposable.Dispose()
    {
        VerifyAccess();
        DisposeCore();
        GC.SuppressFinalize(this);
    }

    /// <summary>Replays a retained command through the recording implementation.</summary>
    /// <param name="command">The retained command.</param>
    internal void Replay(DrawCommand command) => Recorder.Record(command);

    /// <summary>Records a presentation-specific text command.</summary>
    /// <param name="text">The text.</param>
    /// <param name="foreground">The foreground brush.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="origin">The origin.</param>
    internal void RecordText(string text, Brush foreground, double fontSize, Point origin) => Recorder.RecordText(text, foreground, fontSize, origin);

    /// <summary>Records a presentation-specific text command that is shaped in one direction.</summary>
    /// <param name="text">The text.</param>
    /// <param name="foreground">The foreground brush.</param>
    /// <param name="fontSize">The font size.</param>
    /// <param name="origin">The top-left origin.</param>
    /// <param name="rightToLeft">Whether the text is shaped from right to left.</param>
    internal void RecordText(string text, Brush foreground, double fontSize, Point origin, bool rightToLeft) =>
        Recorder.RecordText(text, foreground, fontSize, origin, rightToLeft);

    /// <summary>Records a presentation-specific visual command.</summary>
    /// <param name="visual">The visual.</param>
    internal void RecordVisual(Visual visual) => Recorder.RecordVisual(visual);

    /// <summary>Records a presentation-specific rectangular clip.</summary>
    /// <param name="rectangle">The clip.</param>
    internal void RecordClip(Rect rectangle) => Recorder.RecordClip(rectangle);

    /// <summary>Releases the drawing context's recording resources.</summary>
    protected abstract void DisposeCore();

    /// <summary>Verifies access before an API operation that preserves object structure.</summary>
    protected virtual void VerifyApiNonstructuralChange() => VerifyAccess();
}
