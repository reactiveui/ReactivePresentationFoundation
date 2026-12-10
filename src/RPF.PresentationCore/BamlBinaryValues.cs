// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Media/XamlSerializationHelper.cs,
// ParserStreamGeometryContext.cs and the Xaml*Serializer classes of PresentationFramework.
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace MS.Internal.Media;

/// <summary>Reads the compact binary forms that the BAML compiler stores for the values of the collection, path and point serializers.</summary>
internal static class BamlBinaryValues
{
    /// <summary>The factor that a scaled integer is multiplied with to give the double that it stores.</summary>
    private const double InverseScaleFactor = 0.000001;

    /// <summary>The mask of the operation code in the first byte of a geometry record.</summary>
    private const byte OpCodeMask = 0x0F;

    /// <summary>The mask of the low nibble of the packed byte of an arc.</summary>
    private const byte LowNibble = 0x0F;

    /// <summary>The mask of the high nibble of the packed byte of an arc.</summary>
    private const byte HighNibble = 0xF0;

    /// <summary>The flag of the first boolean in a geometry record.</summary>
    private const byte SetBool1 = 0x10;

    /// <summary>The flag of the second boolean in a geometry record.</summary>
    private const byte SetBool2 = 0x20;

    /// <summary>The flag of the third boolean in a geometry record.</summary>
    private const byte SetBool3 = 0x40;

    /// <summary>The flag of the fourth boolean in a geometry record.</summary>
    private const byte SetBool4 = 0x80;

    /// <summary>The kinds of number that the binary form stores.</summary>
    private enum FloatType
    {
        /// <summary>The number is zero.</summary>
        Zero = 1,

        /// <summary>The number is one.</summary>
        One = 2,

        /// <summary>The number is minus one.</summary>
        MinusOne = 3,

        /// <summary>The number is a 32-bit integer that is divided by one million.</summary>
        ScaledInteger = 4,

        /// <summary>The number is a 64-bit floating point number.</summary>
        Double = 5,
    }

    /// <summary>The kinds of storage of an integer collection.</summary>
    private enum IntegerCollectionType
    {
        /// <summary>The storage is not known.</summary>
        Unknown = 0,

        /// <summary>The integers are consecutive and only the first is stored.</summary>
        Consecutive = 1,

        /// <summary>Each integer is stored in one byte.</summary>
        Byte = 2,

        /// <summary>Each integer is stored in two bytes.</summary>
        UShort = 3,

        /// <summary>Each integer is stored in four bytes.</summary>
        Integer = 4,
    }

    /// <summary>The operations of a stored geometry.</summary>
    private enum GeometryOpCode
    {
        /// <summary>Starts a figure.</summary>
        BeginFigure = 0,

        /// <summary>Adds a line.</summary>
        LineTo = 1,

        /// <summary>Adds a quadratic Bezier curve.</summary>
        QuadraticBezierTo = 2,

        /// <summary>Adds a cubic Bezier curve.</summary>
        BezierTo = 3,

        /// <summary>Adds a series of lines.</summary>
        PolyLineTo = 4,

        /// <summary>Adds a series of quadratic Bezier curves.</summary>
        PolyQuadraticBezierTo = 5,

        /// <summary>Adds a series of cubic Bezier curves.</summary>
        PolyBezierTo = 6,

        /// <summary>Adds an arc.</summary>
        ArcTo = 7,

        /// <summary>Ends the geometry.</summary>
        Closed = 8,

        /// <summary>Sets the fill rule.</summary>
        FillRule = 9,
    }

    /// <summary>Reads a number in the format of the BAML serializers.</summary>
    /// <param name="reader">The reader positioned at the kind byte.</param>
    /// <returns>The number.</returns>
    /// <exception cref="ArgumentException">The kind is not known.</exception>
    internal static double ReadDouble(BinaryReader reader) => (FloatType)reader.ReadByte() switch
    {
        FloatType.Zero => 0.0,
        FloatType.One => 1.0,
        FloatType.MinusOne => -1.0,
        FloatType.ScaledInteger => ReadScaledInteger(reader),
        FloatType.Double => reader.ReadDouble(),
        _ => throw new ArgumentException("The binary form of a number has an unknown type.", nameof(reader)),
    };

