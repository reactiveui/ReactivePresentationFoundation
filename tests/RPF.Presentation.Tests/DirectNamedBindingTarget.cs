// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>An accessible CLR target constructed at its named-binding call site.</summary>
public sealed class DirectNamedBindingTarget : FrameworkElement
{
    /// <summary>Gets or sets the bound value.</summary>
    public string Label { get; set; } = string.Empty;
}
