// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Controls;

/// <summary>Accepts the text supplied by markup.</summary>
[ContentProperty("Text")]
public partial class TextBox : IAddChild
{
#nullable disable annotations
    /// <inheritdoc/>
    void IAddChild.AddChild(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        throw new InvalidOperationException($"'{value}' is not a valid child of TextBox.");
    }

    /// <inheritdoc/>
    void IAddChild.AddText(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        AppendText(text);
    }
#nullable restore annotations
}
