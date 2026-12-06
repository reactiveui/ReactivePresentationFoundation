// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows;

/// <summary>Adds the local keys to a set without copying them first.</summary>
public partial class ResourceDictionary
{
    /// <summary>Adds the local keys of the dictionary to a set.</summary>
    /// <param name="keys">The set that receives the keys.</param>
    internal void AddLocalKeysTo(HashSet<object> keys)
    {
        using var storage = LockStorage();
        foreach (var key in storage.Values.Keys)
        {
            _ = keys.Add(key);
        }
    }
}
