// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed under the MIT license. See the LICENSE file in the project root for full license information.
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Xaml;

#nullable disable annotations

namespace System.Windows.Baml2006;

/// <summary>Provides the shared schema context used for WPF XAML type metadata.</summary>
internal sealed class WpfSharedXamlSchemaContext : XamlSchemaContext
{
    /// <summary>The context-local cache of WPF type descriptors.</summary>
    private readonly ConcurrentDictionary<Type, XamlType> _types = new();

    /// <summary>Initializes a new instance of the <see cref="WpfSharedXamlSchemaContext"/> class.</summary>
    internal WpfSharedXamlSchemaContext()
        : base(new XamlSchemaContextSettings { SupportMarkupExtensionsWithDuplicateArity = true })
    {
    }

    /// <summary>Gets the process-wide shared WPF schema context.</summary>
    internal static WpfSharedXamlSchemaContext Instance { get; } = new();

    /// <summary>Gets the WPF descriptor for a CLR type.</summary>
    /// <param name="type">The CLR type to describe.</param>
    /// <returns>The cached WPF descriptor.</returns>
    public override XamlType GetXamlType(Type type)
    {
        ArgumentNullException.ThrowIfNull(type);
        RequireRuntimeType(type);
        return _types.GetOrAdd(type, CreateXamlType);
    }

    /// <summary>Rejects reflection type wrappers that can misrepresent a type's identity.</summary>
    /// <param name="type">The type supplied by the caller.</param>
    [SuppressMessage("Correctness", "SST2432", Justification = "WPF deliberately checks the runtime class of reflection Type objects to reject identity-spoofing wrappers.")]
    internal static void RequireRuntimeType(Type type)
    {
        if (typeof(object).GetType().IsAssignableFrom(type.GetType()))
        {
            return;
        }

        throw new ArgumentException("The type must be a runtime type.", nameof(type));
    }

    /// <summary>Resolves namespace names through the shared reflection namespace cache.</summary>
    /// <param name="xamlNamespace">The requested namespace.</param>
    /// <param name="name">The local type name.</param>
    /// <param name="typeArguments">The generic type arguments.</param>
    /// <returns>The shared descriptor, or null when resolution fails.</returns>
    internal XamlType GetXamlTypeInternal(string xamlNamespace, string name, params XamlType[] typeArguments)
        => GetXamlType(xamlNamespace, name, typeArguments);

    /// <summary>Creates a descriptor for a CLR type not yet present in the cache.</summary>
    /// <param name="type">The CLR type to describe.</param>
    /// <returns>A WPF-aware descriptor.</returns>
    private XamlType CreateXamlType(Type type)
    {
        return WpfKnownTypes.TryGetContentProperty(type, out string contentPropertyName)
            ? new WpfKnownType(type, this, contentPropertyName)
            : new WpfXamlType(type, this);
    }
}
