// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Input;

namespace System.Windows.Documents;

/// <summary>Describes composition and committed text positions in a rich text editor.</summary>
public sealed class FrameworkRichTextComposition : FrameworkTextComposition
{
    /// <summary>Initializes a new instance of the <see cref="FrameworkRichTextComposition"/> class.</summary>
    /// <param name="inputManager">The input manager.</param>
    /// <param name="source">The receiving input element.</param>
    /// <param name="owner">The composition provider.</param>
    internal FrameworkRichTextComposition(InputManager inputManager, IInputElement source, object owner)
        : base(inputManager, source, owner)
    {
    }

    /// <summary>Gets the start of the committed text, or null during composition.</summary>
    public TextPointer? ResultStart => ResultStartPosition?.GetPositionAtOffset(0, LogicalDirection.Backward);

    /// <summary>Gets the end of the committed text, or null during composition.</summary>
    public TextPointer? ResultEnd => ResultEndPosition?.GetPositionAtOffset(0, LogicalDirection.Forward);

    /// <summary>Gets the start of the composing text, or null after commitment.</summary>
    public TextPointer? CompositionStart => CompositionStartPosition?.GetPositionAtOffset(0, LogicalDirection.Backward);

    /// <summary>Gets the end of the composing text, or null after commitment.</summary>
    public TextPointer? CompositionEnd => CompositionEndPosition?.GetPositionAtOffset(0, LogicalDirection.Forward);
}
