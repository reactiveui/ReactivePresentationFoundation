// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Media/ParserStreamGeometryContext.cs.
using System.IO;
using System.Windows;

namespace MS.Internal.Media;

/// <summary>
/// Writes the figures of a path in the compact binary form that the BAML compiler stores for path data. It is the writing half of
/// WPF's <c>ParserStreamGeometryContext</c>, without the geometry context base type, because the path mini-language parser is its
/// only caller.
/// </summary>
internal sealed class BamlGeometryWriter
{
    /// <summary>The mask of the high nibble of the packed byte of an arc.</summary>
    private const byte HighNibble = 0xF0;

    /// <summary>The mask of the low nibble of the packed byte of an arc.</summary>
    private const byte LowNibble = 0x0F;

    /// <summary>The flag of the first boolean in a geometry record.</summary>
    private const byte SetBool1 = 0x10;

    /// <summary>The flag of the second boolean in a geometry record.</summary>
    private const byte SetBool2 = 0x20;

    /// <summary>The flag of the third boolean in a geometry record.</summary>
    private const byte SetBool3 = 0x40;

    /// <summary>The flag of the fourth boolean in a geometry record.</summary>
    private const byte SetBool4 = 0x80;

    /// <summary>The writer, which must support seeking because the start of a figure is written again when the figure is finished.</summary>
    private readonly BinaryWriter _writer;

    /// <summary>The start point of the pending figure.</summary>
    private Point _startPoint;

    /// <summary>Whether the pending figure is closed.</summary>
    private bool _isClosed;

    /// <summary>Whether the pending figure is filled.</summary>
    private bool _isFilled;

    /// <summary>The position of the start of the pending figure in the stream, or -1 when there is none.</summary>
    private int _figureStreamPosition = -1;

    /// <summary>Initializes a new instance of the <see cref="BamlGeometryWriter"/> class.</summary>
    /// <param name="writer">The writer, over a stream that supports seeking.</param>
    internal BamlGeometryWriter(BinaryWriter writer) => _writer = writer;

    /// <summary>The operations of a stored geometry.</summary>
    private enum OpCode
    {
        /// <summary>Starts a figure.</summary>
        BeginFigure = 0,

        /// <summary>Adds a line.</summary>
        LineTo = 1,

        /// <summary>Adds a quadratic Bezier curve.</summary>
        QuadraticBezierTo = 2,

        /// <summary>Adds a cubic Bezier curve.</summary>
        BezierTo = 3,

        /// <summary>Adds an arc.</summary>
        ArcTo = 7,

        /// <summary>Ends the geometry.</summary>
        Closed = 8,

        /// <summary>Sets the fill rule.</summary>
        FillRule = 9,
    }

    /// <summary>Gets the position in the stream of the writer.</summary>
    private int CurrentStreamPosition => checked((int)_writer.Seek(0, SeekOrigin.Current));

    /// <summary>Writes the fill rule.</summary>
    /// <param name="nonzero">Whether the fill rule is nonzero, and not even-odd.</param>
    internal void SetFillRule(bool nonzero) => _writer.Write(PackByte(OpCode.FillRule, nonzero, false, false, false));

    /// <summary>Starts a figure.</summary>
    /// <param name="startPoint">The start point.</param>
    /// <param name="isFilled">Whether the figure is filled.</param>
    /// <param name="isClosed">Whether the figure is closed.</param>
    internal void BeginFigure(Point startPoint, bool isFilled, bool isClosed)
    {
        // The start of the previous figure is written again with its final closed state.
        FinishFigure();
        _startPoint = startPoint;
        _isFilled = isFilled;
        _isClosed = isClosed;
        _figureStreamPosition = CurrentStreamPosition;

        // This reserves exactly the space that the final record takes, because the size depends only on the point.
        WritePointAndTwoBools(OpCode.BeginFigure, startPoint, isFilled, isClosed);
    }

    /// <summary>Adds a line to the figure.</summary>
    /// <param name="point">The end point.</param>
    /// <param name="isStroked">Whether the line is stroked.</param>
    /// <param name="isSmoothJoin">Whether the join is smooth.</param>
    internal void LineTo(Point point, bool isStroked, bool isSmoothJoin) =>
        WritePointAndTwoBools(OpCode.LineTo, point, isStroked, isSmoothJoin);

    /// <summary>Adds a quadratic Bezier curve to the figure.</summary>
    /// <param name="point1">The control point.</param>
    /// <param name="point2">The end point.</param>
    /// <param name="isStroked">Whether the curve is stroked.</param>
    /// <param name="isSmoothJoin">Whether the join is smooth.</param>
    internal void QuadraticBezierTo(Point point1, Point point2, bool isStroked, bool isSmoothJoin)
    {
        WritePointAndTwoBools(OpCode.QuadraticBezierTo, point1, isStroked, isSmoothJoin);
        BamlBinaryEncoder.WriteDouble(_writer, point2.X);
        BamlBinaryEncoder.WriteDouble(_writer, point2.Y);
    }

