// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/StrokeSerializer.cs.
using System.Buffers.Binary;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Reads the strokes of an ink stream.</summary>
internal static partial class StrokeSerializer
{
    /// <summary>The number of values of a button count that follow a buttons tag.</summary>
    private const int ButtonCountItems = 1;

    /// <summary>The number of bits that a byte holds.</summary>
    private const int ByteBits = IsfNative.BitsPerByte;

    /// <summary>The number that is added to a number of bits to round it up to whole bytes.</summary>
    private const int RoundUpToBytes = ByteBits - 1;

    /// <summary>The number of bytes of an integer.</summary>
    private const int IntegerBytes = (int)IsfNative.SizeOfInt;

    /// <summary>Reads a stroke.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="size">The number of bytes of the stroke.</param>
    /// <param name="context">What the reader needs to know about the stroke.</param>
    /// <param name="drawingAttributes">The drawing attributes of the stroke.</param>
    /// <param name="stroke">Receives the stroke.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal static uint DecodeStroke(Stream stream, uint size, StrokeReadContext context, DrawingAttributes drawingAttributes, out Stroke stroke)
    {
        var count = DecodeIsfIntoStroke(stream, size, context, out var stylusPoints, out var extendedProperties);
        if (count != size)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        stroke = new(stylusPoints, drawingAttributes, extendedProperties);
        return count;
    }

    /// <summary>Takes a number of bytes from the bytes that are left.</summary>
    /// <param name="remaining">The number of bytes that are left.</param>
    /// <param name="count">The number of bytes that were read.</param>
    /// <returns>The number of bytes that are left after the bytes were read.</returns>
    private static uint Consume(uint remaining, uint count) =>
        count > remaining ? throw new ArgumentException(IsfMessages.OperationFailed) : remaining - count;

    /// <summary>Gets the column of a value in the values of a point, which follows the order of the description when pressure was moved.</summary>
    /// <param name="index">The position of the value in the stream.</param>
    /// <param name="originalPressureIndex">The position of the pressure in the stream, or minus one.</param>
    /// <returns>The column.</returns>
    private static int ColumnOf(int index, int originalPressureIndex)
    {
        if (index <= 1 || originalPressureIndex == -1 || originalPressureIndex == PressureIndex)
        {
            return index;
        }

        if (index == originalPressureIndex)
        {
            return PressureIndex;
        }

        return index < originalPressureIndex ? index + 1 : index;
    }

    /// <summary>Reads the packet data and the extended properties of a stroke.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="totalBytes">The number of bytes of the stroke.</param>
    /// <param name="context">What the reader needs to know about the stroke.</param>
    /// <param name="stylusPoints">Receives the points, or null when the stroke has no packet data.</param>
    /// <param name="extendedProperties">Receives the extended properties, or null when there are none.</param>
    /// <returns>The number of bytes that were read.</returns>
    private static uint DecodeIsfIntoStroke(
        Stream stream,
        uint totalBytes,
        StrokeReadContext context,
        out StylusPointCollection stylusPoints,
        out ExtendedPropertyCollection extendedProperties)
    {
        stylusPoints = null;
        extendedProperties = null;
        if (totalBytes == 0)
        {
            return 0;
        }

        var decoded = LoadPackets(stream, totalBytes, context.StylusPointDescription, context.Transform, out stylusPoints);
        if (decoded > totalBytes)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        var remaining = totalBytes - decoded;
        if (remaining == 0)
        {
            return decoded;
        }

        if (context.StrokeDescriptor is null)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        ReadDescribedProperties(stream, context, ref remaining, ref extendedProperties);
        while (remaining != 0)
        {
            ReadTaggedProperty(stream, context.GuidList, ref remaining, ref extendedProperties);
        }

        return totalBytes;
    }

    /// <summary>Reads the extended properties that the stroke descriptor lists.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="context">What the reader needs to know about the stroke.</param>
    /// <param name="remaining">The number of bytes of the stroke that are left.</param>
    /// <param name="extendedProperties">The extended properties, which are created when the first one is read.</param>
    private static void ReadDescribedProperties(Stream stream, StrokeReadContext context, ref uint remaining, ref ExtendedPropertyCollection extendedProperties)
    {
        var template = context.StrokeDescriptor.Template;
        for (var index = 1; index < template.Count && remaining != 0; index++)
        {
            var tag = template[index - 1];
            if (tag == IsfTag.StrokePropertyList)
            {
                index = ReadPropertyList(stream, context, index, ref remaining, ref extendedProperties);
            }
            else if (tag == IsfTag.Buttons)
            {
                index += (int)template[index] + ButtonCountItems;
            }
        }
    }

