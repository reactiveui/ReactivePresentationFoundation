// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/InkSerializer.cs.
using System.Buffers.Binary;
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Reads the tables of the Ink Serialized Format.</summary>
internal sealed partial class StrokeCollectionSerializer
{
    /// <summary>The name of the parameter that holds the stream of a table, which the exceptions report.</summary>
    private const string TableStreamParameter = "strm";

    /// <summary>The number of values of a transform that scales both axes equally or rotates.</summary>
    private const uint SingleValue = 1;

    /// <summary>The number of values of a transform that scales or translates.</summary>
    private const uint PairOfValues = 2;

    /// <summary>The number of values of a transform that scales and translates.</summary>
    private const uint FourValues = 4;

    /// <summary>The number of values of a general transform.</summary>
    private const uint SixValues = 6;

    /// <summary>The number of sides of the ink space rectangle.</summary>
    private const int RectangleSides = 4;

    /// <summary>The number that a rotation angle is divided by, to turn it into degrees.</summary>
    private const double RotationUnitsPerDegree = 100.0;

    /// <summary>The number of degrees in half a turn.</summary>
    private const double HalfTurnDegrees = 180.0;

    /// <summary>The size of the largest value of a transform.</summary>
    private const int LargestValueSize = (int)IsfNative.SizeOfDouble;

    /// <summary>Reads one stroke descriptor.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="blockSize">The number of bytes of the descriptor.</param>
    /// <param name="descr">Receives the descriptor.</param>
    /// <returns>The number of bytes that were read.</returns>
    private static uint DecodeStrokeDescriptor(Stream strm, uint blockSize, out StrokeDescriptor descr)
    {
        descr = new();
        if (blockSize == 0)
        {
            return 0;
        }

        var block = blockSize;
        while (block != 0)
        {
            block = TakeTag(strm, block, descr);
            var tag = descr.Template[descr.Template.Count - 1];
            if (tag == IsfTag.Buttons && block != 0)
            {
                block = TakeTag(strm, block, descr);
                for (var buttons = descr.Template[descr.Template.Count - 1]; block != 0 && buttons != 0; buttons--)
                {
                    block = TakeTag(strm, block, descr);
                }
            }
            else if (tag == IsfTag.StrokePropertyList && block != 0)
            {
                while (block != 0)
                {
                    block = TakeTag(strm, block, descr);
                }
            }
        }

        return blockSize;
    }

    /// <summary>Reads one number of a stroke descriptor and adds it to the template.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="block">The number of bytes of the descriptor that are left.</param>
    /// <param name="descr">The descriptor.</param>
    /// <returns>The number of bytes of the descriptor that are left after the number.</returns>
    private static uint TakeTag(Stream strm, uint block, StrokeDescriptor descr)
    {
        var count = SerializationHelper.Decode(strm, out var tag);
        if (count > block)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
        }

