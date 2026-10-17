// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents.Serialization;

/// <summary>Specifies the scope of a <c>System.Windows.Documents.Serialization.SerializerWriter.WritingProgressChanged</c> event.</summary>
public enum WritingProgressChangeLevel
{
    /// <summary>The output progress is unspecified.</summary>
    None = 0,

    /// <summary>The output progress of a multiple document sequence.</summary>
    FixedDocumentSequenceWritingProgress = 1,

    /// <summary>The output progress of a single document.</summary>
    FixedDocumentWritingProgress = 2,

    /// <summary>The output progress of a single page.</summary>
    FixedPageWritingProgress = 3,
}
