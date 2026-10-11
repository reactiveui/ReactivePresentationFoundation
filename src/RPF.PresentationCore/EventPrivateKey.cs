// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Identifies a CLR event whose handlers are stored in the event handler store.</summary>
/// <remarks>Declare keys as private static fields on the owning class.</remarks>
public class EventPrivateKey
{
    /// <summary>Initializes a new instance of the <see cref="EventPrivateKey"/> class.</summary>
    public EventPrivateKey() => GlobalIndex = GlobalEventManager.GetNextAvailableGlobalIndex();

    /// <summary>Gets the process-wide index of this key.</summary>
    internal int GlobalIndex { get; }
}