    /// <summary>Adds a cubic Bezier curve to the figure.</summary>
    /// <param name="point1">The first control point.</param>
    /// <param name="point2">The second control point.</param>
    /// <param name="point3">The end point.</param>
    /// <param name="isStroked">Whether the curve is stroked.</param>
    /// <param name="isSmoothJoin">Whether the join is smooth.</param>
    internal void BezierTo(Point point1, Point point2, Point point3, bool isStroked, bool isSmoothJoin)
    {
        WritePointAndTwoBools(OpCode.BezierTo, point1, isStroked, isSmoothJoin);
        BamlBinaryEncoder.WriteDouble(_writer, point2.X);
        BamlBinaryEncoder.WriteDouble(_writer, point2.Y);
        BamlBinaryEncoder.WriteDouble(_writer, point3.X);
        BamlBinaryEncoder.WriteDouble(_writer, point3.Y);
    }

    /// <summary>Adds an arc to the figure.</summary>
    /// <param name="point">The end point.</param>
    /// <param name="size">The radii.</param>
    /// <param name="rotationAngle">The rotation of the ellipse in degrees.</param>
    /// <param name="isLargeArc">Whether the arc is the large one.</param>
    /// <param name="clockwise">Whether the arc sweeps clockwise.</param>
    /// <param name="isStroked">Whether the arc is stroked.</param>
    /// <param name="isSmoothJoin">Whether the join is smooth.</param>
    internal void ArcTo(Point point, Size size, double rotationAngle, bool isLargeArc, bool clockwise, bool isStroked, bool isSmoothJoin)
    {
        WritePointAndTwoBools(OpCode.ArcTo, point, isStroked, isSmoothJoin);

        // The large arc flag and the sweep direction share a byte, one in each nibble.
        byte packed = 0;
        if (isLargeArc)
        {
            packed = LowNibble;
        }

        if (clockwise)
        {
            packed |= HighNibble;
        }

        _writer.Write(packed);
        BamlBinaryEncoder.WriteDouble(_writer, size.Width);
        BamlBinaryEncoder.WriteDouble(_writer, size.Height);
        BamlBinaryEncoder.WriteDouble(_writer, rotationAngle);
    }

    /// <summary>Sets the closed state of the pending figure.</summary>
    /// <param name="closed">Whether the figure is closed.</param>
    internal void SetClosedState(bool closed) => _isClosed = closed;

    /// <summary>Finishes the last figure and writes the end of the geometry.</summary>
    internal void MarkEndOfGeometry()
    {
        FinishFigure();
        _writer.Write((byte)OpCode.Closed);
    }

    /// <summary>Packs an operation code and up to four booleans into a byte.</summary>
    /// <param name="code">The operation code, in the low nibble.</param>
    /// <param name="bool1">The first boolean, in bit 4.</param>
    /// <param name="bool2">The second boolean, in bit 5.</param>
    /// <param name="bool3">The third boolean, in bit 6.</param>
    /// <param name="bool4">The fourth boolean, in bit 7.</param>
    /// <returns>The byte.</returns>
    private static byte PackByte(OpCode code, bool bool1, bool bool2, bool bool3, bool bool4)
    {
        var packed = (byte)code;
        if (bool1)
        {
            packed |= SetBool1;
        }

        if (bool2)
        {
            packed |= SetBool2;
        }

        if (bool3)
        {
            packed |= SetBool3;
        }

        if (bool4)
        {
            packed |= SetBool4;
        }

        return packed;
    }

    /// <summary>Writes the start of the pending figure again, now that its closed state is final.</summary>
    private void FinishFigure()
    {
        if (_figureStreamPosition <= -1)
        {
            return;
        }

        var currentOffset = CurrentStreamPosition;
        _ = _writer.Seek(_figureStreamPosition, SeekOrigin.Begin);
        WritePointAndTwoBools(OpCode.BeginFigure, _startPoint, _isFilled, _isClosed);
        _ = _writer.Seek(currentOffset, SeekOrigin.Begin);
    }

    /// <summary>
    /// Writes an operation with a point and two booleans: a byte that holds the operation, the booleans and whether each coordinate is a
    /// scaled integer, and then the coordinates.
    /// </summary>
    /// <param name="code">The operation.</param>
    /// <param name="point">The point.</param>
    /// <param name="bool1">The first boolean.</param>
    /// <param name="bool2">The second boolean.</param>
    private void WritePointAndTwoBools(OpCode code, Point point, bool bool1, bool bool2)
    {
        var isScaledX = BamlBinaryEncoder.TryConvertToScaledInteger(point.X, out var scaledX);
        var isScaledY = BamlBinaryEncoder.TryConvertToScaledInteger(point.Y, out var scaledY);
        _writer.Write(PackByte(code, bool1, bool2, isScaledX, isScaledY));
        WriteCoordinate(point.X, isScaledX, scaledX);
        WriteCoordinate(point.Y, isScaledY, scaledY);
    }

    /// <summary>Writes a coordinate.</summary>
    /// <param name="value">The coordinate.</param>
    /// <param name="isScaledInteger">Whether the first byte of the operation says that the coordinate is a scaled integer.</param>
    /// <param name="scaled">The scaled integer.</param>
    private void WriteCoordinate(double value, bool isScaledInteger, int scaled)
    {
        if (isScaledInteger)
        {
            _writer.Write(scaled);
        }
        else
        {
            BamlBinaryEncoder.WriteDouble(_writer, value);
        }
    }
}
