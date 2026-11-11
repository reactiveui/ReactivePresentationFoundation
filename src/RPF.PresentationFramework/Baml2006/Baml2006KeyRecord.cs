// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Baml2006KeyRecord. Licensed under the MIT license.
using System.Xaml;

namespace System.Windows.Baml2006;

/// <summary>Holds a key of an entry in deferred BAML content.</summary>
internal sealed class Baml2006KeyRecord
{
    /// <summary>Initializes a new instance of the <see cref="Baml2006KeyRecord"/> class with a type key.</summary>
    /// <param name="keyType">The type key.</param>
    internal Baml2006KeyRecord(Type keyType) => KeyType = keyType;

    /// <summary>Initializes a new instance of the <see cref="Baml2006KeyRecord"/> class with a string key.</summary>
    /// <param name="keyString">The string key.</param>
    internal Baml2006KeyRecord(string keyString) => KeyString = keyString;

    /// <summary>Initializes a new instance of the <see cref="Baml2006KeyRecord"/> class with an element key.</summary>
    /// <param name="context">The schema context of the key node list.</param>
    internal Baml2006KeyRecord(XamlSchemaContext context) => KeyNodeList = new(context);

    /// <summary>Gets the string key, when the key is a string.</summary>
    internal string? KeyString { get; }

    /// <summary>Gets the type key, when the key is a type.</summary>
    internal Type? KeyType { get; }

    /// <summary>Gets the key nodes, when the key is an element.</summary>
    internal XamlNodeList? KeyNodeList { get; }

    /// <summary>Gets the static resources recorded for the entry; each is a static resource node list or optimized key.</summary>
    internal List<object> StaticResources { get; } = [];
}
