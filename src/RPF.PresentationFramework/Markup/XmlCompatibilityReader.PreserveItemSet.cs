// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
namespace System.Windows.Markup;

/// <summary>Implements WPF streaming XML markup compatibility preprocessing.</summary>
internal sealed partial class XmlCompatibilityReader
{
    /// <summary>Tracks wildcard and named items that markup compatibility must preserve.</summary>
    /// <param name="namespaceName">The target namespace.</param>
    /// <param name="reader">The reader reporting errors.</param>
    private sealed class PreserveItemSet(string namespaceName, XmlCompatibilityReader reader)
    {
        /// <summary>The namespace to which the names belong.</summary>
        private readonly string _namespaceName = namespaceName;

        /// <summary>The reader used to report compatibility errors.</summary>
        private readonly XmlCompatibilityReader _reader = reader;

        /// <summary>Whether the namespace wildcard has been declared.</summary>
        private bool _all;

        /// <summary>The explicitly declared names, allocated only when needed.</summary>
        private Dictionary<string, string>? _names;

        /// <summary>Declares one item name or the namespace wildcard.</summary>
        /// <param name="itemName">The item name or wildcard.</param>
        public void Add(string itemName)
        {
            if (ShouldPreserveItem(itemName))
            {
                if (itemName == "*")
                {
                    _reader.Error(XmlCompatibilityMessages.XCRDuplicateWildcardPreserve, _namespaceName);
                }
                else
                {
                    _reader.Error(XmlCompatibilityMessages.XCRDuplicatePreserve, itemName, _namespaceName);
                }
            }

            if (itemName != "*")
            {
                _names ??= [];
                _names.Add(itemName, itemName);
                return;
            }

            if (_names is not null)
            {
                _reader.Error(XmlCompatibilityMessages.XCRInvalidPreserve, _namespaceName);
            }
            else
            {
                _all = true;
            }
        }

        /// <summary>Determines whether an item should be preserved.</summary>
        /// <param name="itemName">The item name.</param>
        /// <returns>Whether the wildcard or an explicit declaration matches.</returns>
        private bool ShouldPreserveItem(string itemName) => _all || _names?.ContainsKey(itemName) == true;
    }
}
