// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace System.Windows.Data;

/// <summary>Provides the default-view source contracts for the source-linked fixture.</summary>
public sealed class CollectionViewSource
{
    /// <summary>Gets or sets the source.</summary>
    public object? Source { get; set; }

    /// <summary>Returns the supplied source for fixture discovery.</summary>
    /// <param name="source">The source object.</param>
    /// <returns>The unchanged input.</returns>
    public static object GetDefaultView(object source) => source;
}
