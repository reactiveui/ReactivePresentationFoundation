// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text.Json.Serialization;

namespace RPF.Presentation.Tests;

/// <summary>The source-generated context that the data object JSON tests register.</summary>
[JsonSerializable(typeof(RegistryTestPair))]
internal sealed partial class RegistryTestJsonContext : JsonSerializerContext
{
}
