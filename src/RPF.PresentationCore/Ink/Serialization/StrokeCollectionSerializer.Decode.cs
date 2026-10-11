// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/InkSerializer.cs.
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Reads a stroke collection from the Ink Serialized Format.</summary>
internal sealed partial class StrokeCollectionSerializer
{
    /// <summary>The name of the parameter that holds the stream, which the exceptions report.</summary>
    private const string StreamParameter = "stream";

    /// <summary>The value that no table index can have, which marks a table index that was not used yet.</summary>
    private const uint NoIndex = 0xFFFF_FFFF;

    /// <summary>The length of the header of a base 64 text stream.</summary>
    private const int Base64HeaderLength = 7;

    /// <summary>The length of the header of a GIF image that tells it is one.</summary>
    private const int GifHeaderLength = 3;

    /// <summary>Gets the header of a base 64 text stream.</summary>
    private static ReadOnlySpan<byte> Base64HeaderBytes => "base64:"u8;

    /// <summary>Gets the tags of the blocks that start with a size.</summary>
    private static ReadOnlySpan<uint> SizedBlockTags =>
    [
        IsfTag.GuidTable,
        IsfTag.DrawingAttributesTable,
        IsfTag.DrawingAttributesBlock,
        IsfTag.StrokeDescriptorTable,
        IsfTag.StrokeDescriptorBlock,
        IsfTag.MetricTable,
        IsfTag.MetricBlock,
        IsfTag.TransformTable,
        IsfTag.ExtendedTransformTable,
        IsfTag.Stroke,
        IsfTag.CompressionHeader,
        IsfTag.PersistenceFormat,
        IsfTag.HimetricSize,
        IsfTag.StrokeIds,
    ];

    /// <summary>Gets the tags of the transforms that are stored on their own.</summary>
    private static ReadOnlySpan<uint> TransformTags =>
    [
        IsfTag.Transform,
        IsfTag.TransformIsotropicScale,
        IsfTag.TransformAnisotropicScale,
        IsfTag.TransformRotate,
        IsfTag.TransformTranslate,
        IsfTag.TransformScaleAndTranslate,
    ];

