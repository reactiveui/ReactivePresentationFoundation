// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/FixedSOMPageElement.cs.
namespace System.Windows.Documents;

/// <summary>A part of the structure of a fixed page that groups hold directly: a block of text or an image, or a table.</summary>
internal interface IFixedSomBox
{
    /// <summary>Gets the bounds of the box in the coordinates of the page.</summary>
    Rect BoundingRect { get; }

    /// <summary>Gets a value indicating whether the box reads right to left.</summary>
    bool IsRtl { get; }
}
