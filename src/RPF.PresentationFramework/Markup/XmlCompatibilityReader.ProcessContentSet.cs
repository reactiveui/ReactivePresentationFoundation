// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.
namespace System.Windows.Markup;

/// <summary>Implements WPF streaming XML markup compatibility preprocessing.</summary>
internal sealed partial class XmlCompatibilityReader
{
    /// <summary>Tracks wildcard and named elements whose contents must be processed.</summary>
    /// <param name="namespaceName">The target namespace.</param>
    /// <param name="reader">The reader reporting errors.</param>
    private sealed class ProcessContentSet(string namespaceName, XmlCompatibilityReader reader)
    {
        /// <summary>The namespace to which the element names belong.</summary>
        private readonly string _namespaceName = namespaceName;

        /// <summary>The reader used to report compatibility errors.</summary>
        private readonly XmlCompatibilityReader _reader = reader;

        /// <summary>Whether the namespace wildcard has been declared.</summary>
        private bool _all;

        /// <summary>The explicitly declared element names, allocated only when needed.</summary>
        private HashSet<string>? _names;

        /// <summary>Determines whether an element's contents should be processed.</summary>
        /// <param name="elementName">The element name.</param>
        /// <returns>Whether the wildcard or an explicit declaration matches.</returns>
        public bool ShouldProcessContent(string elementName) => _all || _names?.Contains(elementName) == true;

        /// <summary>Declares one element name or the namespace wildcard.</summary>
        /// <param name="elementName">The element name or wildcard.</param>
        public void Add(string elementName)
        {
            if (ShouldProcessContent(elementName))
            {
                if (elementName == "*")
                {
                    _reader.Error(XmlCompatibilityMessages.XCRDuplicateWildcardProcessContent, _namespaceName);
                }
                else
                {
                    _reader.Error(XmlCompatibilityMessages.XCRDuplicateProcessContent, _namespaceName, elementName);
                }
            }

            if (elementName != "*")
            {
                _names ??= [];
                _ = _names.Add(elementName);
                return;
            }

            if (_names is not null)
            {
                _reader.Error(XmlCompatibilityMessages.XCRInvalidProcessContent, _namespaceName);
            }
            else
            {
                _all = true;
            }
        }
    }
}
