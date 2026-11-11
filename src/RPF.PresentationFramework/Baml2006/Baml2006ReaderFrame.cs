// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf Baml2006ReaderFrame. Licensed under the MIT license.
using System.Xaml;

namespace System.Windows.Baml2006;

/// <summary>Holds the state of one open element or implicit scope in a BAML stream.</summary>
internal sealed class Baml2006ReaderFrame
{
    /// <summary>The namespace declarations made on this frame, keyed by prefix.</summary>
    private readonly Dictionary<string, string> _namespaces = [];

    /// <summary>Initializes a new instance of the <see cref="Baml2006ReaderFrame"/> class.</summary>
    /// <param name="depth">The depth of the frame in the stack.</param>
    /// <param name="previous">The enclosing frame.</param>
    internal Baml2006ReaderFrame(int depth, Baml2006ReaderFrame? previous)
    {
        Depth = depth;
        Previous = previous;
    }

    /// <summary>Gets the depth of the frame; the base frame has depth zero.</summary>
    internal int Depth { get; }

    /// <summary>Gets the enclosing frame.</summary>
    internal Baml2006ReaderFrame? Previous { get; }

    /// <summary>Gets or sets the type of the open object.</summary>
    internal XamlType? XamlType { get; set; }

    /// <summary>Gets or sets the open member.</summary>
    internal XamlMember? Member { get; set; }

    /// <summary>Gets or sets the pending x:Key of the open object.</summary>
    internal Baml2006KeyRecord? Key { get; set; }

    /// <summary>Gets or sets the connection identifier to write when the object closes, or -1.</summary>
    internal int DelayedConnectionId { get; set; } = -1;

    /// <summary>Gets or sets the content property recorded for the open object.</summary>
    internal XamlMember? ContentProperty { get; set; }

    /// <summary>Gets or sets how the frame was created.</summary>
    internal Baml2006ReaderFrameFlags Flags { get; set; }

    /// <summary>Gets or sets a value indicating whether the frame holds deferred keyed content.</summary>
    internal bool IsDeferredContent { get; set; }

    /// <summary>Records a namespace declaration.</summary>
    /// <param name="prefix">The prefix.</param>
    /// <param name="xamlNamespace">The namespace.</param>
    internal void AddNamespace(string prefix, string xamlNamespace) => _namespaces[prefix] = xamlNamespace;

    /// <summary>Finds the prefix declared on this frame for a namespace.</summary>
    /// <param name="xamlNamespace">The namespace.</param>
    /// <param name="prefix">The prefix when found.</param>
    /// <returns>Whether the prefix was found.</returns>
    internal bool TryGetPrefixByNamespace(string xamlNamespace, out string prefix)
    {
        foreach (var pair in _namespaces)
        {
            if (pair.Value == xamlNamespace)
            {
                prefix = pair.Key;
                return true;
            }
        }

        prefix = string.Empty;
        return false;
    }
}
