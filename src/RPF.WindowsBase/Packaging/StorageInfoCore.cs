// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace System.IO.Packaging;

/// <summary>
/// The shared state of one storage name within a parent storage. Every <see cref="StorageInfo"/> handle for the same name shares
/// one core, and the core is retired when the storage is deleted.
/// </summary>
internal sealed class StorageInfoCore
{
    /// <summary>Initializes a new instance of the <see cref="StorageInfoCore"/> class.</summary>
    /// <param name="name">The storage name, or <see langword="null"/> for the root storage.</param>
    internal StorageInfoCore(string? name)
    {
        Name = name;
        Storages = new(CompoundFileNameComparer.Instance);
        Streams = new(CompoundFileNameComparer.Instance);
    }

    /// <summary>Gets or sets the storage name. It is <see langword="null"/> once the storage has been deleted or its container closed.</summary>
    internal string? Name { get; set; }

    /// <summary>Gets the cores of child storages, keyed by name.</summary>
    internal SortedDictionary<string, StorageInfoCore> Storages { get; }

    /// <summary>Gets the cores of child streams, keyed by name.</summary>
    internal SortedDictionary<string, StreamInfoCore> Streams { get; }
}
