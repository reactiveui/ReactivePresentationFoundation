// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Provides a named object that remains visible through an unwrapped XAML element.</summary>
public sealed class ProcessContentItem
{
    /// <summary>Gets or sets the identifying name assigned by markup.</summary>
    public string Name { get; set; } = string.Empty;
}
