// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace FoundationRealCarrier.Reader;

/// <summary>A raw exported type row and its resolved route.</summary>
/// <param name="Row">The exported type row number.</param>
/// <param name="Name">The full resolved route name.</param>
/// <param name="Namespace">The declared namespace.</param>
/// <param name="SimpleName">The declared simple name.</param>
/// <param name="Attributes">The raw type attributes.</param>
/// <param name="IsForwarder">Whether the row declares forwarding.</param>
/// <param name="TypeDefinitionId">The raw type definition identifier.</param>
/// <param name="ImplementationKind">The implementation handle kind.</param>
/// <param name="ImplementationRow">The implementation row number.</param>
/// <param name="ParentRow">The nested parent row number.</param>
/// <param name="ParentName">The resolved nested parent name.</param>
/// <param name="Target">The complete resolved target identity.</param>
internal sealed record Export(
    int Row,
    string Name,
    string Namespace,
    string SimpleName,
    int Attributes,
    bool IsForwarder,
    int TypeDefinitionId,
    string ImplementationKind,
    int ImplementationRow,
    int? ParentRow,
    string? ParentName,
    Identity? Target);