    /// <summary>Reads a collection of integers.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The collection.</returns>
    /// <exception cref="ArgumentException">The count is negative or the storage is not known.</exception>
    internal static Int32Collection ReadInt32Collection(BinaryReader reader)
    {
        var type = (IntegerCollectionType)reader.ReadByte();
        var count = reader.ReadInt32();
        if (count < 0)
        {
            throw new ArgumentException("The length of an integer collection cannot be less than zero.", nameof(reader));
        }

        var collection = new Int32Collection(count);
        if (type == IntegerCollectionType.Consecutive)
        {
            var first = reader.ReadInt32();
            for (var index = 0; index < count; index++)
            {
                collection.Add(first + index);
            }

            return collection;
        }

        if (type is not (IntegerCollectionType.Byte or IntegerCollectionType.UShort or IntegerCollectionType.Integer))
        {
            throw new ArgumentException("The binary form of an integer collection has an unknown index type.", nameof(reader));
        }

        for (var index = 0; index < count; index++)
        {
            collection.Add(type switch
            {
                IntegerCollectionType.Byte => reader.ReadByte(),
                IntegerCollectionType.UShort => reader.ReadUInt16(),
                _ => reader.ReadInt32(),
            });
        }

        return collection;
    }

    /// <summary>Reads a collection of points.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The collection.</returns>
    internal static PointCollection ReadPointCollection(BinaryReader reader)
    {
        var count = reader.ReadUInt32();
        var collection = new PointCollection((int)count);
        for (uint index = 0; index < count; index++)
        {
            collection.Add(ReadPoint(reader));
        }

        return collection;
    }

    /// <summary>Reads a collection of three-dimensional points.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The collection.</returns>
    internal static Point3DCollection ReadPoint3DCollection(BinaryReader reader)
    {
        var count = reader.ReadUInt32();
        var collection = new Point3DCollection((int)count);
        for (uint index = 0; index < count; index++)
        {
            var x = ReadDouble(reader);
            var y = ReadDouble(reader);
            collection.Add(new(x, y, ReadDouble(reader)));
        }

        return collection;
    }

    /// <summary>Reads a collection of three-dimensional vectors.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The collection.</returns>
    internal static Vector3DCollection ReadVector3DCollection(BinaryReader reader)
    {
        var count = reader.ReadUInt32();
        var collection = new Vector3DCollection((int)count);
        for (uint index = 0; index < count; index++)
        {
            var x = ReadDouble(reader);
            var y = ReadDouble(reader);
            collection.Add(new(x, y, ReadDouble(reader)));
        }

        return collection;
    }

    /// <summary>Reads the data of a path, which the compiler stores as a sequence of geometry operations.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The frozen geometry.</returns>
    internal static StreamGeometry ReadStreamGeometry(BinaryReader reader)
    {
        var geometry = new StreamGeometry();
        using (var context = geometry.Open())
        {
            ReadGeometry(reader, context, geometry);
        }

        geometry.Freeze();
        return geometry;
    }

    /// <summary>Reads the operations of a geometry into a context until the closing operation.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="context">The context that receives the figures.</param>
    /// <param name="geometry">The geometry that receives the fill rule.</param>
    private static void ReadGeometry(BinaryReader reader, StreamGeometryContext context, StreamGeometry geometry)
    {
        while (true)
        {
            var first = reader.ReadByte();
            var operation = (GeometryOpCode)(first & OpCodeMask);
            if (operation == GeometryOpCode.Closed)
            {
                return;
            }

            if (operation == GeometryOpCode.FillRule)
            {
                geometry.FillRule = (first & SetBool1) != 0 ? FillRule.Nonzero : FillRule.EvenOdd;
                continue;
            }

            if (operation == GeometryOpCode.ArcTo)
            {
                ReadArc(reader, first, context);
                continue;
            }

            ReadOperation(reader, context, operation, first);
        }
    }

