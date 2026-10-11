// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedPosition.cs.
namespace System.Windows.Documents;

/// <summary>A position in the fixed layout of a page: an element and the offset of a character in it.</summary>
/// <param name="Node">The node of the element on its page.</param>
/// <param name="Offset">The index of the character in the Unicode string of a <c>Glyphs</c> element, or zero before and one after an image.</param>
internal readonly record struct FixedPosition(FixedNode Node, int Offset)
{
    /// <summary>Gets the index of the page of the element.</summary>
    internal int Page => Node.Page;
}
