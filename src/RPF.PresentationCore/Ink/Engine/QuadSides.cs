// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/StrokeNodeOperations.cs.
using System.Windows;

namespace MS.Internal.Ink;

/// <summary>Holds the corners of the quad that connects two nodes while they are found, and which of its two sides were found.</summary>
internal record struct QuadSides
{
    /// <summary>Gets or sets the first corner.</summary>
    internal Point A { get; set; }

    /// <summary>Gets or sets the second corner.</summary>
    internal Point B { get; set; }

    /// <summary>Gets or sets the third corner.</summary>
    internal Point C { get; set; }

    /// <summary>Gets or sets the fourth corner.</summary>
    internal Point D { get; set; }

    /// <summary>Gets or sets a value indicating whether the first side was found.</summary>
    internal bool FoundAb { get; set; }

    /// <summary>Gets or sets a value indicating whether the second side was found.</summary>
    internal bool FoundCd { get; set; }
}
