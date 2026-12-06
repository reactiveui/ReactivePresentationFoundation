// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests.TypeLookupProbes;

/// <summary>A type that no test registers.</summary>
public sealed class UnregisteredLookupProbe
{
    /// <summary>Gets or sets a value that keeps the type from being empty.</summary>
    public int Value { get; set; }
}
