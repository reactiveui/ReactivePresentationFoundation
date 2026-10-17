// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Determines the category of content that is adjacent to a <c>System.Windows.Documents.TextPointer</c> in a specified <c>System.Windows.Documents.LogicalDirection</c>.</summary>
public enum TextPointerContext
{
    /// <summary>The <c>System.Windows.Documents.TextPointer</c> is adjacent to the beginning or end of content.</summary>
    None = 0,

    /// <summary>The <c>System.Windows.Documents.TextPointer</c> is adjacent to text.</summary>
    Text = 1,

    /// <summary>The <c>System.Windows.Documents.TextPointer</c> is adjacent to an embedded <c>System.Windows.UIElement</c> or <c>System.Windows.ContentElement</c>.</summary>
    EmbeddedElement = 2,

    /// <summary>The <c>System.Windows.Documents.TextPointer</c> is adjacent to the opening tag of a <c>System.Windows.Documents.TextElement</c>.</summary>
    ElementStart = 3,

    /// <summary>The <c>System.Windows.Documents.TextPointer</c> is adjacent to the closing tag of a <c>System.Windows.Documents.TextElement</c>.</summary>
    ElementEnd = 4,
}
