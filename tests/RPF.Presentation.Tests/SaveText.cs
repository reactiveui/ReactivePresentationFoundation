// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>A custom type whose text content is its <see cref="Text"/> property.</summary>
[ContentProperty(nameof(Text))]
public sealed class SaveText
{
    /// <summary>Gets or sets the text.</summary>
    [DefaultValue(null)]
    public string? Text { get; set; }
}
