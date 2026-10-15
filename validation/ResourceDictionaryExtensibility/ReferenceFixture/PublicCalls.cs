// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Runtime.CompilerServices;
using System.Windows;

namespace ResourceDictionaryExtensibilityFixture;

/// <summary>Exercises the actual public dictionary base and subclass without reflective type discovery.</summary>
public static class PublicCalls
{
    /// <summary>The actual resource entry key.</summary>
    private const string EntryKey = "entry";

    /// <summary>The host success marker.</summary>
    private const int Success = 31;

    /// <summary>Checks the existing base dictionary contract independently of subclass loading.</summary>
    /// <returns>The success marker when actual entry identity and count agree.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int BaseDictionaryRetainsActualEntries()
    {
        var dictionary = new ResourceDictionary();
        var value = new object();
        dictionary[EntryKey] = value;
        return dictionary.Count == 1 && ReferenceEquals(dictionary[EntryKey], value) ? Success : 1;
    }

    /// <summary>Checks real subclass construction and inherited dictionary mutation.</summary>
    /// <returns>The success marker when actual entry identity and count agree.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int DerivedDictionaryRetainsActualEntries()
    {
        var dictionary = new PlainDerivedDictionary();
        var first = new object();
        var second = new object();
        dictionary[EntryKey] = first;
        if (!ReferenceEquals(dictionary[EntryKey], first))
        {
            return 1;
        }

        dictionary[EntryKey] = second;
        return dictionary.Count == 1 && ReferenceEquals(dictionary[EntryKey], second) ? Success : 1;
    }
}
