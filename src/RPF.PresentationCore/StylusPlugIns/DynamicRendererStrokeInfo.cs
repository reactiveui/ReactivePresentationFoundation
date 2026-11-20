// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/Input/Stylus/Common/DynamicRenderer.cs.
using System.Windows.Ink;
using System.Windows.Media;

namespace System.Windows.Input.StylusPlugIns;

#nullable disable annotations

/// <summary>Tracks one stroke that a <see cref="DynamicRenderer"/> draws while the stylus is down.</summary>
internal sealed class DynamicRendererStrokeInfo
{
    /// <summary>The alpha value that the brush of a stroke has, as the opacity of the stroke visual carries the transparency of the color.</summary>
    private const byte SolidStrokeAlpha = 255;

    /// <summary>Initializes a new instance of the <see cref="DynamicRendererStrokeInfo"/> class.</summary>
    /// <param name="drawingAttributes">The attributes to draw the stroke with; they are copied for the duration of the stroke.</param>
    /// <param name="stylusDeviceId">The identifier of the stylus that draws the stroke.</param>
    /// <param name="startTimestamp">The time the stroke started.</param>
    internal DynamicRendererStrokeInfo(DrawingAttributes drawingAttributes, int stylusDeviceId, int startTimestamp)
    {
        StylusId = stylusDeviceId;
        StartTime = startTimestamp;
        LastTime = startTimestamp;
        DrawingAttributes = drawingAttributes.Clone();
        var color = DrawingAttributes.Color;
        Opacity = DrawingAttributes.IsHighlighter ? 0 : color.A / (double)SolidStrokeAlpha;
        color.A = SolidStrokeAlpha;
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        FillBrush = brush;
    }

    /// <summary>Gets the identifier of the stylus that draws the stroke.</summary>
    internal int StylusId { get; }

    /// <summary>Gets the time the stroke started.</summary>
    internal int StartTime { get; }

    /// <summary>Gets or sets the time of the latest point of the stroke.</summary>
    internal int LastTime { get; set; }

    /// <summary>Gets or sets the visual that holds the drawn parts of the stroke.</summary>
    internal ContainerVisual StrokeCV { get; set; }

    /// <summary>Gets or sets a value indicating whether the stylus up of the stroke was seen.</summary>
    internal bool SeenUp { get; set; }

    /// <summary>Gets or sets a value indicating whether the stroke was started by a reset.</summary>
    internal bool IsReset { get; set; }

    /// <summary>Gets or sets the brush the stroke is drawn with, which is cleared once the stroke was aborted or has ended.</summary>
    internal SolidColorBrush FillBrush { get; set; }

    /// <summary>Gets or sets the last point that was drawn, from which the next part continues.</summary>
    internal StylusPoint? LastPoint { get; set; }

    /// <summary>Gets the attributes the stroke is drawn with.</summary>
    internal DrawingAttributes DrawingAttributes { get; }

    /// <summary>Gets the opacity of the stroke visual.</summary>
    internal double Opacity { get; }

    /// <summary>Determines whether a time belongs to the stroke, which deals with a tick count that wrapped.</summary>
    /// <param name="timestamp">The time.</param>
    /// <returns>True when the time is within the stroke.</returns>
    internal bool IsTimestampWithin(int timestamp)
    {
        if (!SeenUp)
        {
            return true;
        }

        return StartTime < LastTime ? timestamp >= StartTime && timestamp <= LastTime : timestamp >= StartTime || timestamp <= LastTime;
    }

    /// <summary>Determines whether a time lies after the latest point of an open stroke, which deals with a tick count that wrapped.</summary>
    /// <param name="timestamp">The time.</param>
    /// <returns>True when the time follows the stroke.</returns>
    internal bool IsTimestampAfter(int timestamp)
    {
        if (SeenUp)
        {
            return false;
        }

        return LastTime < StartTime ? timestamp >= LastTime && timestamp <= StartTime : timestamp >= LastTime || (LastTime > 0 && timestamp < 0);
    }
}

#nullable restore annotations
