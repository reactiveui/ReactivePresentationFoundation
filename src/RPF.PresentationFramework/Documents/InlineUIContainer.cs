// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Embeds a visual within inline text.</summary>
public partial class InlineUIContainer : Inline
{
    /// <summary>Initializes a new instance of the <see cref = "InlineUIContainer"/> class.</summary>
    public InlineUIContainer()
    {
    }

    /// <summary>Initializes a new instance of the <see cref = "InlineUIContainer"/> class.</summary>
    /// <param name = "childUIElement">The childUIElement value.</param>
    public InlineUIContainer(UIElement childUIElement) => Child = childUIElement;

    /// <summary>Gets or sets the embedded visual.</summary>
    public UIElement? Child
    {
        get;
        set
        {
            VerifyAccess();
            field = value;
            NotifyChanged();
        }
    }

    /// <summary>Gets the logical child elements.</summary>
    internal override IEnumerable<TextElement> Children => [];
}