    /// <summary>Reads the number of strokes and their identifiers, which are not kept.</summary>
    /// <param name="isfStream">The stream to read from.</param>
    /// <param name="blockSize">The number of bytes of the block.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal static uint LoadStrokeIds(Stream isfStream, uint blockSize)
    {
        if (blockSize == 0)
        {
            return 0;
        }

        var total = blockSize;
        var count = SerializationHelper.Decode(isfStream, out var idCount);
        if (count > total)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, nameof(isfStream));
        }

        total -= count;
        if (idCount == 0)
        {
            return blockSize - total;
        }

        var input = new byte[total];
        if (ReliableRead(isfStream, input, total) != total)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, nameof(isfStream));
        }

        return blockSize;
    }

    /// <summary>Reads the strokes of a stream, which may hold the format as text or in a GIF image.</summary>
    /// <param name="inkData">The stream to read from.</param>
    internal void DecodeISF(Stream inkData)
    {
        try
        {
            var isBase64 = inkData.Length >= Base64HeaderLength && IsBase64Data(inkData);
            var isGif = !isBase64 && inkData.Length >= GifHeaderLength && IsGifData(inkData);
            if (isBase64)
            {
                DecodeBase64(inkData);
            }
            else
            {
                DecodeRawISF(isGif ? GifCommentReader.GetComment(inkData) : inkData);
            }
        }
        catch (Exception ex) when (IsFailureOfInvalidData(ex))
        {
            throw new ArgumentException(IsfMessages.OperationFailed, StreamParameter);
        }
    }

    /// <summary>Reports whether an exception stands for data that cannot be read.</summary>
    /// <param name="ex">The exception.</param>
    /// <returns>Whether the exception is one that bad data causes.</returns>
    private static bool IsFailureOfInvalidData(Exception ex) =>
        ex is ArgumentException or InvalidOperationException or IndexOutOfRangeException or NullReferenceException or EndOfStreamException or OverflowException;

    /// <summary>Reports whether a stream starts with the header of a GIF image.</summary>
    /// <param name="inkdata">The stream to look at, whose position is kept.</param>
    /// <returns>Whether the stream starts with the GIF header.</returns>
    private static bool IsGifData(Stream inkdata)
    {
        var currentPosition = inkdata.Position;
        try
        {
            return (byte)inkdata.ReadByte() == 'G' && (byte)inkdata.ReadByte() == 'I' && (byte)inkdata.ReadByte() == 'F';
        }
        finally
        {
            inkdata.Position = currentPosition;
        }
    }

    /// <summary>Reports whether a stream starts with the header of a base 64 text stream.</summary>
    /// <param name="data">The stream to look at, whose position is kept.</param>
    /// <returns>Whether the stream starts with the base 64 header.</returns>
    private static bool IsBase64Data(Stream data)
    {
        var currentPosition = data.Position;
        try
        {
            if (data.Length < Base64HeaderBytes.Length)
            {
                return false;
            }

            for (var index = 0; index < Base64HeaderBytes.Length; index++)
            {
                if ((byte)data.ReadByte() != Base64HeaderBytes[index])
                {
                    return false;
                }
            }

            return true;
        }
        finally
        {
            data.Position = currentPosition;
        }
    }

    /// <summary>Reports whether a tag marks a block that fills one of the tables.</summary>
    /// <param name="tag">The tag.</param>
    /// <returns>Whether the block is a table or a single entry of a table.</returns>
    private static bool IsTableTag(uint tag) =>
        tag is IsfTag.GuidTable or IsfTag.DrawingAttributesTable or IsfTag.DrawingAttributesBlock or IsfTag.StrokeDescriptorTable
            or IsfTag.StrokeDescriptorBlock or IsfTag.MetricTable or IsfTag.MetricBlock or IsfTag.TransformTable or IsfTag.ExtendedTransformTable;

    /// <summary>Moves past a block that holds nothing that the reader needs.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="size">The number of bytes of the block.</param>
    /// <returns>The number of bytes that were skipped.</returns>
    private static uint SkipBlock(Stream inputStream, uint size)
    {
        _ = inputStream.Seek(size, SeekOrigin.Current);
        return size;
    }

    /// <summary>Reads a stream that holds the format as base 64 text after a header.</summary>
    /// <param name="inkData">The stream to read from.</param>
    private void DecodeBase64(Stream inkData)
    {
        inkData.Position = Base64HeaderBytes.Length;
        var chars = new List<char>((int)inkData.Length);
        for (var next = inkData.ReadByte(); next != -1; next = inkData.ReadByte())
        {
            chars.Add((char)(byte)next);
        }

        if (chars[chars.Count - 1] == 0)
        {
            chars.RemoveAt(chars.Count - 1);
        }

        var text = chars.ToArray();
        var isfData = Convert.FromBase64CharArray(text, 0, text.Length);
        var memory = new MemoryStream(isfData);
        DecodeRawISF(IsGifData(memory) ? GifCommentReader.GetComment(memory) : memory);
    }

    /// <summary>Reads the format itself.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    private void DecodeRawISF(Stream inputStream)
    {
        var context = new DecodeContext();
        _strokeDescriptorTable = [];
        _drawingAttributesTable = [];
        _transformTable = [];
        _metricTable = [];
        if (_coreStrokes.Count != 0 || _coreStrokes.ExtendedProperties.Count != 0)
        {
            throw new InvalidOperationException(IsfMessages.OperationFailed);
        }

        _ = SerializationHelper.Decode(inputStream, out var firstTag);
        if (firstTag != 0)
        {
            throw new ArgumentException(IsfMessages.InvalidStream);
        }

        _ = SerializationHelper.Decode(inputStream, out var size);
        context.Remaining = size;
        while (context.Remaining != 0)
        {
            DecodeTag(inputStream, context);
        }
    }

    /// <summary>Reads one block of the stream.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="context">The state of the reader.</param>
    private void DecodeTag(Stream inputStream, DecodeContext context)
    {
        var count = SerializationHelper.Decode(inputStream, out var tag);
        if (context.Remaining < count)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        context.Remaining -= count;
        uint decoded;
        if (SizedBlockTags.Contains(tag))
        {
            decoded = DecodeSizedBlock(inputStream, tag, context);
        }
        else if (TransformTags.Contains(tag))
        {
            decoded = DecodeTransformBlock(inputStream, tag, context.Remaining, false, out var transform);
            context.TransformDecoded = true;
            _transformTable.Clear();
            _transformTable.Add(transform);
        }
        else
        {
            decoded = DecodeOtherTag(inputStream, tag, context);
        }

        if (decoded > context.Remaining)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        context.Remaining -= decoded;
    }

    /// <summary>Reads a block that starts with its size.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="tag">The tag of the block.</param>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The number of bytes that the block takes after its size field.</returns>
    private uint DecodeSizedBlock(Stream inputStream, uint tag, DecodeContext context)
    {
        var count = SerializationHelper.Decode(inputStream, out var size);
        if (context.Remaining < (ulong)count + size)
        {
            throw new ArgumentException(IsfMessages.OperationFailed, nameof(inputStream));
        }

        context.Remaining -= count;
        var decoded = IsTableTag(tag)
            ? DecodeTableBlock(inputStream, tag, size, context)
            : DecodeDataBlock(inputStream, tag, size, context);
        if (decoded != size)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        return size;
    }

    /// <summary>Reads a block that fills a table.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="tag">The tag of the block.</param>
    /// <param name="size">The number of bytes of the block.</param>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeTableBlock(Stream inputStream, uint tag, uint size, DecodeContext context) => tag switch
    {
        IsfTag.GuidTable => context.GuidList.Load(inputStream, size),
        IsfTag.DrawingAttributesTable => LoadDrawAttrsTable(inputStream, context, size),
        IsfTag.DrawingAttributesBlock => LoadDrawAttrsBlock(inputStream, context, size),
        IsfTag.StrokeDescriptorTable => DecodeStrokeDescriptorTable(inputStream, context, size),
        IsfTag.StrokeDescriptorBlock => DecodeStrokeDescriptorBlock(inputStream, context, size),
        IsfTag.MetricTable => DecodeMetricTable(inputStream, context, size),
        IsfTag.MetricBlock => DecodeSingleMetricBlock(inputStream, context, size),
        IsfTag.TransformTable => DecodeFirstTransformTable(inputStream, context, size),
        _ => DecodeExtendedTransformTable(inputStream, size, context),
    };

    /// <summary>Reads the table of transforms, which is followed by the same transforms with double precision.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="context">The state of the reader.</param>
    /// <param name="size">The number of bytes of the block.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeFirstTransformTable(Stream inputStream, DecodeContext context, uint size)
    {
        var read = DecodeTransformTable(inputStream, size, false);
        context.TransformDecoded = true;
        return read;
    }

    /// <summary>Reads the table of transforms with double precision.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="size">The number of bytes of the block.</param>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeExtendedTransformTable(Stream inputStream, uint size, DecodeContext context)
    {
        if (!context.TransformDecoded)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        return DecodeTransformTable(inputStream, size, true);
    }

    /// <summary>Reads a block that holds data other than a table.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="tag">The tag of the block.</param>
    /// <param name="size">The number of bytes of the block.</param>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeDataBlock(Stream inputStream, uint tag, uint size, DecodeContext context) => tag switch
    {
        IsfTag.PersistenceFormat => DecodePersistenceFormat(inputStream),
        IsfTag.HimetricSize => DecodeHimetricSize(inputStream, context),
        IsfTag.CompressionHeader => SkipBlock(inputStream, size),
        IsfTag.StrokeIds => LoadStrokeIds(inputStream, size),
        _ => DecodeStrokeBlock(inputStream, size, context),
    };

    /// <summary>Reads the persistence format.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodePersistenceFormat(Stream inputStream)
    {
        var count = SerializationHelper.Decode(inputStream, out var format);
        if (format == 0)
        {
            CurrentPersistenceFormat = PersistenceFormat.InkSerializedFormat;
        }
        else if (format == 1)
        {
            CurrentPersistenceFormat = PersistenceFormat.Gif;
        }

        return count;
    }

    /// <summary>Reads the size of the image of a fortified stream.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeHimetricSize(Stream inputStream, DecodeContext context)
    {
        var count = SerializationHelper.SignDecode(inputStream, out var width);
        if (count > context.Remaining)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        _himetricSize.X = width;
        count += SerializationHelper.SignDecode(inputStream, out var height);
        _himetricSize.Y = height;
        return count;
    }

    /// <summary>Reads a block that is not one of the blocks that start with a size, or is a property.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="tag">The tag of the block.</param>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The number of bytes that the block takes.</returns>
    private uint DecodeOtherTag(Stream inputStream, uint tag, DecodeContext context)
    {
        if (context.TrySetIndex(inputStream, tag, out var count))
        {
            return count;
        }

        return tag == IsfTag.InkSpaceRectangle
            ? DecodeInkSpaceRectangle(inputStream, context.Remaining)
            : DecodeCustomOrUnknownTag(inputStream, tag, context);
    }

    /// <summary>Reads a property of the whole collection, or skips a block that this reader does not know.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="tag">The tag of the block.</param>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The number of bytes that the block takes.</returns>
    private uint DecodeCustomOrUnknownTag(Stream inputStream, uint tag, DecodeContext context)
    {
        if (tag >= KnownIdCache.CustomGuidBaseIndex || (tag >= IsfTag.MaximumPossibleKnownTags && tag < IsfTag.MaximumPossibleKnownTags + KnownIdCache.OriginalISFIdTable.Length))
        {
            var guid = context.GuidList.FindGuid(tag);
            if (guid == Guid.Empty)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, "inkdata");
            }

            var decoded = ExtendedPropertySerializer.DecodeAsISF(inputStream, context.Remaining, context.GuidList, tag, ref guid, out var data);
            if (decoded > context.Remaining)
            {
                throw new ArgumentException(IsfMessages.OperationFailed, "inkdata");
            }

            _ = _coreStrokes.ExtendedProperties.Set(guid, data);
            return decoded;
        }

        var count = SerializationHelper.Decode(inputStream, out var skipped);
        if (context.Remaining < (ulong)count + skipped)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        _ = inputStream.Seek(skipped, SeekOrigin.Current);
        return count + skipped;
    }

    /// <summary>Reads one stroke and adds it to the collection.</summary>
    /// <param name="inputStream">The stream to read from.</param>
    /// <param name="size">The number of bytes of the stroke.</param>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The number of bytes that were read.</returns>
    private uint DecodeStrokeBlock(Stream inputStream, uint size, DecodeContext context)
    {
        var strokeDescriptor = SelectStrokeDescriptor(context);
        UpdateTransform(context);
        var metricBlock = SelectMetricBlock(context);
        var activeDrawingAttributes = SelectDrawingAttributes(context);
        if (context.OldMetricDescriptorTableIndex != context.MetricDescriptorTableIndex || context.OldStrokeDescriptorTableIndex != context.StrokeDescriptorTableIndex)
        {
            context.StylusPointDescription = BuildStylusPointDescription(strokeDescriptor, metricBlock, context.GuidList);
            context.OldStrokeDescriptorTableIndex = context.StrokeDescriptorTableIndex;
            context.OldMetricDescriptorTableIndex = context.MetricDescriptorTableIndex;
        }

        var readContext = new StrokeReadContext(context.GuidList, strokeDescriptor, context.StylusPointDescription, context.TabletToInkTransform);
        var decoded = StrokeSerializer.DecodeStroke(inputStream, size, readContext, activeDrawingAttributes, out var stroke);
        _coreStrokes.AddWithoutEvent(stroke);
        return decoded;
    }

    /// <summary>Gets the descriptor that the following strokes use.</summary>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The descriptor, or null when the stream has no descriptors.</returns>
    private StrokeDescriptor SelectStrokeDescriptor(DecodeContext context)
    {
        if (!context.StrokeDescriptorBlockDecoded)
        {
            return null;
        }

        if (_strokeDescriptorTable.Count <= context.StrokeDescriptorTableIndex)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        return _strokeDescriptorTable[(int)context.StrokeDescriptorTableIndex];
    }

    /// <summary>Works out the transform from the units of the stream to device independent units, when the transform index changed.</summary>
    /// <param name="context">The state of the reader.</param>
    private void UpdateTransform(DecodeContext context)
    {
        if (context.OldTransformTableIndex == context.TransformTableIndex)
        {
            return;
        }

        if (context.TransformDecoded)
        {
            if (_transformTable.Count <= context.TransformTableIndex)
            {
                throw new ArgumentException(IsfMessages.OperationFailed);
            }

            context.TabletToInkTransform = LoadTransform(_transformTable[(int)context.TransformTableIndex]);
        }

        context.OldTransformTableIndex = context.TransformTableIndex;
        var transform = context.TabletToInkTransform;
        transform.Scale(HimetricToAvalonMultiplier, HimetricToAvalonMultiplier);
        context.TabletToInkTransform = transform;
    }

    /// <summary>Gets the metric block that the following strokes use.</summary>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The metric block, or null when the stream has no metric blocks.</returns>
    private MetricBlock SelectMetricBlock(DecodeContext context)
    {
        if (!context.MetricBlockDecoded)
        {
            return null;
        }

        if (_metricTable.Count <= context.MetricDescriptorTableIndex)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        return _metricTable[(int)context.MetricDescriptorTableIndex];
    }

    /// <summary>Gets a copy of the drawing attributes that the following strokes use.</summary>
    /// <param name="context">The state of the reader.</param>
    /// <returns>The copy, so that no two strokes share their attributes.</returns>
    private DrawingAttributes SelectDrawingAttributes(DecodeContext context)
    {
        if (!context.DrawingAttributesBlockDecoded)
        {
            return new();
        }

        if (_drawingAttributesTable.Count <= context.DrawingAttributesTableIndex)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        return _drawingAttributesTable[(int)context.DrawingAttributesTableIndex].Clone();
    }

    /// <summary>Holds the state of the reader while it works through the blocks of a stream.</summary>
    private sealed class DecodeContext
    {
        /// <summary>Gets or sets the index of the stroke descriptor that the following strokes use.</summary>
        internal uint StrokeDescriptorTableIndex { get; set; }

        /// <summary>Gets or sets the index of the stroke descriptor that the description of the points was made for.</summary>
        internal uint OldStrokeDescriptorTableIndex { get; set; } = NoIndex;

        /// <summary>Gets or sets the index of the drawing attributes that the following strokes use.</summary>
        internal uint DrawingAttributesTableIndex { get; set; }

        /// <summary>Gets or sets the index of the metric block that the following strokes use.</summary>
        internal uint MetricDescriptorTableIndex { get; set; }

        /// <summary>Gets or sets the index of the metric block that the description of the points was made for.</summary>
        internal uint OldMetricDescriptorTableIndex { get; set; } = NoIndex;

        /// <summary>Gets or sets the index of the transform that the following strokes use.</summary>
        internal uint TransformTableIndex { get; set; }

        /// <summary>Gets or sets the index of the transform that the current transform was made for.</summary>
        internal uint OldTransformTableIndex { get; set; } = NoIndex;

        /// <summary>Gets or sets the number of bytes of the stream that are left.</summary>
        internal uint Remaining { get; set; }

        /// <summary>Gets or sets a value indicating whether the stream holds stroke descriptors.</summary>
        internal bool StrokeDescriptorBlockDecoded { get; set; }

        /// <summary>Gets or sets a value indicating whether the stream holds drawing attributes.</summary>
        internal bool DrawingAttributesBlockDecoded { get; set; }

        /// <summary>Gets or sets a value indicating whether the stream holds metric blocks.</summary>
        internal bool MetricBlockDecoded { get; set; }

        /// <summary>Gets or sets a value indicating whether the stream holds transforms.</summary>
        internal bool TransformDecoded { get; set; }

        /// <summary>Gets the table that maps tags to identifiers.</summary>
        internal GuidList GuidList { get; } = new();

        /// <summary>Gets or sets the description of the points of the current strokes.</summary>
        internal StylusPointDescription StylusPointDescription { get; set; }

        /// <summary>Gets or sets the transform from the units of the stream to device independent units.</summary>
        internal Matrix TabletToInkTransform { get; set; } = Matrix.Identity;

        /// <summary>Reads the table index that a tag introduces, when the tag introduces one.</summary>
        /// <param name="inputStream">The stream to read from.</param>
        /// <param name="tag">The tag.</param>
        /// <param name="count">Receives the number of bytes that were read.</param>
        /// <returns>Whether the tag introduces a table index.</returns>
        internal bool TrySetIndex(Stream inputStream, uint tag, out uint count)
        {
            count = 0;
            if (tag is not (IsfTag.TransformTableIndex or IsfTag.MetricTableIndex or IsfTag.DrawingAttributesTableIndex or IsfTag.StrokeDescriptorTableIndex))
            {
                return false;
            }

            count = SerializationHelper.Decode(inputStream, out var index);
            if (tag == IsfTag.TransformTableIndex)
            {
                TransformTableIndex = index;
            }
            else if (tag == IsfTag.MetricTableIndex)
            {
                MetricDescriptorTableIndex = index;
            }
            else if (tag == IsfTag.DrawingAttributesTableIndex)
            {
                DrawingAttributesTableIndex = index;
            }
            else
            {
                StrokeDescriptorTableIndex = index;
            }

            return true;
        }
    }
}

#nullable restore annotations
