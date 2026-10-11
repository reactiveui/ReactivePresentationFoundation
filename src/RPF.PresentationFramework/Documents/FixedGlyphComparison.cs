// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedTextBuilder.cs.
namespace System.Windows.Documents;

/// <summary>How two glyph elements of a fixed page lie to each other.</summary>
internal enum FixedGlyphComparison
{
    /// <summary>Not known.</summary>
    Unknown = 0,

    /// <summary>The elements are on different lines.</summary>
    DifferentLine,

    /// <summary>The elements are on the same line.</summary>
    SameLine,

    /// <summary>The elements are on the same line and the second starts where the first ends.</summary>
    Adjacent,
}
