// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Text;
using System.Windows.Ink;
using System.Windows.Input;

namespace RPF.Presentation.Tests;

/// <summary>Builds the strokes and the comparisons that the tests of the Ink Serialized Format share.</summary>
internal static class InkSerializedFormatTestData
{
    /// <summary>The factor that converts HIMETRIC units to device independent units.</summary>
    internal const double HimetricToAvalon = 96.0 / 2540.0;

    /// <summary>The factor that converts device independent units to HIMETRIC units.</summary>
    internal const double AvalonToHimetric = 2540.0 / 96.0;

    /// <summary>The number of decimal places that sizes are compared with.</summary>
    internal const int DecimalPlaces = 4;

    /// <summary>The number of values that describe a position.</summary>
    internal const int ValuesPerPosition = 2;

    /// <summary>Gets the bytes as hexadecimal text, so that a failed comparison shows the difference.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The text.</returns>
    internal static string Hex(byte[] bytes) => Convert.ToHexString(bytes);

    /// <summary>Gets the numbers as text, so that a failed comparison shows the difference.</summary>
    /// <param name="values">The numbers.</param>
    /// <returns>The text.</returns>
    internal static string Join(int[] values) => string.Join(',', Array.ConvertAll(values, static value => value.ToString(CultureInfo.InvariantCulture)));

    /// <summary>Saves a collection into a byte array.</summary>
    /// <param name="strokes">The strokes.</param>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The bytes.</returns>
    internal static byte[] Save(StrokeCollection strokes, bool compress)
    {
        using var stream = new MemoryStream();
        strokes.Save(stream, compress);
        return stream.ToArray();
    }

    /// <summary>Loads a collection from bytes.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The strokes.</returns>
    internal static StrokeCollection Load(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        return new(stream);
    }

    /// <summary>Saves and loads a collection.</summary>
    /// <param name="strokes">The strokes.</param>
    /// <param name="compress">Whether the data is compressed.</param>
    /// <returns>The strokes that were read back.</returns>
    internal static StrokeCollection RoundTrip(StrokeCollection strokes, bool compress) => Load(Save(strokes, compress));

    /// <summary>Creates a stroke from positions in HIMETRIC units, which become whole numbers again when the stroke is saved.</summary>
    /// <param name="positions">The X and Y values of the points in HIMETRIC units, one X value followed by one Y value for each point.</param>
    /// <returns>The stroke.</returns>
    internal static Stroke HimetricStroke(params int[] positions)
    {
        StylusPointCollection points = new();
        for (var index = 0; index < positions.Length; index += ValuesPerPosition)
        {
            points.Add(new StylusPoint(positions[index] * HimetricToAvalon, positions[index + 1] * HimetricToAvalon));
        }

        return new(points);
    }

    /// <summary>Describes a stroke in text, so that two strokes can be compared and a difference shows.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <returns>The text, which lists the points with all their values, the description of the points, the drawing attributes and the property data.</returns>
    internal static string Describe(Stroke stroke)
    {
        var text = new StringBuilder();
        var description = stroke.StylusPoints.Description;
        foreach (var info in description.GetStylusPointProperties())
        {
            _ = text.Append(CultureInfo.InvariantCulture, $"[{info.Id}|{info.IsButton}|{info.Minimum}|{info.Maximum}|{info.Unit}|{info.Resolution}]");
        }

        _ = text.AppendLine();
        foreach (var point in stroke.StylusPoints)
        {
            _ = text.Append(CultureInfo.InvariantCulture, $"{Math.Round(point.X * AvalonToHimetric)},{Math.Round(point.Y * AvalonToHimetric)}");
            foreach (var info in description.GetStylusPointProperties())
            {
                _ = text.Append(CultureInfo.InvariantCulture, $",{point.GetPropertyValue(info)}");
            }

            _ = text.AppendLine();
        }

        var attributes = stroke.DrawingAttributes;
        _ = text.Append(CultureInfo.InvariantCulture, $"{attributes.Color}|{Math.Round(attributes.Width, DecimalPlaces)}|{Math.Round(attributes.Height, DecimalPlaces)}|{attributes.StylusTip}|")
            .Append(CultureInfo.InvariantCulture, $"{attributes.StylusTipTransform}|{attributes.IsHighlighter}|{attributes.IgnorePressure}|{attributes.FitToCurve}");
        return text.ToString();
    }

    /// <summary>Gets the positions of a stroke in HIMETRIC units.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <returns>The X and Y values of the points, one X value followed by one Y value for each point.</returns>
    internal static int[] Positions(Stroke stroke)
    {
        var positions = new int[stroke.StylusPoints.Count * ValuesPerPosition];
        for (var index = 0; index < stroke.StylusPoints.Count; index++)
        {
            positions[index * ValuesPerPosition] = (int)Math.Round(stroke.StylusPoints[index].X * AvalonToHimetric);
            positions[(index * ValuesPerPosition) + 1] = (int)Math.Round(stroke.StylusPoints[index].Y * AvalonToHimetric);
        }

        return positions;
    }
}
