// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Documents;

/// <summary>What a block forces before its first line.</summary>
internal enum FlowBreakKind
{
    /// <summary>The block forces no break.</summary>
    None,

    /// <summary>The block starts a column.</summary>
    Column,

    /// <summary>The block starts a page.</summary>
    Page,
}
