// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/InkSerializer.cs.
namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Writes a stroke collection to the Ink Serialized Format and reads it back.</summary>
internal sealed partial class StrokeCollectionSerializer
{
    /// <summary>The factor that converts device independent units to HIMETRIC units.</summary>
    internal const double AvalonToHimetricMultiplier = 2540.0 / 96.0;

    /// <summary>The factor that converts HIMETRIC units to device independent units.</summary>
    internal const double HimetricToAvalonMultiplier = 96.0 / 2540.0;

    /// <summary>Stores the descriptor that the writer uses for the identity transform.</summary>
    internal static readonly TransformDescriptor IdentityTransformDescriptor = CreateIdentityTransformDescriptor();

    /// <summary>Stores the strokes that are written, or that receive the strokes that are read.</summary>
    private readonly StrokeCollection _coreStrokes;

    /// <summary>Stores the stroke descriptors of the stream.</summary>
    private List<StrokeDescriptor> _strokeDescriptorTable;

    /// <summary>Stores the transforms of the stream.</summary>
    private List<TransformDescriptor> _transformTable;

    /// <summary>Stores the drawing attributes of the stream.</summary>
    private List<DrawingAttributes> _drawingAttributesTable;

    /// <summary>Stores the metric blocks of the stream.</summary>
    private List<MetricBlock> _metricTable;

    /// <summary>Stores the size of the image of a fortified stream.</summary>
    private Vector _himetricSize;

    /// <summary>Stores the rectangle that the ink of a fortified stream occupies, which is written back as it was read.</summary>
    private Rect _inkSpaceRectangle;

    /// <summary>Stores what the writer works out for each stroke.</summary>
    private Dictionary<Stroke, StrokeLookupEntry> _strokeLookupTable;

    /// <summary>Initializes a new instance of the <see cref="StrokeCollectionSerializer"/> class.</summary>
    /// <param name="coreStrokes">The strokes to write, or the empty collection to read into.</param>
    internal StrokeCollectionSerializer(StrokeCollection coreStrokes)
    {
        _coreStrokes = coreStrokes;
    }

    /// <summary>Gets or sets the format that the stream is stored in.</summary>
    internal PersistenceFormat CurrentPersistenceFormat { get; set; } = PersistenceFormat.InkSerializedFormat;

    /// <summary>Gets or sets whether the packet data is compressed when it is written.</summary>
    internal CompressionMode CurrentCompressionMode { get; set; } = CompressionMode.Compressed;

    /// <summary>Gets the size of the image of a fortified stream, as it was read.</summary>
    internal Vector HimetricSize => _himetricSize;

    /// <summary>Reads bytes until a number of bytes was read or the stream ends.</summary>
    /// <param name="stream">The stream to read from.</param>
    /// <param name="buffer">Receives the bytes.</param>
    /// <param name="requestedCount">The number of bytes to read.</param>
    /// <returns>The number of bytes that were read.</returns>
    internal static uint ReliableRead(Stream stream, byte[] buffer, uint requestedCount)
    {
        if (stream is null || buffer is null || requestedCount > buffer.Length)
        {
            throw new ArgumentException(IsfMessages.OperationFailed);
        }

        uint totalBytesRead = 0;
        while (totalBytesRead < requestedCount)
        {
            var bytesRead = stream.Read(buffer, (int)totalBytesRead, (int)(requestedCount - totalBytesRead));
            if (bytesRead == 0)
            {
                break;
            }

            totalBytesRead += (uint)bytesRead;
        }

        return totalBytesRead;
    }

    /// <summary>Creates the descriptor of the identity transform.</summary>
    /// <returns>The descriptor.</returns>
    private static TransformDescriptor CreateIdentityTransformDescriptor()
    {
        var descriptor = new TransformDescriptor { Tag = IsfTag.TransformIsotropicScale, Size = 1 };
        descriptor.Transform[0] = 1.0;
        return descriptor;
    }
}

#nullable restore annotations
