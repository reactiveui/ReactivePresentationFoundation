// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/Controls/StickyNote/StickyNoteContentControl.cs.
using System.Xml;

namespace MS.Internal.Controls.StickyNote;

/// <summary>The ink of a sticky note: the strokes of an ink canvas, saved as base64 text of their ink serialized format.</summary>
internal sealed class StickyNoteInkContent : IStickyNoteContent
{
    /// <summary>The ink canvas that shows the ink.</summary>
    private readonly InkCanvas _canvas;

    /// <summary>Initializes a new instance of the <see cref="StickyNoteInkContent"/> class.</summary>
    /// <param name="canvas">The ink canvas.</param>
    internal StickyNoteInkContent(InkCanvas canvas) => _canvas = canvas;

    /// <summary>Gets the ink canvas that shows the ink.</summary>
    public FrameworkElement InnerControl => _canvas;

    /// <summary>Gets the type of the content, which is ink.</summary>
    public StickyNoteType Type => StickyNoteType.Ink;

    /// <summary>Gets a value indicating whether the canvas has no strokes.</summary>
    public bool IsEmpty => _canvas.Strokes.Count == 0;

    /// <summary>Saves the strokes of the canvas as base64 text.</summary>
    /// <param name="node">The node that receives the text.</param>
    public void Save(XmlNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        using MemoryStream buffer = new();
        _canvas.Strokes.Save(buffer);
        if (buffer.Length > StickyNoteAnnotation.MaxBufferSize)
        {
            throw new InvalidOperationException("The note is too big to be saved.");
        }

        node.InnerText = Convert.ToBase64String(buffer.GetBuffer(), 0, (int)buffer.Length);
    }

    /// <summary>Shows the strokes that an XML node holds.</summary>
    /// <param name="node">The node.</param>
    public void Load(XmlNode node)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (string.IsNullOrEmpty(node.InnerText))
        {
            _canvas.Strokes = [];
            return;
        }

        using MemoryStream stream = new(Convert.FromBase64String(node.InnerText));
        _canvas.Strokes = new(stream);
    }

    /// <summary>Removes the strokes.</summary>
    public void Clear() => _canvas.Strokes.Clear();
}
