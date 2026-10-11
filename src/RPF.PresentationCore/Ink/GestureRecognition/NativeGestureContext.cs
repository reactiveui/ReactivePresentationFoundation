// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/GestureRecognizer/NativeRecognizer.cs.
using System.Windows.Ink;
using System.Windows.Ink.Serialization;
using System.Windows.Input;

namespace MS.Internal.Ink.GestureRecognition;

/// <summary>A context of the Tablet PC gesture recognizer: the enabled gestures, the strokes handed to the recognizer and the reading of its results.</summary>
internal sealed class NativeGestureContext : IGestureRecognizerContext
{
    /// <summary>The number of gestures that the recognizer defines, which is the size of the range of all gestures.</summary>
    private const ushort MaximumGestureCount = 256;

    /// <summary>The first value of the range of gestures, which is the value of <see cref="ApplicationGesture.NoGesture"/>.</summary>
    private const ushort GestureNull = 0xF000;

    /// <summary>The largest number of stylus points of a stroke that are handed to the recognizer.</summary>
    private const int MaximumStylusPoints = 10_000;

    /// <summary>The number of values in a packet: the horizontal position, the vertical position and the pressure.</summary>
    private const int PacketLength = 3;

    /// <summary>The index of the vertical position in a packet.</summary>
    private const int VerticalIndex = 1;

    /// <summary>The index of the pressure in a packet.</summary>
    private const int PressureIndex = 2;

    /// <summary>The functions of the library.</summary>
    private readonly IMshwgstApi _api;

    /// <summary>The handle of the context, or zero after it was destroyed.</summary>
    private nint _context;

    /// <summary>Initializes a new instance of the <see cref="NativeGestureContext"/> class.</summary>
    /// <param name="api">The functions of the library.</param>
    /// <param name="context">The handle of the context, which this instance owns.</param>
    internal NativeGestureContext(IMshwgstApi api, nint context)
    {
        _api = api;
        _context = context;
    }

    /// <inheritdoc />
    public void SetEnabledGestures(ApplicationGesture[] enabledGestures)
    {
        ArgumentNullException.ThrowIfNull(enabledGestures);
        ObjectDisposedException.ThrowIf(_context == 0, this);
        var ranges = new GestureCharacterRange[enabledGestures.Length];
        if (enabledGestures.Length == 1 && enabledGestures[0] == ApplicationGesture.AllGestures)
        {
            ranges[0] = new() { Low = GestureNull, Count = MaximumGestureCount };
        }
        else
        {
            for (var index = 0; index < ranges.Length; index++)
            {
                ranges[index] = new() { Low = (ushort)enabledGestures[index], Count = 1 };
            }
        }

        if (_api.SetEnabledUnicodeRanges(_context, ranges) < 0)
        {
            throw new InvalidOperationException("The gesture recognizer could not enable the gestures.");
        }
    }

    /// <inheritdoc />
    public GestureRecognitionResult[] Recognize(StrokeCollection strokes)
    {
        ArgumentNullException.ThrowIfNull(strokes);
        ObjectDisposedException.ThrowIf(_context == 0, this);
        if (strokes.Count == 0)
        {
            return [];
        }

        if (_api.ResetContext(_context) < 0 || AddStrokes(strokes) < 0 || _api.Process(_context, out _) < 0)
        {
            throw new InvalidOperationException("The gesture could not be recognized.");
        }

        return _api.HasGetAlternateList ? NativeGestureResults.ReadAlternates(_api, _context) : NativeGestureResults.ReadLattice(_api, _context);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        var context = _context;
        if (context == 0)
        {
            return;
        }

        _context = 0;
        _ = _api.DestroyContext(context);
    }

    /// <summary>Describes the three properties of the packets of a stroke: the positions with the default metrics, and the pressure with the metrics of the stylus points.</summary>
    /// <param name="description">The description of the stylus points.</param>
    /// <returns>The properties.</returns>
    private static GesturePacketProperty[] Properties(StylusPointDescription description) =>
    [
        Property(StylusPointPropertyIds.X, StylusPointPropertyInfoDefaults.X),
        Property(StylusPointPropertyIds.Y, StylusPointPropertyInfoDefaults.Y),
        Property(StylusPointPropertyIds.NormalPressure, description.GetPropertyInfo(StylusPointProperties.NormalPressure)),
    ];

    /// <summary>Describes a property of the packets.</summary>
    /// <param name="id">The identifier of the property.</param>
    /// <param name="info">The metrics of the property.</param>
    /// <returns>The property.</returns>
    private static GesturePacketProperty Property(Guid id, StylusPointPropertyInfo info) => new()
    {
        Id = id,
        Metrics = new()
        {
            LogicalMinimum = info.Minimum,
            LogicalMaximum = info.Maximum,
            Units = (int)info.Unit,
            Resolution = info.Resolution,
        },
    };

    /// <summary>Converts stylus points to packets of the horizontal position, the vertical position and the pressure, with the positions in HIMETRIC units.</summary>
    /// <param name="stylusPoints">The stylus points.</param>
    /// <returns>The packets.</returns>
    private static int[] Packets(StylusPointCollection stylusPoints)
    {
        var count = Math.Min(stylusPoints.Count, MaximumStylusPoints);
        var packets = new int[count * PacketLength];
        for (var index = 0; index < count; index++)
        {
            var point = stylusPoints[index];
            var offset = index * PacketLength;
            packets[offset] = (int)Math.Round(point.X * StrokeCollectionSerializer.AvalonToHimetricMultiplier);
            packets[offset + VerticalIndex] = (int)Math.Round(point.Y * StrokeCollectionSerializer.AvalonToHimetricMultiplier);
            packets[offset + PressureIndex] = point.GetPropertyValue(StylusPointProperties.NormalPressure);
        }

        return packets;
    }

    /// <summary>Hands the strokes to the recognizer and ends the input.</summary>
    /// <param name="strokes">The strokes.</param>
    /// <returns>The HRESULT.</returns>
    private int AddStrokes(StrokeCollection strokes)
    {
        var transform = new GestureTransform { M11 = 1, M22 = 1 };
        foreach (var stroke in strokes)
        {
            var stylusPoints = stroke.StylusPoints;
            if (stylusPoints.Count == 0)
            {
                return NativeGestureResults.Failure;
            }

            var hr = _api.AddStroke(_context, Properties(stylusPoints.Description), Packets(stylusPoints), in transform);
            if (hr < 0)
            {
                return hr;
            }
        }

        return _api.EndInkInput(_context);
    }
}
