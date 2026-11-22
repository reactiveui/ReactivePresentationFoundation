// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/StickyNote/StickyNoteContentControl.cs.
using System.Xml;

namespace MS.Internal.Controls.StickyNote;

/// <summary>The content of a sticky note, the text or the ink that its inner control shows, which is saved to and loaded from the cargo of the annotation.</summary>
internal interface IStickyNoteContent
{
    /// <summary>Gets the inner control that shows the content.</summary>
    FrameworkElement InnerControl { get; }

    /// <summary>Gets the type of the content.</summary>
    StickyNoteType Type { get; }

    /// <summary>Gets a value indicating whether the content is empty.</summary>
    bool IsEmpty { get; }

    /// <summary>Saves the content to an XML node.</summary>
    /// <param name="node">The node.</param>
    void Save(XmlNode node);

    /// <summary>Loads the content from an XML node.</summary>
    /// <param name="node">The node.</param>
    void Load(XmlNode node);

    /// <summary>Clears the content.</summary>
    void Clear();
}
