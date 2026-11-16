// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/StrokeSerializer.cs.
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Writes and reads the strokes of an ink stream.</summary>
internal static partial class StrokeSerializer
{
    /// <summary>The index of the pressure property in a stylus point description.</summary>
    private const int PressureIndex = StylusPointDescription.RequiredPressureIndex;

    /// <summary>Writes a stroke.</summary>
    /// <param name="stroke">The stroke to write.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="compressionAlgorithm">The algorithm byte for the compression of extended property data.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <param name="strokeLookupEntry">The values that were prepared for the stroke.</param>
    /// <returns>The number of bytes that were written.</returns>
    internal static uint EncodeStroke(Stroke stroke, Stream stream, byte compressionAlgorithm, GuidList guidList, StrokeLookupEntry strokeLookupEntry)
    {
        var written = SavePackets(stroke, stream, strokeLookupEntry);
        if (stroke.ExtendedProperties.Count > 0)
        {
            written += ExtendedPropertySerializer.EncodeAsISF(stroke.ExtendedProperties, stream, guidList, compressionAlgorithm, false);
        }

        return written;
    }

    /// <summary>Builds the descriptor and the metric block of a stroke.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <param name="strokeLookupEntry">The values that were prepared for the stroke.</param>
    /// <param name="strokeDescriptor">Receives the descriptor.</param>
    /// <param name="metricBlock">Receives the metric block.</param>
    internal static void BuildStrokeDescriptor(
        Stroke stroke,
        GuidList guidList,
        StrokeLookupEntry strokeLookupEntry,
        out StrokeDescriptor strokeDescriptor,
        out MetricBlock metricBlock)
    {
        metricBlock = new();
        strokeDescriptor = new();
        var description = stroke.StylusPoints.Description;
        _ = metricBlock.AddMetricEntry(description.GetPropertyInfo(StylusPointProperties.X), guidList.FindTag(KnownIds.X, true));
        _ = metricBlock.AddMetricEntry(description.GetPropertyInfo(StylusPointProperties.Y), guidList.FindTag(KnownIds.Y, true));
        var propertyInfos = description.GetStylusPointProperties();
        for (var index = PressureIndex; index < propertyInfos.Count; index++)
        {
            if (index == PressureIndex && !strokeLookupEntry.StorePressure)
            {
                continue;
            }

            if (propertyInfos[index].IsButton)
            {
                break;
            }

            var tag = guidList.FindTag(propertyInfos[index].Id, true);
            strokeDescriptor.Template.Add(tag);
            strokeDescriptor.Size += SerializationHelper.VarSize(tag);
            _ = metricBlock.AddMetricEntry(propertyInfos[index], tag);
        }

        if (stroke.ExtendedProperties.Count == 0)
        {
            return;
        }

        strokeDescriptor.Template.Add(IsfTag.StrokePropertyList);
        strokeDescriptor.Size += SerializationHelper.VarSize(IsfTag.StrokePropertyList);
        for (var index = 0; index < stroke.ExtendedProperties.Count; index++)
        {
            var tag = guidList.FindTag(stroke.ExtendedProperties.IdAt(index), false);
            strokeDescriptor.Template.Add(tag);
            strokeDescriptor.Size += SerializationHelper.VarSize(tag);
        }
    }

    /// <summary>Writes the packet data of a stroke: the number of points and the compressed values of every property.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="strokeLookupEntry">The values that were prepared for the stroke.</param>
    /// <returns>The number of bytes that were written.</returns>
    private static uint SavePackets(Stroke stroke, Stream stream, StrokeLookupEntry strokeLookupEntry)
    {
        var written = SerializationHelper.Encode(stream, (uint)stroke.StylusPoints.Count);
        var propertyInfos = stroke.StylusPoints.Description.GetStylusPointProperties();
        for (var index = 0; index < propertyInfos.Count; index++)
        {
            if (index == PressureIndex && !strokeLookupEntry.StorePressure)
            {
                continue;
            }

            if (propertyInfos[index].IsButton)
            {
                break;
            }

            written += SavePacketPropertyData(strokeLookupEntry.IsfReadyStrokeData[index], stream, strokeLookupEntry.CompressionData);
        }

        return written;
    }

    /// <summary>Writes the compressed values of one packet property.</summary>
    /// <param name="packetData">The values.</param>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="algorithm">The algorithm byte to compress with.</param>
    /// <returns>The number of bytes that were written.</returns>
    private static uint SavePacketPropertyData(int[] packetData, Stream stream, byte algorithm)
    {
        if (packetData.Length == 0)
        {
            return 0;
        }

        var data = Compressor.CompressPacketData(packetData, algorithm);
        stream.Write(data, 0, data.Length);
        return (uint)data.Length;
    }
}

#nullable restore annotations
