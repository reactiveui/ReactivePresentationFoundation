// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace ResourceDictionaryCollections;

/// <summary>Uses the ordinary WPF resource collection contract without adapters.</summary>
public static class PublicCalls
{
    /// <summary>Checks the existing dictionary host independently of the collection getter.</summary>
    /// <returns>The host success marker.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int BaseDictionary()
    {
        var dictionary = new ResourceDictionary();
        var entry = new object();
        dictionary["entry"] = entry;
        return ReferenceEquals(dictionary["entry"], entry) ? 31 : 1;
    }

    /// <summary>Executes the real canonical getter and generic/non-generic collection mutations.</summary>
    /// <returns>The success marker when mutations preserve real resource lookup.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int CanonicalCollection()
    {
        var owner = new ResourceDictionary();
        Collection<ResourceDictionary> collection = owner.MergedDictionaries;
        ICollection<ResourceDictionary> generic = collection;
        IList untyped = collection;
        var first = new ResourceDictionary { ["entry"] = "first" };
        var last = new ResourceDictionary { ["entry"] = "last" };
        generic.Add(first);
        if (untyped.Add(last) != 1 || generic.IsReadOnly || untyped.IsReadOnly || untyped.IsFixedSize || collection.Count != 2 || !Equals(owner["entry"], "last")) return 1;
        collection[1] = first;
        if (!ReferenceEquals(collection[0], first) || !ReferenceEquals(collection[1], first) || !Equals(owner["entry"], "first")) return 1;
        collection[1] = last;
        if (!Equals(owner["entry"], "last")) return 1;
        if (!generic.Remove(last) || generic.Remove(last) || !Equals(owner["entry"], "first")) return 1;
        var copied = new ResourceDictionary[1];
        generic.CopyTo(copied, 0);
        if (!ReferenceEquals(copied[0], first) || !generic.Contains(first)) return 1;
        owner["entry"] = "local";
        if (!Equals(owner["entry"], "local")) return 1;
        generic.Clear();
        return collection.Count == 0 && ReferenceEquals(collection, owner.MergedDictionaries) ? 31 : 1;
    }

    /// <summary>Refreshes actual dynamic resources through canonical collection operations.</summary>
    /// <returns>The success marker when mutation invalidation reaches the consumer.</returns>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static int DynamicResourceMutation()
    {
        var target = new FrameworkElement();
        var first = new ResourceDictionary { ["width"] = 11d };
        var last = new ResourceDictionary { ["width"] = 22d };
        Collection<ResourceDictionary> collection = target.Resources.MergedDictionaries;
        target.SetResourceReference(FrameworkElement.WidthProperty, "width");
        collection.Add(first);
        if (target.Width != 11d) return 1;
        collection.Add(last);
        if (target.Width != 22d) return 1;
        collection.RemoveAt(1);
        if (target.Width != 11d) return 1;
        collection[0] = last;
        if (target.Width != 22d) return 1;
        collection.Clear();
        return double.IsNaN(target.Width) ? 31 : 1;
    }
}
