// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.

namespace System.Windows.Markup;

/// <summary>Implements WPF streaming XML markup compatibility preprocessing.</summary>
internal sealed partial class XmlCompatibilityReader
{
    /// <summary>Stores a namespace and element or attribute name from a compatibility directive.</summary>
    /// <param name="namespaceName">The namespace identifier.</param>
    /// <param name="itemName">The element or attribute name.</param>
    private readonly struct NamespaceElementPair(string namespaceName, string itemName)
    {
        /// <summary>Gets the namespace identifier.</summary>
        internal string NamespaceName { get; } = namespaceName;

        /// <summary>Gets the element or attribute name.</summary>
        internal string ItemName { get; } = itemName;
    }
}
