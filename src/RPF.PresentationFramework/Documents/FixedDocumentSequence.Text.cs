// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <content>The text of the pages of all documents of the sequence.</content>
public partial class FixedDocumentSequence
{
    /// <summary>Gets the access to the text of the pages of all documents, created when it is first needed.</summary>
    internal FixedTextContainer FixedContainer => field ??= new(this);

    /// <summary>Gets the text container that walks across the documents of the sequence, created when it is first needed.</summary>
    internal DocumentSequenceTextContainer TextContainer => field ??= new(this);

    /// <summary>Gets the selector of a rectangle of a page, created when it is first needed.</summary>
    internal RubberbandSelector Rubberband => field ??= new();
}