    /// <summary>Reads one figure operation into a context.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="context">The context that receives the figure.</param>
    /// <param name="operation">The operation.</param>
    /// <param name="first">The first byte of the operation.</param>
    private static void ReadOperation(BinaryReader reader, StreamGeometryContext context, GeometryOpCode operation, byte first)
    {
        switch (operation)
        {
            case GeometryOpCode.BeginFigure:
            {
                var start = ReadPointAndFlags(reader, first, out var isFilled, out var isClosed);
                context.BeginFigure(start, isFilled, isClosed);
                break;
            }

            case GeometryOpCode.LineTo:
            {
                var line = ReadPointAndFlags(reader, first, out var isStroked, out var isSmoothJoin);
                context.LineTo(line, isStroked, isSmoothJoin);
                break;
            }

            case GeometryOpCode.QuadraticBezierTo:
            {
                var control = ReadPointAndFlags(reader, first, out var isStroked, out var isSmoothJoin);
                context.QuadraticBezierTo(control, ReadPoint(reader), isStroked, isSmoothJoin);
                break;
            }

            case GeometryOpCode.BezierTo:
            {
                var control = ReadPointAndFlags(reader, first, out var isStroked, out var isSmoothJoin);
                var second = ReadPoint(reader);
                context.BezierTo(control, second, ReadPoint(reader), isStroked, isSmoothJoin);
                break;
            }

            case GeometryOpCode.PolyLineTo:
            {
                var points = ReadPoints(reader, first, out var isStroked, out var isSmoothJoin);
                context.PolyLineTo(points, isStroked, isSmoothJoin);
                break;
            }

            case GeometryOpCode.PolyQuadraticBezierTo:
            {
                var points = ReadPoints(reader, first, out var isStroked, out var isSmoothJoin);
                context.PolyQuadraticBezierTo(points, isStroked, isSmoothJoin);
                break;
            }

            case GeometryOpCode.PolyBezierTo:
            {
                var points = ReadPoints(reader, first, out var isStroked, out var isSmoothJoin);
                context.PolyBezierTo(points, isStroked, isSmoothJoin);
                break;
            }

            default:
                break;
        }
    }

    /// <summary>Reads an arc operation.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="first">The first byte of the operation.</param>
    /// <param name="context">The context that receives the arc.</param>
    private static void ReadArc(BinaryReader reader, byte first, StreamGeometryContext context)
    {
        var end = ReadPointAndFlags(reader, first, out var isStroked, out var isSmoothJoin);
        var packed = reader.ReadByte();
        var isLargeArc = (packed & LowNibble) != 0;
        var sweep = (packed & HighNibble) != 0 ? SweepDirection.Clockwise : SweepDirection.Counterclockwise;
        var width = ReadDouble(reader);
        var height = ReadDouble(reader);
        context.ArcTo(end, new(width, height), ReadDouble(reader), isLargeArc, sweep, isStroked, isSmoothJoin);
    }

    /// <summary>Reads a point.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The point.</returns>
    private static Point ReadPoint(BinaryReader reader)
    {
        var x = ReadDouble(reader);
        return new(x, ReadDouble(reader));
    }

    /// <summary>Reads a counted list of points that follows the first byte of an operation.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="first">The first byte of the operation, which holds the two flags.</param>
    /// <param name="isStroked">The first flag.</param>
    /// <param name="isSmoothJoin">The second flag.</param>
    /// <returns>The points.</returns>
    private static List<Point> ReadPoints(BinaryReader reader, byte first, out bool isStroked, out bool isSmoothJoin)
    {
        isStroked = (first & SetBool1) != 0;
        isSmoothJoin = (first & SetBool2) != 0;
        var count = reader.ReadInt32();
        var points = new List<Point>(count);
        for (var index = 0; index < count; index++)
        {
            points.Add(ReadPoint(reader));
        }

        return points;
    }

    /// <summary>Reads a point whose coordinates the first byte of the operation describes.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="first">The first byte of the operation, which holds two flags and the number kinds of the coordinates.</param>
    /// <param name="flag1">The first flag.</param>
    /// <param name="flag2">The second flag.</param>
    /// <returns>The point.</returns>
    private static Point ReadPointAndFlags(BinaryReader reader, byte first, out bool flag1, out bool flag2)
    {
        flag1 = (first & SetBool1) != 0;
        flag2 = (first & SetBool2) != 0;
        var x = (first & SetBool3) != 0 ? ReadScaledInteger(reader) : ReadDouble(reader);
        var y = (first & SetBool4) != 0 ? ReadScaledInteger(reader) : ReadDouble(reader);
        return new(x, y);
    }

    /// <summary>Reads a scaled integer.</summary>
    /// <param name="reader">The reader.</param>
    /// <returns>The number.</returns>
    private static double ReadScaledInteger(BinaryReader reader) => reader.ReadInt32() * InverseScaleFactor;
}
