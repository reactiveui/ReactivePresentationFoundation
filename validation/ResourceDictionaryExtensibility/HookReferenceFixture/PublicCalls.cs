// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;

namespace ResourceDictionaryHookFixture;

/// <summary>Uses only the genuine canonical dictionary extension point.</summary>
public static class PublicCalls
{
    /// <summary>The actual stored entry key.</summary>
    private const string EntryKey = "entry";

    /// <summary>The successful host marker.</summary>
    private const int Success = 31;

    /// <summary>The number of independent uncached requests.</summary>
    private const int RequestCount = 2;

    /// <summary>Checks real request dispatch and ref-value substitution.</summary>
    /// <returns>The success marker when the actual hook receives and substitutes the stored resource.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int OneRequestUsesTheActualOverride()
    {
        var dictionary = new HookDictionary();
        var stored = new object();
        dictionary[EntryKey] = stored;
        var actual = dictionary[EntryKey];
        return ReferenceEquals(actual, dictionary.Replacement) && dictionary.KeysObserved.Count == 1 &&
            Equals(dictionary.KeysObserved[0], EntryKey) && ReferenceEquals(dictionary.ValuesObserved[0], stored) ? Success : 1;
    }

    /// <summary>Checks the bounded policy that false cache permission retains the original stored resource.</summary>
    /// <returns>The success marker when both fresh requests receive the original actual resource.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int FalseCachePermissionReevaluatesStoredResource()
    {
        var dictionary = new HookDictionary();
        var stored = new object();
        dictionary[EntryKey] = stored;
        var first = dictionary[EntryKey];
        var second = dictionary[EntryKey];
        return ReferenceEquals(first, dictionary.Replacement) && ReferenceEquals(second, dictionary.Replacement) &&
            dictionary.KeysObserved.Count == RequestCount && ReferenceEquals(dictionary.ValuesObserved[0], stored) &&
            ReferenceEquals(dictionary.ValuesObserved[1], stored) ? Success : 1;
    }
}