    /// <summary>Reads the extended properties that follow the property list tag of the stroke descriptor.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="context">What the reader needs to know about the stroke.</param>
    /// <param name="start">The index of the first tag of the properties in the template.</param>
    /// <param name="remaining">The number of bytes of the stroke that are left.</param>
    /// <param name="extendedProperties">The extended properties, which are created when the first one is read.</param>
    /// <returns>The index of the template after the properties that were read.</returns>
    private static int ReadPropertyList(Stream stream, StrokeReadContext context, int start, ref uint remaining, ref ExtendedPropertyCollection extendedProperties)
    {
        var template = context.StrokeDescriptor.Template;
        var index = start;
        while (index < template.Count && remaining != 0)
        {
            var guid = context.GuidList.FindGuid(template[index]);
            if (guid == Guid.Empty)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            var decoded = ExtendedPropertySerializer.DecodeAsISF(stream, remaining, context.GuidList, template[index], ref guid, out var data);
            extendedProperties ??= new();
            _ = extendedProperties.Set(guid, data);
            remaining = Consume(remaining, decoded);
            index++;
        }

        return index;
    }

    /// <summary>Reads a property that is stored after the packet data, with its own tag.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="guidList">The GUID table that maps tags to identifiers.</param>
    /// <param name="remaining">The number of bytes of the stroke that are left.</param>
    /// <param name="extendedProperties">The extended properties, which are created when the first one is read.</param>
    private static void ReadTaggedProperty(Stream stream, GuidList guidList, ref uint remaining, ref ExtendedPropertyCollection extendedProperties)
    {
        var decoded = SerializationHelper.Decode(stream, out var tag);
        remaining = Consume(remaining, decoded);
        if (tag == IsfTag.PointProperty)
        {
            SkipPointProperties(stream, ref remaining);
            return;
        }

        var guid = guidList.FindGuid(tag);
        if (guid == Guid.Empty)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        decoded = ExtendedPropertySerializer.DecodeAsISF(stream, remaining, guidList, tag, ref guid, out var data);
        extendedProperties ??= new();
        _ = extendedProperties.Set(guid, data);
        remaining = Consume(remaining, decoded);
    }

    /// <summary>Reads past the properties of single points, which are not kept.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="remaining">The number of bytes of the stroke that are left.</param>
    private static void SkipPointProperties(Stream stream, ref uint remaining)
    {
        remaining = Consume(remaining, SerializationHelper.Decode(stream, out _));
        while (remaining != 0)
        {
            remaining = Consume(remaining, SerializationHelper.Decode(stream, out _));
            remaining = Consume(remaining, SerializationHelper.Decode(stream, out _));
            remaining = Consume(remaining, SerializationHelper.Decode(stream, out var propertySize));
            propertySize++;
            if (propertySize > remaining)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            var input = new byte[propertySize];
            if (StrokeCollectionSerializer.ReliableRead(stream, input, propertySize) != propertySize)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            _ = Compressor.DecompressPropertyData(input);
            remaining -= propertySize;
        }
    }

    /// <summary>Reads the packet data of a stroke.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="totalBytes">The number of bytes of the stroke.</param>
    /// <param name="stylusPointDescription">The description of the points of the stroke.</param>
    /// <param name="transform">The transform from the units of the stream to device independent units.</param>
    /// <param name="stylusPoints">Receives the points.</param>
    /// <returns>The number of bytes that were read.</returns>
    private static uint LoadPackets(Stream inputStream, uint totalBytes, StylusPointDescription stylusPointDescription, Matrix transform, out StylusPointCollection stylusPoints)
    {
        stylusPoints = null;
        var remaining = totalBytes;
        var count = SerializationHelper.Decode(inputStream, out var pointCount);
        remaining = Consume(remaining, count);
        if (remaining == 0)
        {
            return count;
        }

        if (pointCount > (ulong)remaining * ByteBits)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        var intsPerPoint = stylusPointDescription.GetInputArrayLengthPerPoint();
        var buttonCount = stylusPointDescription.ButtonCount;
        var valueIntsPerPoint = intsPerPoint - (buttonCount > 0 ? 1 : 0);
        var rawPointData = new int[pointCount * intsPerPoint];
        var inputBuffer = new byte[remaining];
        if (StrokeCollectionSerializer.ReliableRead(inputStream, inputBuffer, remaining) != remaining)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        ReadValues(inputBuffer, ref remaining, stylusPointDescription, (int)pointCount, valueIntsPerPoint, rawPointData);
        if (remaining != 0 && buttonCount > 0)
        {
            ReadButtons(inputBuffer, ref remaining, (int)pointCount, buttonCount, valueIntsPerPoint, rawPointData);
        }

        stylusPoints = new(stylusPointDescription, rawPointData, transform);
        if (remaining != 0)
        {
            _ = inputStream.Seek(0 - (long)remaining, SeekOrigin.Current);
        }

        return totalBytes - remaining;
    }

