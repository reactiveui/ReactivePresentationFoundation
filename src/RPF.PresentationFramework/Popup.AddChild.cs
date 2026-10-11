// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace System.Windows.Controls.Primitives;

/// <summary>Accepts the popup child supplied by markup.</summary>
[ContentProperty("Child")]
public partial class Popup : IAddChild
{
#nullable disable annotations
    /// <inheritdoc/>
    void IAddChild.AddChild(object value) => Child = value is null ? null : MarkupChildGuard.Require<UIElement>(value);

    /// <inheritdoc/>
    void IAddChild.AddText(string text) => Child = new TextBlock { Text = text };
#nullable restore annotations
}
