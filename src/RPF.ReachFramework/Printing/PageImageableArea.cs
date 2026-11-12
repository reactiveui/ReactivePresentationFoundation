// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Printing;

#nullable disable annotations

/// <summary>Represents the page imageable area.</summary>
public sealed class PageImageableArea
{
    /// <summary>Initializes a new instance of the <see cref="PageImageableArea"/> class.</summary>
    internal PageImageableArea()
    {
    }

    /// <summary>Gets the extent height.</summary>
    public double ExtentHeight { get; }

    /// <summary>Gets the extent width.</summary>
    public double ExtentWidth { get; }

    /// <summary>Gets the origin height.</summary>
    public double OriginHeight { get; }

    /// <summary>Gets the origin width.</summary>
    public double OriginWidth { get; }

    /// <summary>Performs the to string operation.</summary>
    /// <returns>The string.</returns>
    public override string ToString() => throw new NotSupportedException("PageImageableArea.ToString is not implemented by RPF yet.");
}
