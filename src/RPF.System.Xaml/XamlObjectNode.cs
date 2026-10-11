// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Xaml;

#nullable disable annotations

/// <summary>Retains one object-reader node and its original CLR instance.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Performance", "PSH1005:Implement equality members for structs", Justification = "Nodes are an ordered transport and are never compared or hashed.")]
internal readonly struct XamlObjectNode
{
    /// <summary>Initializes a new instance of the <see cref="XamlObjectNode"/> struct.</summary>
    /// <param name="kind">The node kind.</param>
    /// <param name="payload">The namespace, type, member, or value.</param>
    /// <param name="instance">The original instance for a start-object node.</param>
    internal XamlObjectNode(XamlNodeType kind, object payload = null, object instance = null)
    {
        Kind = kind;
        Payload = payload;
        Instance = instance;
    }

    /// <summary>Gets the public node kind.</summary>
    internal XamlNodeType Kind { get; }

    /// <summary>Gets the node's descriptor or scalar payload.</summary>
    internal object Payload { get; }

    /// <summary>Gets the original CLR instance.</summary>
    internal object Instance { get; }
}