    /// <summary>Reads the compressed values of every packet property.</summary>
    /// <param name="inputBuffer">The bytes of the packet data, which are shifted as the values are read.</param>
    /// <param name="remaining">The number of bytes of the packet data that are left.</param>
    /// <param name="stylusPointDescription">The description of the points of the stroke.</param>
    /// <param name="pointCount">The number of points.</param>
    /// <param name="valueIntsPerPoint">The number of values per point that are not buttons.</param>
    /// <param name="rawPointData">Receives the values of all points.</param>
    private static void ReadValues(byte[] inputBuffer, ref uint remaining, StylusPointDescription stylusPointDescription, int pointCount, int valueIntsPerPoint, int[] rawPointData)
    {
        var intsPerPoint = stylusPointDescription.GetInputArrayLengthPerPoint();
        var packetDataSet = new int[pointCount];
        var originalPressureIndex = stylusPointDescription.OriginalPressureIndex;
        for (var index = 0; index < valueIntsPerPoint && remaining != 0; index++)
        {
            var bytesRead = remaining;
            Compressor.DecompressPacketData(inputBuffer, ref bytesRead, packetDataSet);
            if (bytesRead > remaining)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            var column = ColumnOf(index, originalPressureIndex);
            remaining -= bytesRead;
            for (int point = 0, offset = 0; point < pointCount; point++, offset += intsPerPoint)
            {
                rawPointData[offset + column] = packetDataSet[point];
            }

            Array.Copy(inputBuffer, (int)bytesRead, inputBuffer, 0, (int)remaining);
        }
    }

    /// <summary>Reads the bits that tell which buttons are down at each point.</summary>
    /// <param name="inputBuffer">The bytes of the packet data.</param>
    /// <param name="remaining">The number of bytes of the packet data that are left.</param>
    /// <param name="pointCount">The number of points.</param>
    /// <param name="buttonCount">The number of buttons.</param>
    /// <param name="valueIntsPerPoint">The number of values per point that are not buttons, which is the column of the buttons.</param>
    /// <param name="rawPointData">Receives the button values of all points.</param>
    private static void ReadButtons(byte[] inputBuffer, ref uint remaining, int pointCount, int buttonCount, int valueIntsPerPoint, int[] rawPointData)
    {
        var fullBytesPerPacket = buttonCount / ByteBits;
        var partialBitsPerPacket = buttonCount % ByteBits;
        var bytesToRead = (uint)(((buttonCount * pointCount) + RoundUpToBytes) / ByteBits);
        remaining = Consume(remaining, bytesToRead);
        var buttonData = new byte[pointCount * ((buttonCount + RoundUpToBytes) / ByteBits)];
        var bitReader = new BitStreamReader(inputBuffer, (uint)buttonCount * (uint)pointCount);
        var byteCounter = 0;
        while (!bitReader.EndOfStream)
        {
            for (var fullBytes = 0; fullBytes < fullBytesPerPacket; fullBytes++)
            {
                buttonData[byteCounter] = bitReader.ReadByte(ByteBits);
                byteCounter++;
            }

            if (partialBitsPerPacket > 0)
            {
                buttonData[byteCounter] = bitReader.ReadByte(partialBitsPerPacket);
                byteCounter++;
            }
        }

        if (byteCounter != buttonData.Length)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        FillButtonData(pointCount, buttonCount, valueIntsPerPoint, rawPointData, buttonData);
    }

    /// <summary>Copies the button bytes of every point into the button value of the point.</summary>
    /// <param name="pointCount">The number of points.</param>
    /// <param name="buttonCount">The number of buttons.</param>
    /// <param name="buttonIndex">The column of the button value in the values of a point.</param>
    /// <param name="packets">Receives the button values.</param>
    /// <param name="buttonData">The button bytes of all points.</param>
    private static void FillButtonData(int pointCount, int buttonCount, int buttonIndex, int[] packets, byte[] buttonData)
    {
        var intsPerPoint = buttonIndex + 1;
        var bytesPerPoint = (buttonCount + RoundUpToBytes) / ByteBits;
        var fullIntegers = bytesPerPoint / (int)IsfNative.SizeOfInt;
        var partialBytes = bytesPerPoint % (int)IsfNative.SizeOfInt;
        var column = buttonIndex;
        for (var integer = 0; integer < fullIntegers; integer++, column++)
        {
            var byteIndex = integer * (int)IsfNative.SizeOfInt;
            var packet = column;
            for (var point = 0; point < pointCount; point++, packet += intsPerPoint, byteIndex += bytesPerPoint)
            {
                packets[packet] = BinaryPrimitives.ReadInt32BigEndian(buttonData.AsSpan(byteIndex, IntegerBytes));
            }
        }

        if (partialBytes <= 0)
        {
            return;
        }

        var partialIndex = fullIntegers * (int)IsfNative.SizeOfInt;
        var partialPacket = column;
        for (var point = 0; point < pointCount; point++, partialPacket += intsPerPoint, partialIndex += bytesPerPoint)
        {
            uint buttons = buttonData[partialIndex];
            for (var part = 1; part < partialBytes; part++)
            {
                buttons = (buttons << ByteBits) | buttonData[partialIndex + part];
            }

            packets[partialPacket] = (int)buttons;
        }
    }
}

#nullable restore annotations
