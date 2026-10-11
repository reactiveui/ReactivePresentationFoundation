// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Data;

#nullable disable annotations

/// <summary>Provides synchronized access to a collection.</summary>
/// <param name="collection">The collection being accessed.</param>
/// <param name="context">The synchronization context supplied by the consumer.</param>
/// <param name="accessMethod">The action that accesses the collection.</param>
/// <param name="writeAccess">Whether the access modifies the collection.</param>
public delegate void CollectionSynchronizationCallback(IEnumerable collection, object context, Action accessMethod, bool writeAccess);
