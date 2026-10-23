// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Provides a content property backed by a whitespace-significant collection.</summary>
[ContentProperty(nameof(Children))]
public sealed class WhitespaceSignificantHost
{
    /// <summary>Gets child values and intervening text.</summary>
    public WhitespaceSignificantObjectCollection Children { get; } = [];
}
