// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>A type with a property that has no default value, so that a null value is written.</summary>
public sealed class SaveNullable
{
    /// <summary>Gets or sets the value.</summary>
    public object? Value { get; set; }
}
