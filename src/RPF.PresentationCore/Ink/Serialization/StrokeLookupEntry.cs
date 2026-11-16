// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/InkSerializer.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Holds what the writer works out for a stroke before it writes the tables.</summary>
internal sealed class StrokeLookupEntry
{
    /// <summary>Initializes a new instance of the <see cref="StrokeLookupEntry"/> class.</summary>
    /// <param name="compressionData">The algorithm byte for the compression of the packet data.</param>
    /// <param name="isfReadyStrokeData">The values of every packet property of the stroke, converted for writing.</param>
    /// <param name="storePressure">Whether the pressure of the stroke is written.</param>
    internal StrokeLookupEntry(byte compressionData, int[][] isfReadyStrokeData, bool storePressure)
    {
        CompressionData = compressionData;
        IsfReadyStrokeData = isfReadyStrokeData;
        StorePressure = storePressure;
    }

    /// <summary>Gets the algorithm byte for the compression of the packet data.</summary>
    internal byte CompressionData { get; }

    /// <summary>Gets the values of every packet property of the stroke, converted for writing.</summary>
    internal int[][] IsfReadyStrokeData { get; }

    /// <summary>Gets a value indicating whether the pressure of the stroke is written.</summary>
    internal bool StorePressure { get; }

    /// <summary>Gets or sets the index of the metric block of the stroke.</summary>
    internal uint MetricDescriptorTableIndex { get; set; }

    /// <summary>Gets or sets the index of the stroke descriptor of the stroke.</summary>
    internal uint StrokeDescriptorTableIndex { get; set; }

    /// <summary>Gets or sets the index of the transform of the stroke.</summary>
    internal uint TransformTableIndex { get; set; }

    /// <summary>Gets or sets the index of the drawing attributes of the stroke.</summary>
    internal uint DrawingAttributesTableIndex { get; set; }
}
