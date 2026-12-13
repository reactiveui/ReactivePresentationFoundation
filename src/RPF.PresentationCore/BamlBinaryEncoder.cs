// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Media/XamlSerializationHelper.cs and the
// ConvertStringToCustomBinary methods of the Xaml*Serializer classes of PresentationFramework.
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace MS.Internal.Media;

/// <summary>Writes the compact binary forms that the BAML writer stores for the values of the collection, path, enumeration and boolean serializers.</summary>
internal static class BamlBinaryEncoder
{
    /// <summary>The factor that a double is multiplied with to give the scaled integer that stores it.</summary>
    private const double ScaleFactor = 1_000_000;

    /// <summary>The largest value that the byte storage of an integer collection holds.</summary>
    private const int MaximumByte = byte.MaxValue;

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
        /// <summary>The integers are consecutive and only the first is stored.</summary>
        Consecutive = 1,

        /// <summary>Each integer is stored in one byte.</summary>
        Byte = 2,

        /// <summary>Each integer is stored in two bytes.</summary>
        UShort = 3,

        /// <summary>Each integer is stored in four bytes.</summary>
        Integer = 4,
    }

    /// <summary>Writes a number in the format of the BAML serializers.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The number.</param>
    internal static void WriteDouble(BinaryWriter writer, double value)
    {
        if (IsNear(value, 0.0))
        {
            writer.Write((byte)FloatType.Zero);
        }
        else if (IsNear(value, 1.0))
        {
            writer.Write((byte)FloatType.One);
        }
        else if (IsNear(value, -1.0))
        {
            writer.Write((byte)FloatType.MinusOne);
        }
        else if (TryConvertToScaledInteger(value, out var scaled))
        {
            writer.Write((byte)FloatType.ScaledInteger);
            writer.Write(scaled);
        }
        else
        {
            writer.Write((byte)FloatType.Double);
            writer.Write(value);
        }
    }

    /// <summary>Determines whether a number can be stored as an integer in millionths, which holds numbers of six decimals between plus and minus 2048.</summary>
    /// <param name="value">The number.</param>
    /// <param name="scaled">Receives the integer, or zero when the number cannot be stored that way.</param>
    /// <returns>Whether the number can be stored as a scaled integer.</returns>
    internal static bool TryConvertToScaledInteger(double value, out int scaled)
    {
        scaled = 0;
        var scaledValue = value * ScaleFactor;
        var scaledInteger = Math.Floor(scaledValue);

        // The negated comparisons also reject NaN.
        if (!(scaledInteger <= int.MaxValue) || !(scaledInteger >= int.MinValue))
        {
            return false;
        }

        if ((scaledValue - scaledInteger) > double.Epsilon)
        {
            return false;
        }

        scaled = (int)scaledValue;
        return true;
    }

    /// <summary>Writes the text of a collection of integers.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="text">The text, as the integer collection converter parses it.</param>
    /// <returns>Always true.</returns>
    internal static bool WriteInt32Collection(BinaryWriter writer, string text)
    {
        var ints = Int32Collection.Parse(text);
        var count = ints.Count;
        var type = ChooseStorage(ints);
        writer.Write((byte)type);
        writer.Write(count);
        if (type == IntegerCollectionType.Consecutive)
        {
            writer.Write(ints[0]);
            return true;
        }

        for (var index = 0; index < count; index++)
        {
            WriteInteger(writer, type, ints[index]);
        }

        return true;
    }

    /// <summary>Writes the text of a collection of points.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="text">The text, as the point collection converter parses it.</param>
    /// <returns>Always true.</returns>
    internal static bool WritePointCollection(BinaryWriter writer, string text)
    {
        var points = PointCollection.Parse(text);
        writer.Write((uint)points.Count);
        for (var index = 0; index < points.Count; index++)
        {
            var point = points[index];
            WriteDouble(writer, point.X);
            WriteDouble(writer, point.Y);
        }

        return true;
    }

    /// <summary>Writes the text of a collection of three-dimensional points.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="text">The text, as the converter of the collection parses it.</param>
    /// <returns>Always true.</returns>
    internal static bool WritePoint3DCollection(BinaryWriter writer, string text)
    {
        var points = Point3DCollection.Parse(text);
        writer.Write((uint)points.Count);
        for (var index = 0; index < points.Count; index++)
        {
            var point = points[index];
            WriteDouble(writer, point.X);
            WriteDouble(writer, point.Y);
            WriteDouble(writer, point.Z);
        }

        return true;
    }

    /// <summary>Writes the text of a collection of three-dimensional vectors.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="text">The text, as the converter of the collection parses it.</param>
    /// <returns>Always true.</returns>
    internal static bool WriteVector3DCollection(BinaryWriter writer, string text)
    {
        var vectors = Vector3DCollection.Parse(text);
        writer.Write((uint)vectors.Count);
        for (var index = 0; index < vectors.Count; index++)
        {
            var vector = vectors[index];
            WriteDouble(writer, vector.X);
            WriteDouble(writer, vector.Y);
            WriteDouble(writer, vector.Z);
        }

        return true;
    }

    /// <summary>Writes the text of a boolean as a byte.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="text">The text, which the boolean converter parses: "True" or "False" without regard to case.</param>
    /// <returns>Always true.</returns>
    /// <exception cref="FormatException">The text is not a boolean.</exception>
    internal static bool WriteBoolean(BinaryWriter writer, string text)
    {
        writer.Write(bool.Parse(text) ? (byte)1 : (byte)0);
        return true;
    }

    /// <summary>Writes the text of a value of an enumeration as the unsigned integer that the members add up to.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="enumType">The enumeration type.</param>
    /// <param name="text">The member names, separated by commas without regard to case.</param>
    /// <returns>Whether every name is a member of the enumeration, otherwise nothing is written.</returns>
    internal static bool WriteEnum(BinaryWriter writer, Type enumType, string text)
    {
        uint total = 0;
        var remaining = text.AsSpan();
        while (true)
        {
            var comma = remaining.IndexOf(',');
            var name = (comma < 0 ? remaining : remaining[..comma]).Trim();
            if (name.IsEmpty || (!char.IsLetter(name[0]) && name[0] != '_') || !Enum.TryParse(enumType, name, true, out var member))
            {
                return false;
            }

            total += Convert.ToUInt32(member, CultureInfo.InvariantCulture);
            if (comma < 0)
            {
                break;
            }

            remaining = remaining[(comma + 1)..];
        }

        writer.Write(total);
        return true;
    }

    /// <summary>Determines whether a number is exactly another one, which is when no number lies between them.</summary>
    /// <param name="value">The number.</param>
    /// <param name="target">The other number.</param>
    /// <returns>Whether the numbers are the same.</returns>
    private static bool IsNear(double value, double target) => Math.Abs(value - target) < double.Epsilon;

    /// <summary>Chooses the storage of a collection of integers the way WPF's serializer does.</summary>
    /// <param name="ints">The integers.</param>
    /// <returns>The storage.</returns>
    private static IntegerCollectionType ChooseStorage(Int32Collection ints)
    {
        var max = 0;
        var consecutive = true;
        var allPositive = true;

        // Like WPF, the loop starts at the second integer, so the first one takes no part in the choice of the storage.
        for (var index = 1; index < ints.Count; index++)
        {
            var current = ints[index];
            consecutive &= ints[index - 1] + 1 == current;
            allPositive &= current >= 0;
            max = Math.Max(max, current);
        }

        if (consecutive)
        {
            return IntegerCollectionType.Consecutive;
        }

        if (!allPositive || max > ushort.MaxValue)
        {
            return IntegerCollectionType.Integer;
        }

        return max <= MaximumByte ? IntegerCollectionType.Byte : IntegerCollectionType.UShort;
    }

    /// <summary>Writes one integer of a collection in the width of the storage.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="type">The storage.</param>
    /// <param name="value">The integer.</param>
    private static void WriteInteger(BinaryWriter writer, IntegerCollectionType type, int value)
    {
        if (type == IntegerCollectionType.Byte)
        {
            writer.Write(unchecked((byte)value));
        }
        else if (type == IntegerCollectionType.UShort)
        {
            writer.Write(unchecked((ushort)value));
        }
        else
        {
            writer.Write(value);
        }
    }
}
