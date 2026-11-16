// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/DrawingAttributeSerializer.cs.
using System.Windows.Media;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Reads the drawing attributes of strokes.</summary>
internal static partial class DrawingAttributeSerializer
{
    /// <summary>The mask of a byte.</summary>
    private const uint ByteMask = 0xFF;

    /// <summary>Reads a block of drawing attributes.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="guidList">The GUID table that maps tags to identifiers.</param>
    /// <param name="maximumStreamSize">The number of bytes of the block.</param>
    /// <param name="da">The drawing attributes that receive the values.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal static uint DecodeAsISF(Stream stream, GuidList guidList, uint maximumStreamSize, DrawingAttributes da)
    {
        var state = new DecodeState();
        var remaining = maximumStreamSize;
        while (remaining != 0)
        {
            var count = SerializationHelper.Decode(stream, out var tag);
            if (remaining < count)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            remaining -= count;
            var guid = guidList.FindGuid(tag);
            if (guid == Guid.Empty)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            var consumed = DecodeProperty(stream, guidList, tag, guid, remaining, da, state);
            if (consumed > remaining)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            remaining -= consumed;
        }

        ApplyV1Values(da, state);
        return maximumStreamSize;
    }

    /// <summary>Reads the value of one property of a block.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="guidList">The GUID table that maps tags to identifiers.</param>
    /// <param name="tag">The tag of the property.</param>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="remaining">The number of bytes that are left in the block.</param>
    /// <param name="da">The drawing attributes that receive the values.</param>
    /// <param name="state">The values of the first version of the format that are collected.</param>
    /// <returns>The number of bytes that were read.</returns>
    private static uint DecodeProperty(Stream stream, GuidList guidList, uint tag, Guid guid, uint remaining, DrawingAttributes da, DecodeState state)
    {
        uint value;
        if (guid == KnownIds.PenTip)
        {
            var count = SerializationHelper.Decode(stream, out value);
            if (value > PenTipRectangle)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            state.PenTip = value;
            return count;
        }

        if (guid == KnownIds.StylusHeight || guid == KnownIds.StylusWidth)
        {
            return DecodeSize(stream, guid, remaining, state);
        }

        if (guid == KnownIds.RasterOperation)
        {
            return DecodeRasterOperation(stream, state);
        }

        if (guid == KnownIds.StylusTipTransform)
        {
            return DecodeStylusTipTransform(stream, guidList, tag, guid, remaining, da);
        }

        if (IsNumberProperty(guid))
        {
            var read = SerializationHelper.Decode(stream, out value);
            ApplyNumber(guid, value, da, state);
            return read;
        }

        var cb = ExtendedPropertySerializer.DecodeAsISF(stream, remaining, guidList, tag, ref guid, out var data);
        da.SetDecodedPropertyData(guid, data);
        return cb;
    }

    /// <summary>Tells whether a property is stored as a single variable length number.</summary>
    /// <param name="guid">The identifier of the property.</param>
    /// <returns>Whether the value of the property is a number.</returns>
    private static bool IsNumberProperty(Guid guid) =>
        guid == KnownIds.PenStyle || guid == KnownIds.Transparency || guid == KnownIds.Color
        || guid == KnownIds.DrawingFlags || guid == KnownIds.CurveFittingError;

    /// <summary>Applies the number of a property that is stored as a number.</summary>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="value">The number.</param>
    /// <param name="da">The drawing attributes that receive the values.</param>
    /// <param name="state">The values of the first version of the format that are collected.</param>
    private static void ApplyNumber(Guid guid, uint value, DrawingAttributes da, DecodeState state)
    {
        if (guid == KnownIds.Transparency)
        {
            state.Transparency = (int)value;
        }
        else if (guid == KnownIds.Color)
        {
            da.Color = Color.FromRgb((byte)(value & ByteMask), (byte)((value >> IsfNative.BitsPerByte) & ByteMask), (byte)((value >> IsfNative.BitsPerShort) & ByteMask));
        }
        else if (guid == KnownIds.DrawingFlags)
        {
            da.DrawingFlags = (DrawingFlags)value;
        }
        else if (guid == KnownIds.CurveFittingError)
        {
            da.FittingError = (int)value;
        }
    }

    /// <summary>Reads the raster operation, which is stored as fixed size data.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="state">The values of the first version of the format that are collected.</param>
    /// <returns>The number of bytes that were read.</returns>
    private static uint DecodeRasterOperation(Stream stream, DecodeState state)
    {
        var size = GuidList.GetDataSizeIfKnownGuid(KnownIds.RasterOperation);
        if (size == 0)
        {
            throw new InvalidOperationException(IsfMessages.OperationFailed);
        }

        var data = new byte[size];
        stream.ReadExactly(data);
        state.RasterOperation = data[0];
        return size;
    }

    /// <summary>Reads the stylus tip transform, which is stored as the text form of a matrix.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="guidList">The GUID table that maps tags to identifiers.</param>
    /// <param name="tag">The tag of the property.</param>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="remaining">The number of bytes that are left in the block.</param>
    /// <param name="da">The drawing attributes that receive the transform.</param>
    /// <returns>The number of bytes that were read.</returns>
    private static uint DecodeStylusTipTransform(Stream stream, GuidList guidList, uint tag, Guid guid, uint remaining, DrawingAttributes da)
    {
        var count = ExtendedPropertySerializer.DecodeAsISF(stream, remaining, guidList, tag, ref guid, out var data);
        if (TryParseMatrix(data as string, out var matrix))
        {
            da.StylusTipTransform = matrix;
        }

        return count;
    }

