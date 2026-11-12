// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the print document imageable area.</summary>
public class PrintDocumentImageableArea
{
    /// <summary>Initializes a new instance of the <see cref="PrintDocumentImageableArea"/> class.</summary>
    internal PrintDocumentImageableArea()
    {
    }

    /// <summary>Gets the extent height.</summary>
    public double ExtentHeight { get; }

    /// <summary>Gets the extent width.</summary>
    public double ExtentWidth { get; }

    /// <summary>Gets the media size height.</summary>
    public double MediaSizeHeight { get; }

    /// <summary>Gets the media size width.</summary>
    public double MediaSizeWidth { get; }

    /// <summary>Gets the origin height.</summary>
    public double OriginHeight { get; }

    /// <summary>Gets the origin width.</summary>
    public double OriginWidth { get; }
}
