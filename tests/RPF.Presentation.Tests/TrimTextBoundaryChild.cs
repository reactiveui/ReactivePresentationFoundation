// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Provides an object child marked for parser boundary whitespace trimming.</summary>
[TrimSurroundingWhitespace]
[ContentProperty(nameof(Text))]
public sealed class TrimTextBoundaryChild
{
    /// <summary>Gets or sets the text retained inside the trimming child.</summary>
    public string Text { get; set; } = string.Empty;
}
