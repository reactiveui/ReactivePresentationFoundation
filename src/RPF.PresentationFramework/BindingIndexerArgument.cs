// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

/// <summary>Represents a textual or explicitly typed argument before matching an indexer.</summary>
/// <param name="ExplicitType">The supplied argument type, or null when the value is untyped.</param>
/// <param name="Value">The supplied value, or null for an unresolved argument.</param>
internal readonly record struct BindingIndexerArgument(Type? ExplicitType, object? Value);
