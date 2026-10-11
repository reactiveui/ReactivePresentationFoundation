// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/InkSerializer.cs.
using System.Buffers.Binary;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Writes a stroke collection to the Ink Serialized Format.</summary>
internal sealed partial class StrokeCollectionSerializer
{
    /// <summary>The number of bytes per stroke that the buffer of the writer starts with.</summary>
    private const int BytesPerStrokeEstimate = 125;

    /// <summary>The number of bytes per point that the buffer of a stroke starts with.</summary>
    private const int BytesPerPointEstimate = 5;

    /// <summary>The number of times that a value with double precision is larger than a value with single precision.</summary>
    private const uint DoublePrecisionFactor = 2;

    /// <summary>The rounding offset of a rotation angle.</summary>
    private const float RoundingOffset = 0.5F;

    /// <summary>Writes the identifiers of the strokes, unless they are the numbers from one up.</summary>
    /// <param name="strokes">The strokes.</param>
    /// <param name="strm">The stream to write to.</param>
    /// <param name="forceSave">Whether the identifiers are written even when they are the numbers from one up.</param>
    /// <returns>The number of bytes that were written.</returns>
    internal static uint SaveStrokeIds(StrokeCollection strokes, Stream strm, bool forceSave)
    {
        if (strokes.Count == 0)
        {
            return 0;
        }

        var strokeIds = new int[strokes.Count];
        for (var index = 0; index < strokeIds.Length; index++)
        {
            strokeIds[index] = index + 1;
        }

        if (!forceSave && IsDefaultSequence(strokeIds))
        {
            return 0;
        }

        var written = SerializationHelper.Encode(strm, IsfTag.StrokeIds);
        var data = Compressor.CompressPacketData(strokeIds, AlgoModule.DefaultCompression);
        written += SerializationHelper.Encode(strm, (uint)(data.Length + SerializationHelper.VarSize((uint)strokes.Count)));
        written += SerializationHelper.Encode(strm, (uint)strokes.Count);
        strm.Write(data, 0, data.Length);
        return written + (uint)data.Length;
    }

    /// <summary>Writes the collection.</summary>
    /// <param name="outputStream">The stream to write to.</param>
    internal void EncodeISF(Stream outputStream)
    {
        _strokeLookupTable = [with(_coreStrokes.Count)];
        _strokeDescriptorTable = [with(_coreStrokes.Count)];
        _drawingAttributesTable = [];
        _metricTable = [];
        _transformTable = [];
        var algorithm = GetCompressionAlgorithm();
        foreach (var stroke in _coreStrokes)
        {
            stroke.StylusPoints.ToISFReadyArrays(out var isfReadyData, out var shouldStorePressure);
            _strokeLookupTable.Add(stroke, new(algorithm, isfReadyData, shouldStorePressure));
        }

        using var localStream = new MemoryStream(Math.Max(1, _coreStrokes.Count * BytesPerStrokeEstimate));
        var guidList = BuildGuidList();
        WriteInkSpaceRectangle(localStream);
        WritePersistenceFormat(localStream);
        _ = guidList.Save(localStream);
        BuildTables(guidList);
        _ = SerializeDrawingAttrsTable(localStream, guidList);
        _ = SerializePacketDescrTable(localStream);
        _ = SerializeMetricTable(localStream);
        _ = SerializeTransformTable(localStream);
        if (_coreStrokes.ExtendedProperties.Count > 0)
        {
            _ = ExtendedPropertySerializer.EncodeAsISF(_coreStrokes.ExtendedProperties, localStream, guidList, algorithm, true);
        }

        _ = SaveStrokeIds(_coreStrokes, localStream, false);
        StoreStrokeData(localStream, guidList);
        _ = SerializationHelper.Encode(outputStream, 0);
        _ = SerializationHelper.Encode(outputStream, (uint)localStream.Length);
        outputStream.Write(localStream.GetBuffer(), 0, (int)localStream.Length);
    }

