// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace FoundationRealCarrier.Reader;

/// <summary>A local type definition with raw flags and nesting evidence.</summary>
/// <param name="Row">The definition row number.</param>
/// <param name="Name">The full type name.</param>
/// <param name="Attributes">The raw type attributes.</param>
/// <param name="Visibility">The visibility mask value.</param>
/// <param name="ParentRow">The enclosing definition row number.</param>
/// <param name="ParentName">The full enclosing type name.</param>
internal sealed record Definition(int Row, string Name, int Attributes, int Visibility, int? ParentRow, string? ParentName);
