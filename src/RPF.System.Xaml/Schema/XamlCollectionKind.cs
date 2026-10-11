// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics.CodeAnalysis;

namespace System.Xaml.Schema;

/// <summary>Identifies the collection behavior of a XAML type.</summary>
[SuppressMessage("Design", "SST2313", Justification = "The canonical System.Xaml API specifies byte enum storage.")]
public enum XamlCollectionKind : byte
{
    /// <summary>The type is not a collection.</summary>
    None,
    /// <summary>The type is a collection.</summary>
    Collection,
    /// <summary>The type is a dictionary.</summary>
    Dictionary,
    /// <summary>The type is an array.</summary>
    Array,
}
