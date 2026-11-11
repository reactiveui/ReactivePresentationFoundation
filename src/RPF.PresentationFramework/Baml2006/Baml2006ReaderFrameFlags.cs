// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Baml2006;

/// <summary>Describes how a reader frame was created.</summary>
internal enum Baml2006ReaderFrameFlags
{
    /// <summary>The frame was read directly from a record.</summary>
    None,

    /// <summary>The frame is an implicit collection object injected by the reader.</summary>
    IsImplicit,

    /// <summary>The frame has an implicit member injected by the reader.</summary>
    HasImplicitProperty,
}
