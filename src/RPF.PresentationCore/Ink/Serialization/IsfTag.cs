// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/ISFTagAndGuidCache.cs.
namespace System.Windows.Ink.Serialization;

/// <summary>Holds the tags that mark the blocks of an ink stream.</summary>
internal static class IsfTag
{
    /// <summary>The number of tags that the format reserves.</summary>
    internal const uint MaximumPossibleKnownTags = 50;

    /// <summary>The tag of an unknown block, which is also the tag of the ink space rectangle.</summary>
    internal const uint Unknown = 0;

    /// <summary>The tag of the ink space rectangle.</summary>
    internal const uint InkSpaceRectangle = 0;

    /// <summary>The tag of the table of GUIDs.</summary>
    internal const uint GuidTable = 1;

    /// <summary>The tag of the table of drawing attributes.</summary>
    internal const uint DrawingAttributesTable = 2;

    /// <summary>The tag of a single block of drawing attributes.</summary>
    internal const uint DrawingAttributesBlock = 3;

    /// <summary>The tag of the table of stroke descriptors.</summary>
    internal const uint StrokeDescriptorTable = 4;

    /// <summary>The tag of a single stroke descriptor.</summary>
    internal const uint StrokeDescriptorBlock = 5;

    /// <summary>The tag of the buttons of a stroke descriptor.</summary>
    internal const uint Buttons = 6;

    /// <summary>The tag that marks a stroke without X values.</summary>
    internal const uint NoX = 7;

    /// <summary>The tag that marks a stroke without Y values.</summary>
    internal const uint NoY = 8;

    /// <summary>The tag of the index of the drawing attributes that the following strokes use.</summary>
    internal const uint DrawingAttributesTableIndex = 9;

    /// <summary>The tag of a stroke.</summary>
    internal const uint Stroke = 10;

    /// <summary>The tag of the extended properties of a stroke descriptor.</summary>
    internal const uint StrokePropertyList = 11;

    /// <summary>The tag of the properties of the points of a stroke.</summary>
    internal const uint PointProperty = 12;

    /// <summary>The tag of the index of the stroke descriptor that the following strokes use.</summary>
    internal const uint StrokeDescriptorTableIndex = 13;

    /// <summary>The tag of the compression header.</summary>
    internal const uint CompressionHeader = 14;

    /// <summary>The tag of the table of transforms.</summary>
    internal const uint TransformTable = 15;

    /// <summary>The tag of a general transform.</summary>
    internal const uint Transform = 16;

    /// <summary>The tag of a transform that scales both axes equally.</summary>
    internal const uint TransformIsotropicScale = 17;

    /// <summary>The tag of a transform that scales each axis.</summary>
    internal const uint TransformAnisotropicScale = 18;

    /// <summary>The tag of a rotation.</summary>
    internal const uint TransformRotate = 19;

    /// <summary>The tag of a translation.</summary>
    internal const uint TransformTranslate = 20;

    /// <summary>The tag of a scale followed by a translation.</summary>
    internal const uint TransformScaleAndTranslate = 21;

    /// <summary>The tag of a quad transform.</summary>
    internal const uint TransformQuad = 22;

    /// <summary>The tag of the index of the transform that the following strokes use.</summary>
    internal const uint TransformTableIndex = 23;

    /// <summary>The tag of the table of metric blocks.</summary>
    internal const uint MetricTable = 24;

    /// <summary>The tag of a single metric block.</summary>
    internal const uint MetricBlock = 25;

    /// <summary>The tag of the index of the metric block that the following strokes use.</summary>
    internal const uint MetricTableIndex = 26;

    /// <summary>The tag of the fractional part of a pen size.</summary>
    internal const uint Mantissa = 27;

    /// <summary>The tag of the persistence format.</summary>
    internal const uint PersistenceFormat = 28;

    /// <summary>The tag of the size of a fortified image.</summary>
    internal const uint HimetricSize = 29;

    /// <summary>The tag of the stroke identifiers.</summary>
    internal const uint StrokeIds = 30;

    /// <summary>The tag of the table of transforms with double precision.</summary>
    internal const uint ExtendedTransformTable = 31;
}
