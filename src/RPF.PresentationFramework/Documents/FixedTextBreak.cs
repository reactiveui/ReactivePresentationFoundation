// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>What separates the text of a run of a fixed page from the text of the run before it.</summary>
internal enum FixedTextBreak
{
    /// <summary>Nothing: the runs are two parts of one word.</summary>
    None = 0,

    /// <summary>A space: the runs are on one paragraph and are not adjacent.</summary>
    Space,

    /// <summary>A paragraph break: the run starts a block or a page.</summary>
    Paragraph,
}
