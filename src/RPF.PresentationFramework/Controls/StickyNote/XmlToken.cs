// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/StickyNote/StickyNoteAnnotations.cs.
namespace MS.Internal.Controls.StickyNote;

/// <summary>The data of a sticky note that its annotation holds, which can be combined to name the data to copy.</summary>
[Flags]
internal enum XmlToken
{
    /// <summary>No data.</summary>
    None = 0,

    /// <summary>The element that holds the meta data.</summary>
    MetaData = 0x1,

    /// <summary>The offset of the note from its anchor, to the right.</summary>
    Left = 0x4,

    /// <summary>The offset of the note from its anchor, downwards.</summary>
    Top = 0x8,

    /// <summary>The part of the note that is beyond the left or right edge of the page.</summary>
    XOffset = 0x10,

    /// <summary>The part of the note that is beyond the top or bottom edge of the page.</summary>
    YOffset = 0x20,

    /// <summary>The width of the note.</summary>
    Width = 0x80,

    /// <summary>The height of the note.</summary>
    Height = 0x100,

    /// <summary>Whether the note is expanded.</summary>
    IsExpanded = 0x200,

    /// <summary>The authors of the annotation.</summary>
    Author = 0x400,

    /// <summary>The text of the note.</summary>
    Text = 0x2000,

    /// <summary>The ink of the note.</summary>
    Ink = 0x8000,

    /// <summary>The stacking order of the note.</summary>
    ZOrder = 0x20000,
}
