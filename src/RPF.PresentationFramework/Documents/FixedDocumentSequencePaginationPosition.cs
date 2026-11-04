// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>Retains a child reference and opaque page boundary for sequence pagination.</summary>
/// <param name="reference">The current reference for the child document, if it can be found.</param>
/// <param name="childPosition">The child document's page boundary.</param>
internal sealed class FixedDocumentSequencePaginationPosition(DocumentReference? reference, ContentPosition childPosition) : ContentPosition
{
    /// <summary>Gets the originating document reference.</summary>
    internal DocumentReference? Reference { get; } = reference;

    /// <summary>Gets the child document's opaque position.</summary>
    internal ContentPosition ChildPosition { get; } = childPosition;
}
