// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Serialization;

namespace RPF.Presentation.Tests;

/// <summary>A pair of numbers in internal properties, which only the generated metadata of the registered context can include in its JSON.</summary>
internal sealed class RegistryTestPair
{
    /// <summary>Gets or sets the first number.</summary>
    [JsonInclude]
    internal int First { get; set; }

    /// <summary>Gets or sets the second number.</summary>
    [JsonInclude]
    internal int Second { get; set; }
}
