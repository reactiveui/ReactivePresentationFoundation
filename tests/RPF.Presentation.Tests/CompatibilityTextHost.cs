// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Provides scalar string content for XML whitespace compatibility tests.</summary>
[ContentProperty(nameof(Text))]
public sealed class CompatibilityTextHost
{
    /// <summary>Gets or sets the textual content.</summary>
    public string Text { get; set; } = string.Empty;
}
