// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace SerializerContext;

/// <summary>Supplies real CLR property metadata for the example.</summary>
/// <param name="Value">The value being converted.</param>
public sealed record Envelope(ReferenceValue Value);
