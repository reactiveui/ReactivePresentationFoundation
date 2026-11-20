// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMSemanticBox.cs.
namespace System.Windows.Documents;

/// <summary>How one box lies relative to another along one axis, in reading order.</summary>
internal enum FixedSomSpatial
{
    /// <summary>The boxes were not compared.</summary>
    None = 0,

    /// <summary>The first box lies wholly before the second.</summary>
    Before,

    /// <summary>The first box starts before the second and they overlap.</summary>
    OverlapBefore,

    /// <summary>The boxes start at the same place, or nearly so.</summary>
    Equal,

    /// <summary>The first box starts after the second and they overlap.</summary>
    OverlapAfter,

    /// <summary>The first box lies wholly after the second.</summary>
    After,
}
