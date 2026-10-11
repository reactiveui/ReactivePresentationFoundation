// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests.XamlNsConflict;

/// <summary>The second type of a manifest that is registered twice with different contents.</summary>
public sealed class ConflictSecond
{
    /// <summary>Gets or sets a value.</summary>
    public string Value { get; set; } = string.Empty;
}
