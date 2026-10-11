// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/DrawingAttributeSerializer.cs.
using System.Buffers.Binary;
using System.Windows.Media;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Writes the drawing attributes of strokes.</summary>
internal static partial class DrawingAttributeSerializer
{
    /// <summary>The value that rounds a number to the nearest whole number when it is added before the number is truncated.</summary>
    private const float HalfUnit = 0.5F;

    /// <summary>The number of bytes of a stored fraction, which follow the algorithm byte.</summary>
    private const uint FractionSize = 2;

    /// <summary>The number of bytes that the raster operation takes.</summary>
    private const int RasterOperationSize = 4;

    /// <summary>Writes the drawing attributes.</summary>
    /// <param name="da">The drawing attributes.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <param name="compressionAlgorithm">The algorithm byte for the compression of the data, which is zero.</param>
    /// <returns>The number of bytes that were written.</returns>
    internal static uint EncodeAsISF(DrawingAttributes da, Stream stream, GuidList guidList, byte compressionAlgorithm)
    {
        uint written = PersistDrawingFlags(da, stream, guidList);
        written += PersistColorAndTransparency(da, stream, guidList);
        written += PersistRasterOperation(da, stream, guidList);
        written += PersistWidthHeight(da, stream, guidList);
        written += PersistStylusTip(da, stream, guidList);
        return written + ExtendedPropertySerializer.EncodeAsISF(da.GetPersistedProperties(), stream, guidList, compressionAlgorithm, true);
    }

    /// <summary>Writes the drawing flags, which the first version of the format expects even when they have their default value, and the curve fitting error.</summary>
    /// <param name="da">The drawing attributes.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <returns>The number of bytes that were written.</returns>
    private static uint PersistDrawingFlags(DrawingAttributes da, Stream stream, GuidList guidList)
    {
        var written = SerializationHelper.Encode(stream, guidList.FindTag(KnownIds.DrawingFlags, true));
        written += SerializationHelper.Encode(stream, (uint)(int)da.DrawingFlags);
        if (da.HasFittingError)
        {
            written += SerializationHelper.Encode(stream, guidList.FindTag(KnownIds.CurveFittingError, true));
            written += SerializationHelper.Encode(stream, (uint)da.FittingError);
        }

        return written;
    }

    /// <summary>Writes the color unless it is black, and the transparency when the color is not opaque.</summary>
    /// <param name="da">The drawing attributes.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <returns>The number of bytes that were written.</returns>
    private static uint PersistColorAndTransparency(DrawingAttributes da, Stream stream, GuidList guidList)
    {
        uint written = 0;
        var color = da.Color;
        if (color != Colors.Black)
        {
            var colorValue = color.R + ((uint)color.G << IsfNative.BitsPerByte) + ((uint)color.B << IsfNative.BitsPerShort);
            written += SerializationHelper.Encode(stream, guidList.FindTag(KnownIds.Color, true));
            written += SerializationHelper.Encode(stream, colorValue);
        }

        if (color.A != Opaque)
        {
            var transparency = IsfMath.AbsNoThrow(color.A - Opaque);
            written += SerializationHelper.Encode(stream, guidList.FindTag(KnownIds.Transparency, true));
            written += SerializationHelper.Encode(stream, Convert.ToUInt32(transparency));
        }

        return written;
    }

    /// <summary>Writes a raster operation that is not the default of the first version of the format.</summary>
    /// <param name="da">The drawing attributes.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <returns>The number of bytes that were written.</returns>
    private static uint PersistRasterOperation(DrawingAttributes da, Stream stream, GuidList guidList)
    {
        if (da.RasterOperation == RasterOperationDefaultV1)
        {
            return 0;
        }

        var size = GuidList.GetDataSizeIfKnownGuid(KnownIds.RasterOperation);
        if (size != RasterOperationSize)
        {
            throw new InvalidOperationException(IsfMessages.OperationFailed);
        }

        var written = SerializationHelper.Encode(stream, guidList.FindTag(KnownIds.RasterOperation, true));
        Span<byte> data = stackalloc byte[RasterOperationSize];
        BinaryPrimitives.WriteUInt32LittleEndian(data, da.RasterOperation);
        stream.Write(data);
        return written + size;
    }

    /// <summary>Writes the pen tip, and the stylus tip of the drawing attributes when it is not an ellipse.</summary>
    /// <param name="da">The drawing attributes.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <returns>The number of bytes that were written.</returns>
    private static uint PersistStylusTip(DrawingAttributes da, Stream stream, GuidList guidList)
    {
        if (da.StylusTip == StylusTip.Ellipse)
        {
            return 0;
        }

        var written = SerializationHelper.Encode(stream, guidList.FindTag(KnownIds.PenTip, true));
        written += SerializationHelper.Encode(stream, PenTipRectangle);
        using var local = new MemoryStream();
        var type = SerializationHelper.ConvertToIsfType(typeof(int), true);
        ExtendedPropertySerializer.EncodeAttribute(KnownIds.StylusTip, (int)da.StylusTip, type, local);
        return written + ExtendedPropertySerializer.EncodeAsISF(KnownIds.StylusTip, local.ToArray(), stream, guidList, 0, true);
    }

    /// <summary>Writes the width and height that differ from the values that the first version of the format assumes.</summary>
    /// <param name="da">The drawing attributes.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <returns>The number of bytes that were written.</returns>
    private static uint PersistWidthHeight(DrawingAttributes da, Stream stream, GuidList guidList)
    {
        var written = PersistSize(da, stream, guidList, KnownIds.StylusWidth, da.Width, V1PenWidthWhenWidthIsMissing);
        return written + PersistSize(da, stream, guidList, KnownIds.StylusHeight, da.Height, V1PenHeightWhenHeightIsMissing);
    }

    /// <summary>Writes a width or a height in HIMETRIC units, with its fraction when it has one.</summary>
    /// <param name="da">The drawing attributes.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="avalonSize">The size in device independent units.</param>
    /// <param name="sizeWhenMissing">The size that the reader assumes when none is stored.</param>
    /// <returns>The number of bytes that were written.</returns>
    private static uint PersistSize(DrawingAttributes da, Stream stream, GuidList guidList, Guid guid, double avalonSize, double sizeWhenMissing)
    {
        var size = avalonSize * StrokeCollectionSerializer.AvalonToHimetricMultiplier;
        var skipPersisting = IsfMath.AreClose(size, sizeWhenMissing)
            || (IsfMath.AreClose(da.Width, da.Height) && da.StylusTip == StylusTip.Ellipse && guid == KnownIds.StylusHeight && da.HeightChangedForCompatabity);
        if (skipPersisting)
        {
            return 0;
        }

        var integral = (uint)(size + HalfUnit);
        var written = SerializationHelper.Encode(stream, guidList.FindTag(guid, true));
        written += SerializationHelper.Encode(stream, integral);
        var fraction = size > integral
            ? (short)((DrawingAttributes.StylusPrecision * (size - integral)) + HalfUnit)
            : (short)((DrawingAttributes.StylusPrecision * (size - integral)) - HalfUnit);
        if (fraction == 0)
        {
            return written;
        }

        written += SerializationHelper.Encode(stream, IsfTag.Mantissa);
        written += SerializationHelper.Encode(stream, FractionSize);
        Span<byte> data = stackalloc byte[(int)FractionSize + 1];
        data[0] = AlgoModule.NoCompression;
        BinaryPrimitives.WriteInt16LittleEndian(data[1..], fraction);
        stream.Write(data);
        return written + FractionSize + 1;
    }
}

#nullable restore annotations
