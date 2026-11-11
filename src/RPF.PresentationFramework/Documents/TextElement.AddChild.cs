// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Documents;

/// <summary>Accepts the content supplied by markup.</summary>
public abstract partial class TextElement : IAddChild
{
#nullable disable annotations
    /// <inheritdoc/>
    void IAddChild.AddChild(object value) => TextElementMarkupChildren.AddChild(this, value);

    /// <inheritdoc/>
    void IAddChild.AddText(string text) => TextElementMarkupChildren.AddText(this, text);
#nullable restore annotations
}
