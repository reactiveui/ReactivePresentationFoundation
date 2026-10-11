// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.Windows.Xps.Packaging;

/// <summary>Specifies the PackagingAction enumeration contract.</summary>
public enum PackagingAction
{
    /// <summary>The None value.</summary>
    None = 0,

    /// <summary>The AddingDocumentSequence value.</summary>
    AddingDocumentSequence = 1,

    /// <summary>The DocumentSequenceCompleted value.</summary>
    DocumentSequenceCompleted = 2,

    /// <summary>The AddingFixedDocument value.</summary>
    AddingFixedDocument = 3,

    /// <summary>The FixedDocumentCompleted value.</summary>
    FixedDocumentCompleted = 4,

    /// <summary>The AddingFixedPage value.</summary>
    AddingFixedPage = 5,

    /// <summary>The FixedPageCompleted value.</summary>
    FixedPageCompleted = 6,

    /// <summary>The ResourceAdded value.</summary>
    ResourceAdded = 7,

    /// <summary>The FontAdded value.</summary>
    FontAdded = 8,

    /// <summary>The ImageAdded value.</summary>
    ImageAdded = 9,

    /// <summary>The XpsDocumentCommitted value.</summary>
    XpsDocumentCommitted = 10,
}
