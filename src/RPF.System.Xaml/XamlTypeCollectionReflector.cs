// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

#nullable disable
using System.Collections;
using System.Reflection;
using System.Xaml.Schema;

namespace System.Xaml;

/// <summary>Shares collection classification and method selection with schema invokers.</summary>
internal static class XamlTypeCollectionReflector
{
    /// <summary>Stores the dictionary arity.</summary>
    private const int DictionaryArity = 2;

    /// <summary>Resolves the get kind.</summary>
    /// <param name = "type">The type.</param>
    /// <returns>The resolved metadata value.</returns>
    internal static XamlCollectionKind GetKind(Type type)
    {
        if (type.IsArray)
        {
            return XamlCollectionKind.Array;
        }

        if (GetEnumeratorMethod(type)is null)
        {
            return XamlCollectionKind.None;
        }

        if (typeof(IDictionary).IsAssignableFrom(type) || GenericInterfaces(type, typeof(IDictionary<,>)).Count > 0)
        {
            return XamlCollectionKind.Dictionary;
        }

        if (typeof(IList).IsAssignableFrom(type) || GenericInterfaces(type, typeof(ICollection<>)).Count > 0)
        {
            return XamlCollectionKind.Collection;
        }

        if (AddCandidates(type, DictionaryArity).Count > 0)
        {
            return XamlCollectionKind.Dictionary;
        }

        return AddCandidates(type, 1).Count > 0 ? XamlCollectionKind.Collection : XamlCollectionKind.None;
    }

    /// <summary>Resolves the get add method.</summary>
    /// <param name = "type">The type.</param>
    /// <param name = "kind">The kind.</param>
    /// <returns>The resolved metadata value.</returns>
    internal static MethodInfo GetAddMethod(Type type, XamlCollectionKind kind)
    {
        if (type is null || kind is XamlCollectionKind.None or XamlCollectionKind.Array)
        {
            return null;
        }

        var dictionary = kind == XamlCollectionKind.Dictionary;
        var count = dictionary ? DictionaryArity : 1;
        var interfaces = GenericInterfaces(type, dictionary ? typeof(IDictionary<,>) : typeof(ICollection<>));
        return interfaces.Count == 1
            ? RPF.XamlCollectionSchemaRegistry.GetPublicMethod(interfaces[0], "Add", interfaces[0].GetGenericArguments())
            : FindConcreteAdd(type, count, interfaces.Count);
    }

    /// <summary>Resolves the find add method.</summary>
    /// <param name = "collectionType">The collection type.</param>
    /// <param name = "itemType">The item type.</param>
    /// <returns>The resolved metadata value.</returns>
    internal static MethodInfo FindAddMethod(Type collectionType, Type itemType)
    {
        var method = RPF.XamlCollectionSchemaRegistry.GetMethod(collectionType, "Add", Flags(collectionType), [itemType]);
        return method is not null && Accessible(method) ? method : null;
    }

    /// <summary>Resolves the get enumerator method.</summary>
    /// <param name = "type">The type.</param>
    /// <returns>The resolved metadata value.</returns>
    internal static MethodInfo GetEnumeratorMethod(Type type)
    {
        if (type is null)
        {
            return null;
        }

        if (typeof(IEnumerable).IsAssignableFrom(type))
        {
            return typeof(IEnumerable).GetMethod(nameof(IEnumerable.GetEnumerator));
        }

        var method = RPF.XamlCollectionSchemaRegistry.GetMethod(type, "GetEnumerator", Flags(type), Type.EmptyTypes);
        return method is not null && Accessible(method) && typeof(IEnumerator).IsAssignableFrom(method.ReturnType) ? method : null;
    }

    /// <summary>Resolves the find concrete add.</summary>
    /// <param name = "type">The type.</param>
    /// <param name = "count">The count.</param>
    /// <param name = "interfaceCount">The interface count.</param>
    /// <returns>The resolved metadata value.</returns>
    private static MethodInfo FindConcreteAdd(Type type, int count, int interfaceCount)
    {
        var candidates = AddCandidates(type, count);
        if (candidates.Count == 1)
        {
            return candidates[0];
        }

        var nongeneric = count == DictionaryArity ? typeof(IDictionary) : typeof(IList);
        if (nongeneric.IsAssignableFrom(type))
        {
            return nongeneric.GetMethod("Add");
        }

        var args = count == DictionaryArity
            ? new[]
        {
            typeof(object),
            typeof(object)
        }
            : new[]
        {
            typeof(object)
        };
        var fallback = RPF.XamlCollectionSchemaRegistry.GetMethod(type, "Add", Flags(type), args);
        if (fallback is not null && Accessible(fallback))
        {
            return fallback;
        }

        if (candidates.Count <= 1 && interfaceCount <= 1)
        {
            return null;
        }

        throw new XamlSchemaException("The collection item type is ambiguous.");
    }

    /// <summary>Resolves the generic interfaces.</summary>
    /// <param name = "type">The type.</param>
    /// <param name = "definition">The definition.</param>
    /// <returns>The resolved metadata value.</returns>
    private static List<Type> GenericInterfaces(Type type, Type definition)
    {
        if (type.IsGenericType && type.GetGenericTypeDefinition() == definition)
        {
            return[type];
        }

        var result = new List<Type>();
        foreach (var item in RPF.XamlCollectionSchemaRegistry.GetInterfaces(type))
        {
            if (item.IsGenericType && item.GetGenericTypeDefinition() == definition)
            {
                result.Add(item);
            }
        }

        return result;
    }

    /// <summary>Resolves the add candidates.</summary>
    /// <param name = "type">The type.</param>
    /// <param name = "count">The count.</param>
    /// <returns>The resolved metadata value.</returns>
    private static List<MethodInfo> AddCandidates(Type type, int count)
    {
        var result = new List<MethodInfo>();
        foreach (var method in RPF.XamlCollectionSchemaRegistry.GetMethods(type, Flags(type)))
        {
            if (method.Name == "Add" && method.GetParameters().Length == count && Accessible(method))
            {
                result.Add(method);
            }
        }

        return result;
    }

    /// <summary>Resolves the flags.</summary>
    /// <param name = "type">The type.</param>
    /// <returns>The resolved metadata value.</returns>
    private static BindingFlags Flags(Type type) => BindingFlags.Instance | BindingFlags.Public | (type.IsVisible ? 0 : BindingFlags.NonPublic);

    /// <summary>Resolves the accessible.</summary>
    /// <param name = "method">The method.</param>
    /// <returns>The resolved metadata value.</returns>
    private static bool Accessible(MethodBase method) => method.IsPublic || method.IsAssembly || method.IsFamilyOrAssembly;
}
