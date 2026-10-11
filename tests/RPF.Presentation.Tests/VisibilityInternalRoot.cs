// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>An internal root with public construction and writable data for XAML object writing.</summary>
internal sealed class VisibilityInternalRoot
{
    /// <summary>Gets or sets the fixture value assigned by XAML.</summary>
    public string Value { get; set; } = string.Empty;
}
