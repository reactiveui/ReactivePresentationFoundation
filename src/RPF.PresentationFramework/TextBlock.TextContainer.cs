// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace System.Windows.Controls;

/// <summary>Owns positions in inline content independently of a flow document.</summary>
public partial class TextBlock
{
    /// <summary>The lazily created inline text container.</summary>
    private TextContainer? _textContainer;

    /// <summary>Gets the beginning of the hosted inline content.</summary>
    public TextPointer ContentStart => TextPointer.CreateSymbol(GetTextContainer(), 0, LogicalDirection.Backward);

    /// <summary>Gets the end of the hosted inline content.</summary>
    public TextPointer ContentEnd
    {
        get
        {
            var container = GetTextContainer();
            return TextPointer.CreateSymbol(container, container.GetSnapshot().SymbolCount);
        }
    }

    /// <summary>Gets the existing container without creating one.</summary>
    internal TextContainer? ExistingTextContainer => _textContainer;

    /// <summary>Materializes inline content and returns its text container.</summary>
    /// <returns>The host container.</returns>
    internal TextContainer GetTextContainer()
    {
        VerifyAccess();
        _ = Inlines;
        return _textContainer ??= new(this);
    }
}
