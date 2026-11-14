// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Xps.Serialization;

/// <summary>The kinds of object a serialization manager can save.</summary>
internal enum XpsRootKind
{
    /// <summary>An object that cannot be saved.</summary>
    None,

    /// <summary>A fixed document sequence.</summary>
    Sequence,

    /// <summary>A fixed document.</summary>
    Document,

    /// <summary>A fixed page.</summary>
    Page,

    /// <summary>A document paginator.</summary>
    Paginator,

    /// <summary>A visual, which becomes the content of one page.</summary>
    Visual,
}
