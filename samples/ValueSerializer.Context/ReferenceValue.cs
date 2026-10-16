// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace SerializerContext;

/// <summary>A reference represented using an application-supplied context.</summary>
/// <param name="Id">The stable reference identity.</param>
public sealed record ReferenceValue(int Id);