        descr.Template.Add(tag);
        return block - count;
    }

    /// <summary>Reads a metric block.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="blockSize">The number of bytes of the block.</param>
    /// <param name="block">Receives the block.</param>
    /// <returns>The number of bytes that were read.</returns>
    private static uint DecodeMetricBlock(Stream strm, uint blockSize, out MetricBlock block)
    {
        block = new();
        if (blockSize == 0)
        {
            return 0;
        }

        var total = blockSize;
        while (total != 0)
        {
            var count = SerializationHelper.Decode(strm, out var tag);
            total = Take(total, count);
            count = SerializationHelper.Decode(strm, out var size);
            if ((ulong)count + size > total)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
            }

            total -= count;
            var entry = new MetricEntry { Tag = tag };
            var data = new byte[size];
            var bytesRead = ReliableRead(strm, data, size);
            total -= bytesRead;
            if (bytesRead != size)
            {
                break;
            }

            entry.SetData(data);
            block.AddMetricEntry(entry);
        }

        if (total != 0)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
        }

        return blockSize;
    }

    /// <summary>Takes a number of bytes from the bytes that are left.</summary>
    /// <param name="remaining">The number of bytes that are left.</param>
    /// <param name="count">The number of bytes that were read.</param>
    /// <returns>The number of bytes that are left after the bytes were read.</returns>
    private static uint Take(uint remaining, uint count) =>
        count > remaining ? throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter) : remaining - count;

    /// <summary>Reads a transform.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="tag">The tag that tells the kind of the transform.</param>
    /// <param name="blockSize">The most bytes that the transform may take.</param>
    /// <param name="useDoubles">Whether the values are double precision.</param>
    /// <param name="xform">Receives the transform.</param>
    /// <returns>The number of bytes that were read.</returns>
    private static uint DecodeTransformBlock(Stream strm, uint tag, uint blockSize, bool useDoubles, out TransformDescriptor xform)
    {
        xform = new() { Tag = tag };
        if (blockSize == 0)
        {
            return 0;
        }

        if (tag == IsfTag.TransformRotate)
        {
            var read = SerializationHelper.Decode(strm, out var angle);
            if (read > blockSize)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
            }

            xform.Transform[0] = angle;
            xform.Size = SingleValue;
            return read;
        }

        xform.Size = tag switch
        {
            IsfTag.TransformIsotropicScale => SingleValue,
            IsfTag.TransformAnisotropicScale or IsfTag.TransformTranslate => PairOfValues,
            IsfTag.TransformScaleAndTranslate => FourValues,
            _ => SixValues,
        };
        var valueSize = (int)(useDoubles ? IsfNative.SizeOfDouble : IsfNative.SizeOfFloat);
        var bytesRead = xform.Size * (uint)valueSize;
        if (bytesRead > blockSize)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
        }

        Span<byte> buffer = stackalloc byte[LargestValueSize];
        var value = buffer[..valueSize];
        for (var index = 0; index < xform.Size; index++)
        {
            strm.ReadExactly(value);
            xform.Transform[index] = useDoubles ? BinaryPrimitives.ReadDoubleLittleEndian(value) : BinaryPrimitives.ReadSingleLittleEndian(value);
        }

        return bytesRead;
    }

    /// <summary>Turns a transform of the stream into a matrix.</summary>
    /// <param name="tdrd">The transform of the stream.</param>
    /// <returns>The matrix.</returns>
    private static Matrix LoadTransform(TransformDescriptor tdrd)
    {
        var values = tdrd.Transform;
        return tdrd.Tag switch
        {
            IsfTag.TransformIsotropicScale => new Matrix(values[0], 0, 0, values[0], 0, 0),
            IsfTag.TransformRotate => RotationMatrix(values[0]),
            IsfTag.TransformAnisotropicScale => new Matrix(values[0], 0, 0, values[1], 0, 0),
            IsfTag.TransformTranslate => new Matrix(0, 0, 0, 0, values[0], values[1]),
            IsfTag.TransformScaleAndTranslate => new Matrix(values[0], 0, 0, values[1], values[2], values[3]),
            _ => new Matrix(values[0], values[1], values[2], values[3], values[4], values[5]),
        };
    }

    /// <summary>Gets the matrix of a rotation, which is stored in hundredths of degrees.</summary>
    /// <param name="angleUnits">The angle in hundredths of degrees.</param>
    /// <returns>The matrix.</returns>
    private static Matrix RotationMatrix(double angleUnits)
    {
        var angle = angleUnits / RotationUnitsPerDegree * (Math.PI / HalfTurnDegrees);
        var cosine = Math.Cos(angle);
        var sine = Math.Sin(angle);
        var m10 = IsfMath.IsZero(sine) && IsfMath.AreClose(cosine, 1.0) ? 0.0 : -cosine;
        return new(cosine, sine, m10, cosine, 0, 0);
    }

    /// <summary>Builds the description of the points of a stroke from its descriptor and metric block.</summary>
    /// <param name="strd">The descriptor of the stroke, or null when the stroke only has X and Y.</param>
    /// <param name="block">The metric block of the stroke, or null.</param>
    /// <param name="guidList">The GUID table that maps tags to identifiers.</param>
    /// <returns>The description.</returns>
    private static StylusPointDescription BuildStylusPointDescription(StrokeDescriptor strd, MetricBlock block, GuidList guidList)
    {
        var tags = new List<uint>();
        var buttonGuids = strd is null ? null : ReadDescribedTags(strd, guidList, tags);
        var infos = new List<StylusPointPropertyInfo>
        {
            GetStylusPointPropertyInfo(KnownIds.X, KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.X, block),
            GetStylusPointPropertyInfo(KnownIds.Y, KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.Y, block),
            GetStylusPointPropertyInfo(KnownIds.NormalPressure, KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.NormalPressure, block),
        };
        var pressureIndex = AddPacketInfos(tags, guidList, block, infos);
        if (buttonGuids is not null)
        {
            foreach (var buttonGuid in buttonGuids)
            {
                infos.Add(new(new StylusPointProperty(buttonGuid, true)));
            }
        }

        return new(infos, pressureIndex);
    }

    /// <summary>Adds the metrics of the packet properties of a stroke, except for the pressure that the description already holds.</summary>
    /// <param name="tags">The tags of the packet properties.</param>
    /// <param name="guidList">The GUID table that maps tags to identifiers.</param>
    /// <param name="block">The metric block of the stroke, or null.</param>
    /// <param name="infos">Receives the metrics.</param>
    /// <returns>The position of the pressure in the stream, or minus one when the stream has no pressure.</returns>
    private static int AddPacketInfos(List<uint> tags, GuidList guidList, MetricBlock block, List<StylusPointPropertyInfo> infos)
    {
        var pressureIndex = -1;
        for (var index = 0; index < tags.Count; index++)
        {
            var guid = guidList.FindGuid(tags[index]);
            if (guid == Guid.Empty)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            if (pressureIndex == -1 && guid == StylusPointPropertyIds.NormalPressure)
            {
                pressureIndex = index + StylusPointDescription.RequiredPressureIndex;
                continue;
            }

            infos.Add(GetStylusPointPropertyInfo(guid, tags[index], block));
        }

        return pressureIndex;
    }

    /// <summary>Collects the tags of the packet properties of a stroke descriptor, and the identifiers of its buttons.</summary>
    /// <param name="strd">The descriptor.</param>
    /// <param name="guidList">The GUID table that maps tags to identifiers.</param>
    /// <param name="tags">Receives the tags of the packet properties.</param>
    /// <returns>The identifiers of the buttons, or null when the descriptor lists no buttons.</returns>
    private static Guid[] ReadDescribedTags(StrokeDescriptor strd, GuidList guidList, List<uint> tags)
    {
        Guid[] buttonGuids = null;
        var index = 0;
        while (index < strd.Template.Count)
        {
            var tag = strd.Template[index];
            if (tag == IsfTag.StrokePropertyList)
            {
                break;
            }

            if (tag == IsfTag.Buttons)
            {
                buttonGuids = ReadButtonGuids(strd, guidList, index + 1, out index);
                continue;
            }

            if (tag is IsfTag.NoX or IsfTag.NoY)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, nameof(strd));
            }

            tags.Add(tag);
            index++;
        }

        return buttonGuids;
    }

    /// <summary>Reads the identifiers of the buttons that follow a buttons tag in a stroke descriptor.</summary>
    /// <param name="strd">The descriptor.</param>
    /// <param name="guidList">The GUID table that maps tags to identifiers.</param>
    /// <param name="start">The index of the button count in the template.</param>
    /// <param name="next">Receives the index after the last button.</param>
    /// <returns>The identifiers of the buttons.</returns>
    private static Guid[] ReadButtonGuids(StrokeDescriptor strd, GuidList guidList, int start, out int next)
    {
        var buttonCount = strd.Template[start];
        if (buttonCount > strd.Template.Count)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, nameof(strd));
        }

        var buttonGuids = new Guid[buttonCount];
        next = start + 1;
        for (var button = 0; button < buttonGuids.Length; button++)
        {
            buttonGuids[button] = guidList.FindGuid(strd.Template[next]);
            if (buttonGuids[button] == Guid.Empty)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, nameof(strd));
            }

            next++;
        }

        return buttonGuids;
    }

    /// <summary>Gets the metrics of a stylus point property from a metric block.</summary>
    /// <param name="guid">The identifier of the property.</param>
    /// <param name="tag">The tag of the property.</param>
    /// <param name="block">The metric block, or null.</param>
    /// <returns>The metrics, with the defaults for what the block does not hold.</returns>
    private static StylusPointPropertyInfo GetStylusPointPropertyInfo(Guid guid, uint tag, MetricBlock block)
    {
        var minimum = int.MinValue;
        var maximum = int.MaxValue;
        var unit = StylusPointPropertyUnit.None;
        var resolution = 1.0F;
        foreach (var optional in MetricEntry.Optional)
        {
            if (optional.Tag != tag)
            {
                continue;
            }

            minimum = optional.PropertyMetrics.Minimum;
            maximum = optional.PropertyMetrics.Maximum;
            resolution = optional.PropertyMetrics.Resolution;
            unit = optional.PropertyMetrics.Unit;
            break;
        }

        var entry = block?.Entries.Find(candidate => candidate.Tag == tag);
        if (entry is not null)
        {
            ReadMetrics(entry, ref minimum, ref maximum, ref unit, ref resolution);
        }

        return new(new StylusPointProperty(guid, StylusPointPropertyIds.IsKnownButton(guid)), minimum, maximum, unit, resolution);
    }

    /// <summary>Reads the metrics that a metric entry holds, which may be only the first few of them.</summary>
    /// <param name="entry">The metric entry.</param>
    /// <param name="minimum">The minimum, which receives the stored one.</param>
    /// <param name="maximum">The maximum, which receives the stored one.</param>
    /// <param name="unit">The unit, which receives the stored one.</param>
    /// <param name="resolution">The resolution, which receives the stored one.</param>
    private static void ReadMetrics(MetricEntry entry, ref int minimum, ref int maximum, ref StylusPointPropertyUnit unit, ref float resolution)
    {
        using var strm = new MemoryStream(entry.Data);
        var read = SerializationHelper.SignDecode(strm, out var range);
        if (read >= entry.Size)
        {
            return;
        }

        minimum = range;
        read += SerializationHelper.SignDecode(strm, out range);
        if (read >= entry.Size)
        {
            return;
        }

        maximum = range;
        read += SerializationHelper.Decode(strm, out var unitValue);
        unit = (StylusPointPropertyUnit)unitValue;
        if (read >= entry.Size)
        {
            return;
        }

        Span<byte> single = stackalloc byte[(int)IsfNative.SizeOfFloat];
        strm.ReadExactly(single);
        resolution = BinaryPrimitives.ReadSingleLittleEndian(single);
    }

    /// <summary>Reads the table of the drawing attributes.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="context">The state of the reader.</param>
    /// <param name="blockSize">The number of bytes of the table.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint LoadDrawAttrsTable(Stream strm, DecodeContext context, uint blockSize)
    {
        context.DrawingAttributesBlockDecoded = true;
        _drawingAttributesTable.Clear();
        var total = blockSize;
        while (total != 0)
        {
            var count = SerializationHelper.Decode(strm, out var attributesSize);
            if (blockSize < count)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
            }

            total -= count;
            if (total < attributesSize)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
            }

            var attributes = new DrawingAttributes { DrawingFlags = 0 };
            _ = DrawingAttributeSerializer.DecodeAsISF(strm, context.GuidList, attributesSize, attributes);
            total -= attributesSize;
            _drawingAttributesTable.Add(attributes);
        }

        return blockSize;
    }

    /// <summary>Reads a single block of drawing attributes.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="context">The state of the reader.</param>
    /// <param name="blockSize">The number of bytes of the block.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint LoadDrawAttrsBlock(Stream strm, DecodeContext context, uint blockSize)
    {
        context.DrawingAttributesBlockDecoded = true;
        var attributes = new DrawingAttributes { DrawingFlags = DrawingFlags.Polyline };
        var read = DrawingAttributeSerializer.DecodeAsISF(strm, context.GuidList, blockSize, attributes);
        _drawingAttributesTable.Add(attributes);
        return read;
    }

    /// <summary>Reads a single stroke descriptor that fills the table.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="context">The state of the reader.</param>
    /// <param name="blockSize">The number of bytes of the descriptor.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeStrokeDescriptorBlock(Stream strm, DecodeContext context, uint blockSize)
    {
        context.StrokeDescriptorBlockDecoded = true;
        _strokeDescriptorTable.Clear();
        if (blockSize == 0)
        {
            return 0;
        }

        var read = DecodeStrokeDescriptor(strm, blockSize, out var descr);
        if (read != blockSize)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
        }

        _strokeDescriptorTable.Add(descr);
        return read;
    }

    /// <summary>Reads the table of stroke descriptors.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="context">The state of the reader.</param>
    /// <param name="tableSize">The number of bytes of the table.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeStrokeDescriptorTable(Stream strm, DecodeContext context, uint tableSize)
    {
        context.StrokeDescriptorBlockDecoded = true;
        _strokeDescriptorTable.Clear();
        if (tableSize == 0)
        {
            return 0;
        }

        var total = tableSize;
        while (total != 0)
        {
            var count = SerializationHelper.Decode(strm, out var blockSize);
            total = Take(total, count);
            if (blockSize > total)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
            }

            if (DecodeStrokeDescriptor(strm, blockSize, out var descr) != blockSize)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
            }

            total -= blockSize;
            _strokeDescriptorTable.Add(descr);
        }

        return tableSize;
    }

    /// <summary>Reads the table of metric blocks.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="context">The state of the reader.</param>
    /// <param name="tableSize">The number of bytes of the table.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeMetricTable(Stream strm, DecodeContext context, uint tableSize)
    {
        context.MetricBlockDecoded = true;
        _metricTable.Clear();
        if (tableSize == 0)
        {
            return 0;
        }

        var total = tableSize;
        while (total != 0)
        {
            var count = SerializationHelper.Decode(strm, out var blockSize);
            if ((ulong)count + blockSize > total)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
            }

            total -= count;
            if (DecodeMetricBlock(strm, blockSize, out var block) != blockSize)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
            }

            total -= blockSize;
            _metricTable.Add(block);
        }

        return tableSize;
    }

    /// <summary>Reads a single metric block that fills the table.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="context">The state of the reader.</param>
    /// <param name="blockSize">The number of bytes of the block.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeSingleMetricBlock(Stream strm, DecodeContext context, uint blockSize)
    {
        context.MetricBlockDecoded = true;
        var read = DecodeMetricBlock(strm, blockSize, out var block);
        _metricTable.Clear();
        _metricTable.Add(block);
        return read;
    }

    /// <summary>Reads the table of transforms.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="tableSize">The number of bytes of the table.</param>
    /// <param name="useDoubles">Whether the values are double precision, which replace the values that were read before.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeTransformTable(Stream strm, uint tableSize, bool useDoubles)
    {
        if (!useDoubles)
        {
            _transformTable.Clear();
        }

        if (tableSize == 0)
        {
            return 0;
        }

        var total = tableSize;
        for (var tableIndex = 0; total != 0; tableIndex++)
        {
            var count = SerializationHelper.Decode(strm, out var tag);
            total = Take(total, count);
            total -= DecodeTransformBlock(strm, tag, total, useDoubles, out var transform);
            if (useDoubles)
            {
                _transformTable[tableIndex] = transform;
            }
            else
            {
                _transformTable.Add(transform);
            }
        }

        return tableSize;
    }

    /// <summary>Reads the ink space rectangle, which is kept so that it can be written back.</summary>
    /// <param name="strm">The stream to read from.</param>
    /// <param name="remaining">The number of bytes that are left in the stream.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeInkSpaceRectangle(Stream strm, uint remaining)
    {
        uint total = 0;
        var sides = new int[RectangleSides];
        for (var index = 0; index < sides.Length; index++)
        {
            total += SerializationHelper.SignDecode(strm, out sides[index]);
            if (total > remaining)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, TableStreamParameter);
            }
        }

        _inkSpaceRectangle = new(sides[0], sides[1], 0, 0)
        {
            Width = sides[2] - sides[0],
            Height = sides[3] - sides[1],
        };
        return total;
    }
}

#nullable restore annotations
