// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.WindowsBase.Tests;

/// <summary>A plain object with a count, which the child property lookup of a descriptor describes without a dependency object provider.</summary>
public sealed class PlainCountedChild
{
    /// <summary>Gets or sets the count.</summary>
    public int Count { get; set; }
}