    /// <summary>Parses the text form of a matrix.</summary>
    /// <param name="text">The text.</param>
    /// <param name="matrix">Receives the matrix.</param>
    /// <returns>Whether the text was a matrix.</returns>
    private static bool TryParseMatrix(string text, out Matrix matrix)
    {
        matrix = Matrix.Identity;
        if (text is null)
        {
            return false;
        }

        try
        {
            matrix = Matrix.Parse(text);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (OverflowException)
        {
            return false;
        }
    }

    /// <summary>Reads a width or a height, which may be followed by a fraction.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="remaining">The number of bytes that are left in the block.</param>
    /// <param name="state">The values of the first version of the format that are collected.</param>
    /// <returns>The number of bytes that were read.</returns>
    private static uint DecodeSize(Stream stream, Guid guid, uint remaining, DecodeState state)
    {
        var consumed = SerializationHelper.Decode(stream, out var integral);
        double size = integral;
        if (consumed > remaining)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        if (remaining != consumed)
        {
            var count = SerializationHelper.Decode(stream, out var nextTag);
            if (count > remaining - consumed)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            if (nextTag == IsfTag.Mantissa)
            {
                size += ReadFraction(stream, remaining - consumed - count, ref count);
                consumed += count;
            }
            else
            {
                _ = stream.Seek(-count, SeekOrigin.Current);
            }
        }

        if (guid == KnownIds.StylusWidth)
        {
            state.WidthIsSetInIsf = true;
            state.StylusWidth = size;
        }
        else
        {
            state.HeightIsSetInIsf = true;
            state.StylusHeight = size;
        }

        return consumed;
    }

    /// <summary>Reads the fraction of a width or a height.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="remaining">The number of bytes that are left in the block after the tag of the fraction.</param>
    /// <param name="count">The number of bytes read for the tag of the fraction, which receives the number of bytes read for the whole fraction.</param>
    /// <returns>The fraction.</returns>
    private static double ReadFraction(Stream stream, uint remaining, ref uint count)
    {
        var sizeBytes = SerializationHelper.Decode(stream, out var storedSize);
        if (sizeBytes > remaining)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        remaining -= sizeBytes;
        var inputSize = storedSize + 1;
        if (inputSize > remaining)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        var input = new byte[inputSize];
        if (stream.Read(input, 0, (int)inputSize) != inputSize)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        var output = Compressor.DecompressPropertyData(input);
        if (output.Length < sizeof(short))
        {
            throw new EndOfStreamException(IsfMessages.EndOfStream);
        }

        var fraction = System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(output);
        count += sizeBytes + inputSize;
        return fraction / DrawingAttributes.StylusPrecision;
    }

    /// <summary>Turns the values of the first version of the format into the attributes of the current version.</summary>
    /// <param name="da">The drawing attributes that receive the values.</param>
    /// <param name="state">The values that were collected.</param>
    private static void ApplyV1Values(DrawingAttributes da, DecodeState state)
    {
        da.StylusTip = state.PenTip == PenTipCircle ? StylusTip.Ellipse : StylusTipFromRectangle(da);
        if (da.StylusTip == StylusTip.Ellipse && state.WidthIsSetInIsf && !state.HeightIsSetInIsf)
        {
            state.StylusHeight = state.StylusWidth;
            da.HeightChangedForCompatabity = true;
        }

        var height = state.StylusHeight * StrokeCollectionSerializer.HimetricToAvalonMultiplier;
        var width = state.StylusWidth * StrokeCollectionSerializer.HimetricToAvalonMultiplier;
        da.Height = GetCappedHeightOrWidth(IsfMath.IsZero(height) ? DrawingAttributes.DefaultHeight : height);
        da.Width = GetCappedHeightOrWidth(IsfMath.IsZero(width) ? DrawingAttributes.DefaultWidth : width);
        da.RasterOperation = state.RasterOperation;
        if (state.RasterOperation == RasterOperationDefaultV1)
        {
            da.IsHighlighter = false;
        }
        else if (state.RasterOperation == RasterOperationMaskPen)
        {
            da.IsHighlighter = true;
        }

        if (state.Transparency <= TransparencyDefaultV1)
        {
            return;
        }

        var color = da.Color;
        color.A = Convert.ToByte(IsfMath.AbsNoThrow(state.Transparency - Opaque));
        da.Color = color;
    }

    /// <summary>Gets the stylus tip for a rectangle pen tip, which keeps a rectangle or diamond that was stored before.</summary>
    /// <param name="da">The drawing attributes that hold the stylus tip that was stored.</param>
    /// <returns>The stylus tip.</returns>
    private static StylusTip StylusTipFromRectangle(DrawingAttributes da) =>
        da.StylusTip == StylusTip.Ellipse ? StylusTip.Rectangle : da.StylusTip;

    /// <summary>Holds the values of the first version of the format while a block is read.</summary>
    private sealed class DecodeState
    {
        /// <summary>Gets or sets the pen tip.</summary>
        internal uint PenTip { get; set; } = PenTipCircle;

        /// <summary>Gets or sets the width in HIMETRIC units.</summary>
        internal double StylusWidth { get; set; } = V1PenWidthWhenWidthIsMissing;

        /// <summary>Gets or sets the height in HIMETRIC units.</summary>
        internal double StylusHeight { get; set; } = V1PenHeightWhenHeightIsMissing;

        /// <summary>Gets or sets the raster operation.</summary>
        internal uint RasterOperation { get; set; } = RasterOperationDefaultV1;

        /// <summary>Gets or sets the transparency.</summary>
        internal int Transparency { get; set; } = TransparencyDefaultV1;

        /// <summary>Gets or sets a value indicating whether the stream stored a width.</summary>
        internal bool WidthIsSetInIsf { get; set; }

        /// <summary>Gets or sets a value indicating whether the stream stored a height.</summary>
        internal bool HeightIsSetInIsf { get; set; }
    }
}

#nullable restore annotations
