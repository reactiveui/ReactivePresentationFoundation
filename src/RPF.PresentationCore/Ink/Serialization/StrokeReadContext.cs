// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/StrokeSerializer.cs.
using System.Windows.Input;
using System.Windows.Media;

namespace System.Windows.Ink.Serialization;

/// <summary>Holds what the reader needs to know about the stroke that it reads.</summary>
internal sealed class StrokeReadContext
{
    /// <summary>Initializes a new instance of the <see cref="StrokeReadContext"/> class.</summary>
    /// <param name="guidList">The GUID table that maps tags to identifiers.</param>
    /// <param name="strokeDescriptor">The descriptor of the stroke, or null when the stroke only has X and Y.</param>
    /// <param name="stylusPointDescription">The description of the points of the stroke.</param>
    /// <param name="transform">The transform from the units of the stream to device independent units.</param>
    internal StrokeReadContext(GuidList guidList, StrokeDescriptor strokeDescriptor, StylusPointDescription stylusPointDescription, Matrix transform)
    {
        GuidList = guidList;
        StrokeDescriptor = strokeDescriptor;
        StylusPointDescription = stylusPointDescription;
        Transform = transform;
    }

    /// <summary>Gets the GUID table that maps tags to identifiers.</summary>
    internal GuidList GuidList { get; }

    /// <summary>Gets the descriptor of the stroke, or null when the stroke only has X and Y.</summary>
    internal StrokeDescriptor StrokeDescriptor { get; }

    /// <summary>Gets the description of the points of the stroke.</summary>
    internal StylusPointDescription StylusPointDescription { get; }

    /// <summary>Gets the transform from the units of the stream to device independent units.</summary>
    internal Matrix Transform { get; }
}
