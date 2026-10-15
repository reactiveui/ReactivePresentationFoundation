// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;

namespace ResourceDictionaryHookFixture;

/// <summary>Exercises a real canonical resource request override and base call.</summary>
public sealed class HookDictionary : ResourceDictionary
{
    /// <summary>Gets the actual requested keys.</summary>
    public List<object> KeysObserved { get; } = [];

    /// <summary>Gets the actual stored values received before substitution.</summary>
    public List<object> ValuesObserved { get; } = [];

    /// <summary>Gets the actual default cache permissions reported by the base hook.</summary>
    public List<bool> BaseCachePermissions { get; } = [];

    /// <summary>Gets the replacement returned by the real override.</summary>
    public object Replacement { get; } = new();

    /// <inheritdoc/>
    protected override void OnGettingValue(object key, ref object value, out bool canCache)
    {
        base.OnGettingValue(key, ref value, out canCache);
        KeysObserved.Add(key);
        ValuesObserved.Add(value);
        BaseCachePermissions.Add(canCache);
        value = Replacement;
        canCache = false;
    }
}