    /// <summary>Reports whether identifiers are the numbers from one up.</summary>
    /// <param name="strokeIds">The identifiers.</param>
    /// <returns>Whether every identifier is one more than its position.</returns>
    private static bool IsDefaultSequence(int[] strokeIds)
    {
        for (var index = 0; index < strokeIds.Length; index++)
        {
            if (strokeIds[index] != index + 1)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Writes a table index when it differs from the index that the previous stroke used.</summary>
    /// <param name="localStream">The stream to write to.</param>
    /// <param name="tag">The tag of the index.</param>
    /// <param name="index">The index of the stroke.</param>
    /// <param name="current">The index of the previous stroke, which receives the index of the stroke.</param>
    private static void WriteIndexIfChanged(Stream localStream, uint tag, uint index, ref uint current)
    {
        if (current == index)
        {
            return;
        }

        _ = SerializationHelper.Encode(localStream, tag);
        _ = SerializationHelper.Encode(localStream, index);
        current = index;
    }

    /// <summary>Collects the GUIDs of one stroke.</summary>
    /// <param name="stroke">The stroke.</param>
    /// <param name="guidList">The GUID table that receives the GUIDs.</param>
    private static void BuildStrokeGuidList(Stroke stroke, GuidList guidList)
    {
        var guids = ExtendedPropertySerializer.GetUnknownGuids(stroke.DrawingAttributes.GetPersistedProperties(), out var count);
        for (var index = 0; index < count; index++)
        {
            _ = guidList.Add(guids[index]);
        }

        foreach (var descriptionGuid in stroke.StylusPoints.Description.GetStylusPointPropertyIds())
        {
            _ = guidList.Add(descriptionGuid);
        }

        for (var index = 0; index < stroke.ExtendedProperties.Count; index++)
        {
            _ = guidList.Add(stroke.ExtendedProperties.IdAt(index));
        }
    }

    /// <summary>Writes one stroke descriptor, preceded by its size.</summary>
    /// <param name="strm">The stream to write to.</param>
    /// <param name="strd">The descriptor.</param>
    /// <returns>The number of bytes that were written.</returns>
    private static uint EncodeStrokeDescriptor(Stream strm, StrokeDescriptor strd)
    {
        var written = SerializationHelper.Encode(strm, strd.Size);
        foreach (var tag in strd.Template)
        {
            written += SerializationHelper.Encode(strm, tag);
        }

        return written;
    }

    /// <summary>Writes one transform.</summary>
    /// <param name="strm">The stream to write to.</param>
    /// <param name="xform">The transform.</param>
    /// <param name="useDoubles">Whether the values are written with double precision.</param>
    /// <returns>The number of bytes that were written.</returns>
    private static uint EncodeTransformDescriptor(Stream strm, TransformDescriptor xform, bool useDoubles)
    {
        var written = SerializationHelper.Encode(strm, xform.Tag);
        if (xform.Tag == IsfTag.TransformRotate)
        {
            return written + SerializationHelper.Encode(strm, (uint)(xform.Transform[0] + RoundingOffset));
        }

        Span<byte> value = stackalloc byte[(int)IsfNative.SizeOfDouble];
        for (var index = 0; index < xform.Size; index++)
        {
            if (useDoubles)
            {
                BinaryPrimitives.WriteDoubleLittleEndian(value, xform.Transform[index]);
                strm.Write(value);
                written += IsfNative.SizeOfDouble;
            }
            else
            {
                BinaryPrimitives.WriteSingleLittleEndian(value, (float)xform.Transform[index]);
                strm.Write(value[..(int)IsfNative.SizeOfFloat]);
                written += IsfNative.SizeOfFloat;
            }
        }

        return written;
    }

    /// <summary>Writes the ink space rectangle, when there is one.</summary>
    /// <param name="localStream">The stream to write to.</param>
    private void WriteInkSpaceRectangle(Stream localStream)
    {
        if (_inkSpaceRectangle == default)
        {
            return;
        }

        _ = SerializationHelper.Encode(localStream, IsfTag.InkSpaceRectangle);
        _ = SerializationHelper.SignEncode(localStream, (int)_inkSpaceRectangle.Left);
        _ = SerializationHelper.SignEncode(localStream, (int)_inkSpaceRectangle.Top);
        _ = SerializationHelper.SignEncode(localStream, (int)_inkSpaceRectangle.Right);
        _ = SerializationHelper.SignEncode(localStream, (int)_inkSpaceRectangle.Bottom);
    }

    /// <summary>Writes the persistence format, unless it is the Ink Serialized Format.</summary>
    /// <param name="localStream">The stream to write to.</param>
    private void WritePersistenceFormat(Stream localStream)
    {
        if (CurrentPersistenceFormat == PersistenceFormat.InkSerializedFormat)
        {
            return;
        }

        _ = SerializationHelper.Encode(localStream, IsfTag.PersistenceFormat);
        _ = SerializationHelper.Encode(localStream, SerializationHelper.VarSize((uint)CurrentPersistenceFormat));
        _ = SerializationHelper.Encode(localStream, (uint)CurrentPersistenceFormat);
    }

    /// <summary>Gets the algorithm byte that the compression mode asks for.</summary>
    /// <returns>The algorithm byte.</returns>
    private byte GetCompressionAlgorithm() =>
        CurrentCompressionMode == CompressionMode.Compressed ? AlgoModule.DefaultCompression : AlgoModule.NoCompression;

    /// <summary>Writes the strokes, each preceded by the table indices that changed.</summary>
    /// <param name="localStream">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    private void StoreStrokeData(MemoryStream localStream, GuidList guidList)
    {
        uint drawingAttributesIndex = 0;
        uint strokeDescriptorIndex = 0;
        uint metricIndex = 0;
        uint transformIndex = 0;
        foreach (var stroke in _coreStrokes)
        {
            var entry = _strokeLookupTable[stroke];
            WriteIndexIfChanged(localStream, IsfTag.DrawingAttributesTableIndex, entry.DrawingAttributesTableIndex, ref drawingAttributesIndex);
            WriteIndexIfChanged(localStream, IsfTag.StrokeDescriptorTableIndex, entry.StrokeDescriptorTableIndex, ref strokeDescriptorIndex);
            WriteIndexIfChanged(localStream, IsfTag.MetricTableIndex, entry.MetricDescriptorTableIndex, ref metricIndex);
            WriteIndexIfChanged(localStream, IsfTag.TransformTableIndex, entry.TransformTableIndex, ref transformIndex);
            using var strokeStream = new MemoryStream(stroke.StylusPoints.Count * BytesPerPointEstimate);
            var strokeSize = StrokeSerializer.EncodeStroke(stroke, strokeStream, GetCompressionAlgorithm(), guidList, entry);
            if (strokeSize != strokeStream.Length)
            {
                throw new InvalidOperationException(IsfMessages.OperationFailed);
            }

            _ = SerializationHelper.Encode(localStream, IsfTag.Stroke);
            _ = SerializationHelper.Encode(localStream, strokeSize);
            localStream.Write(strokeStream.GetBuffer(), 0, (int)strokeSize);
        }
    }

    /// <summary>Collects the GUIDs that the stream needs in its GUID table.</summary>
    /// <returns>The GUID table.</returns>
    private GuidList BuildGuidList()
    {
        var guidList = new GuidList();
        var attributes = _coreStrokes.ExtendedProperties;
        for (var index = 0; index < attributes.Count; index++)
        {
            _ = guidList.Add(attributes.IdAt(index));
        }

        foreach (var stroke in _coreStrokes)
        {
            BuildStrokeGuidList(stroke, guidList);
        }

        return guidList;
    }

    /// <summary>Writes the table of stroke descriptors.</summary>
    /// <param name="strm">The stream to write to.</param>
    /// <returns>The number of bytes that were written.</returns>
    private uint SerializePacketDescrTable(Stream strm)
    {
        if (_strokeDescriptorTable.Count == 0)
        {
            return 0;
        }

        if (_strokeDescriptorTable.Count == 1)
        {
            return _strokeDescriptorTable[0].Template.Count == 0
                ? 0
                : SerializationHelper.Encode(strm, IsfTag.StrokeDescriptorBlock) + EncodeStrokeDescriptor(strm, _strokeDescriptorTable[0]);
        }

        uint total = 0;
        foreach (var descriptor in _strokeDescriptorTable)
        {
            total += SerializationHelper.VarSize(descriptor.Size) + descriptor.Size;
        }

        var written = SerializationHelper.Encode(strm, IsfTag.StrokeDescriptorTable);
        written += SerializationHelper.Encode(strm, total);
        foreach (var descriptor in _strokeDescriptorTable)
        {
            written += EncodeStrokeDescriptor(strm, descriptor);
        }

        return written;
    }

    /// <summary>Writes the table of metric blocks, unless it only holds the default metrics.</summary>
    /// <param name="strm">The stream to write to.</param>
    /// <returns>The number of bytes that were written.</returns>
    private uint SerializeMetricTable(Stream strm)
    {
        if (_metricTable.Count == 0)
        {
            return 0;
        }

        uint size = 0;
        foreach (var block in _metricTable)
        {
            size += block.Size;
        }

        if (size == 1)
        {
            return 0;
        }

        uint written;
        if (_metricTable.Count == 1)
        {
            written = SerializationHelper.Encode(strm, IsfTag.MetricBlock);
        }
        else
        {
            written = SerializationHelper.Encode(strm, IsfTag.MetricTable);
            written += SerializationHelper.Encode(strm, size);
        }

        foreach (var block in _metricTable)
        {
            written += block.Pack(strm);
        }

        return written;
    }

    /// <summary>Writes the tables of transforms, once with single precision and once with double precision.</summary>
    /// <param name="strm">The stream to write to.</param>
    /// <returns>The number of bytes that were written.</returns>
    private uint SerializeTransformTable(Stream strm)
    {
        if (_transformTable.Count == 1 && _transformTable[0].Size == 0)
        {
            return 0;
        }

        uint floatTotal = 0;
        uint doubleTotal = 0;
        foreach (var transform in _transformTable)
        {
            var local = SerializationHelper.VarSize(transform.Tag);
            floatTotal += local;
            doubleTotal += local;
            if (transform.Tag == IsfTag.TransformRotate)
            {
                local = SerializationHelper.VarSize((uint)(transform.Transform[0] + RoundingOffset));
                floatTotal += local;
                doubleTotal += local;
            }
            else
            {
                local = transform.Size * IsfNative.SizeOfFloat;
                floatTotal += local;
                doubleTotal += local * DoublePrecisionFactor;
            }
        }

        uint written = 0;
        if (_transformTable.Count == 1)
        {
            written = EncodeTransformDescriptor(strm, _transformTable[0], false);
        }
        else
        {
            written += SerializationHelper.Encode(strm, IsfTag.TransformTable);
            written += SerializationHelper.Encode(strm, floatTotal);
            foreach (var transform in _transformTable)
            {
                written += EncodeTransformDescriptor(strm, transform, false);
            }
        }

        written += SerializationHelper.Encode(strm, IsfTag.ExtendedTransformTable);
        written += SerializationHelper.Encode(strm, doubleTotal);
        foreach (var transform in _transformTable)
        {
            written += EncodeTransformDescriptor(strm, transform, true);
        }

        return written;
    }

    /// <summary>Writes the table of drawing attributes.</summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    /// <returns>The number of bytes that were written.</returns>
    private uint SerializeDrawingAttrsTable(MemoryStream stream, GuidList guidList)
    {
        var blocks = new MemoryStream[_drawingAttributesTable.Count];
        var sizes = new uint[blocks.Length];
        uint headerSize = 0;
        for (var index = 0; index < blocks.Length; index++)
        {
            blocks[index] = new();
            sizes[index] = DrawingAttributeSerializer.EncodeAsISF(_drawingAttributesTable[index], blocks[index], guidList, 0);
            headerSize += SerializationHelper.VarSize(sizes[index]) + sizes[index];
        }

        uint written;
        if (blocks.Length == 1)
        {
            written = SerializationHelper.Encode(stream, IsfTag.DrawingAttributesBlock);
            written += SerializationHelper.Encode(stream, sizes[0]);
            stream.Write(blocks[0].GetBuffer(), 0, (int)sizes[0]);
            blocks[0].Dispose();
            return written + sizes[0];
        }

        written = SerializationHelper.Encode(stream, IsfTag.DrawingAttributesTable);
        written += SerializationHelper.Encode(stream, headerSize);
        for (var index = 0; index < blocks.Length; index++)
        {
            written += SerializationHelper.Encode(stream, sizes[index]);
            stream.Write(blocks[index].GetBuffer(), 0, (int)sizes[index]);
            written += sizes[index];
            blocks[index].Dispose();
        }

        return written;
    }

    /// <summary>Works out the tables and the table indices of every stroke.</summary>
    /// <param name="guidList">The GUID table that supplies the tags.</param>
    private void BuildTables(GuidList guidList)
    {
        _transformTable.Clear();
        _strokeDescriptorTable.Clear();
        _metricTable.Clear();
        _drawingAttributesTable.Clear();
        foreach (var stroke in _coreStrokes)
        {
            var entry = _strokeLookupTable[stroke];
            StrokeSerializer.BuildStrokeDescriptor(stroke, guidList, entry, out var descriptor, out var metricBlock);
            entry.StrokeDescriptorTableIndex = FindOrAddDescriptor(descriptor);
            entry.MetricDescriptorTableIndex = FindOrAddMetricBlock(metricBlock);
            entry.TransformTableIndex = FindOrAddTransform(IdentityTransformDescriptor);
            entry.DrawingAttributesTableIndex = FindOrAddDrawingAttributes(stroke.DrawingAttributes);
        }
    }

    /// <summary>Finds a stroke descriptor in the table, or adds it.</summary>
    /// <param name="descriptor">The descriptor.</param>
    /// <returns>The index of the descriptor in the table.</returns>
    private uint FindOrAddDescriptor(StrokeDescriptor descriptor)
    {
        for (var index = 0; index < _strokeDescriptorTable.Count; index++)
        {
            if (descriptor.IsEqual(_strokeDescriptorTable[index]))
            {
                return (uint)index;
            }
        }

        _strokeDescriptorTable.Add(descriptor);
        return (uint)_strokeDescriptorTable.Count - 1;
    }

    /// <summary>Finds a metric block in the table, or adds it, or replaces a block that this one holds all entries of.</summary>
    /// <param name="metricBlock">The block.</param>
    /// <returns>The index of the block in the table.</returns>
    private uint FindOrAddMetricBlock(MetricBlock metricBlock)
    {
        for (var index = 0; index < _metricTable.Count; index++)
        {
            if (!_metricTable[index].CompareMetricBlock(metricBlock, out var type))
            {
                continue;
            }

            if (type == SetType.SuperSet)
            {
                _metricTable[index] = metricBlock;
            }

            return (uint)index;
        }

        _metricTable.Add(metricBlock);
        return (uint)_metricTable.Count - 1;
    }

    /// <summary>Finds a transform in the table, or adds it.</summary>
    /// <param name="transform">The transform.</param>
    /// <returns>The index of the transform in the table.</returns>
    private uint FindOrAddTransform(TransformDescriptor transform)
    {
        for (var index = 0; index < _transformTable.Count; index++)
        {
            if (transform.Compare(_transformTable[index]))
            {
                return (uint)index;
            }
        }

        _transformTable.Add(transform);
        return (uint)_transformTable.Count - 1;
    }

    /// <summary>Finds drawing attributes in the table, or adds them.</summary>
    /// <param name="attributes">The drawing attributes.</param>
    /// <returns>The index of the drawing attributes in the table.</returns>
    private uint FindOrAddDrawingAttributes(DrawingAttributes attributes)
    {
        for (var index = 0; index < _drawingAttributesTable.Count; index++)
        {
            if (attributes.Equals(_drawingAttributesTable[index]))
            {
                return (uint)index;
            }
        }

        _drawingAttributesTable.Add(attributes);
        return (uint)_drawingAttributesTable.Count - 1;
    }
}

#nullable restore annotations
