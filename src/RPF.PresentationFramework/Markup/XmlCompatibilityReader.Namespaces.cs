// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.

using System.Xml;

namespace System.Windows.Markup;

/// <summary>Implements WPF streaming XML markup compatibility preprocessing.</summary>
internal sealed partial class XmlCompatibilityReader
{
    /// <summary>Replaces all future references of namespace URI 'oldNamespace' with 'newNamespace'.</summary>
    /// <param name="newNamespace">The namespace to subsume with.</param>
    /// <param name="oldNamespace">The namespace to be subsumed.</param>
    internal void DeclareNamespaceCompatibility(string newNamespace, string oldNamespace)
    {
        if (newNamespace != oldNamespace)
        {
            AddSubsumingNamespace(newNamespace);
            if (_namespaceMap.TryGetValue(newNamespace, out string? tempNamespace))
            {
                newNamespace = tempNamespace!;
            }

            if (IsSubsumingNamespace(oldNamespace))
            {
                List<string> keysToUpdate = [];
                foreach (KeyValuePair<string, string?> pair in _namespaceMap)
                {
                    if (pair.Value == oldNamespace)
                    {
                        keysToUpdate.Add(pair.Key);
                    }
                }

                foreach (string key in keysToUpdate)
                {
                    _namespaceMap[key] = newNamespace;
                }
            }
        }

        _namespaceMap[oldNamespace] = newNamespace;
    }

    /// <summary>Processes save reader position.</summary>
    private void SaveReaderPosition()
    {
        _inAttribute = (Reader.NodeType == XmlNodeType.Attribute);
        _currentName = Reader.Name;
    }

    /// <summary>Processes restore reader position.</summary>
    private void RestoreReaderPosition()
    {
        if (_inAttribute)
        {
            _ = Reader.MoveToAttribute(_currentName);
        }
        else
        {
            _ = Reader.MoveToElement();
        }
    }

    /// <summary>Retrieves the correctly mapped namespace from the namespace provided.</summary>
    /// <param name="namespaceName">The name of the namespace to retrieve the mapping of.</param>
    /// <returns>The name of the mapped namespace.</returns>
    private string GetMappedNamespace(string namespaceName) =>
        _namespaceMap.TryGetValue(namespaceName, out string? mappedNamespace)
            ? mappedNamespace ?? namespaceName
            : MapNewNamespace(namespaceName);

    /// <summary>
    /// Adds the namespace to the namespace map. The default is to map the namespace to itself. The namespace is mapped to the value returned by the
    /// callback, if a callback exists and the callback returns a subsuming namespace.
    /// </summary>
    /// <param name="namespaceName">The name of the namespace to be mapped.</param>
    /// <returns>The name of the mapped namespace.</returns>
    private string MapNewNamespace(string namespaceName)
    {
        if (_namespaceCallback is null)
        {
            return namespaceName;
        }

        if (!_namespaceCallback(namespaceName, out string mappedNamespace))
        {
            _namespaceMap[namespaceName] = null;
            return namespaceName;
        }

        AddKnownNamespace(namespaceName);
        if (string.IsNullOrEmpty(mappedNamespace) || namespaceName == mappedNamespace)
        {
            _namespaceMap[namespaceName] = namespaceName;
            return namespaceName;
        }

        if (!_namespaceMap.TryGetValue(mappedNamespace, out string? newestNamespace))
        {
            if (IsNamespaceKnown(mappedNamespace))
            {
                Error(XmlCompatibilityMessages.XCRCompatCycle, mappedNamespace);
            }

            newestNamespace = MapNewNamespace(mappedNamespace);
        }

        // A cached unsupported mapping can be null; retain WPF's subsequent argument behavior.
        DeclareNamespaceCompatibility(newestNamespace!, namespaceName);
        return newestNamespace!;
    }

    /// <summary>Used to determine whether a given namespace subsumes another namespace.</summary>
    /// <param name="namespaceName">The name of the namespace to be checked.</param>
    /// <returns>True if the namespace subsumes another namespace; false otherwise.</returns>
    private bool IsSubsumingNamespace(string namespaceName) => _subsumingNamespaces?.ContainsKey(namespaceName) == true;

    /// <summary>Used to specify that a namespace subsumes another namespace.</summary>
    /// <param name="namespaceName">The name of the namespace to be added.</param>
    private void AddSubsumingNamespace(string namespaceName)
    {
        (_subsumingNamespaces ??= [])[namespaceName] = null;
    }

    /// <summary>Used to determine whether a given namespace is known/supported.</summary>
    /// <param name="namespaceName">The name of the namespace to be checked.</param>
    /// <returns>True if the namespace is known/supported; false otherwise.</returns>
    private bool IsNamespaceKnown(string namespaceName) => _knownNamespaces?.ContainsKey(namespaceName) == true;

    /// <summary>Used to specify that a namespace is known or supported.</summary>
    /// <param name="namespaceName">The name of the namespace to be added.</param>
    private void AddKnownNamespace(string namespaceName)
    {
        (_knownNamespaces ??= [])[namespaceName] = null;
    }

    /// <summary>
    /// Used to determine whether a given namespace should be ignored. A namespace should be ignored if: EITHER a) the namespace is not known/supported
    /// and has been marked Ignorable OR b) the namespace is the markup-compatibility namespace.
    /// </summary>
    /// <param name="namespaceName">The name of the prefix to be checked.</param>
    /// <returns>True if the namespace should be ignored; false otherwise.</returns>
    private bool ShouldIgnoreNamespace(string namespaceName) =>
        IsNamespaceKnown(namespaceName) ? ReferenceEquals(namespaceName, CompatibilityUri) : Scope.CanIgnore(namespaceName);

    /// <summary>Breaks up a space-delineated string into namespace/element pairs.</summary>
    /// <param name="content">The string to be parsed.</param>
    /// <param name="callerContext">The calling element, used in case of an error.</param>
    /// <returns>The list of namespace/element pairs.</returns>
    private IEnumerable<NamespaceElementPair> ParseContentToNamespaceElementPair(string content, string callerContext)
    {
        foreach (string pair in content.Trim().Split(' '))
        {
            if (!string.IsNullOrEmpty(pair))
            {
                int colonIndex = pair.IndexOf(':');
                int length = pair.Length;
                if (colonIndex <= 0 || colonIndex >= length - 1 || colonIndex != pair.LastIndexOf(':'))
                {
                    Error(XmlCompatibilityMessages.XCRInvalidFormat, callerContext);
                }

                string prefix = pair[..colonIndex];
                string elementName = pair[(colonIndex + 1)..];
                string? namespaceName = LookupNamespace(prefix);
                if (namespaceName is null)
                {
                    Error(XmlCompatibilityMessages.XCRUndefinedPrefix, prefix);
                }
                else if (elementName != "*" && !IsName(elementName))
                {
                    Error(XmlCompatibilityMessages.XCRInvalidXMLName, pair);
                }
                else
                {
                    yield return new NamespaceElementPair(namespaceName, elementName);
                }
            }
        }
    }

    /// <summary>Converts a string of space-delineated prefixes into a list of namespaces.</summary>
    /// <param name="prefixes">The string to be parsed.</param>
    /// <returns>The list of namespace/element pairs.</returns>
    private IEnumerable<string> PrefixesToNamespaces(string prefixes)
    {
        foreach (string prefix in prefixes.Trim().Split(' '))
        {
            if (!string.IsNullOrEmpty(prefix))
            {
                string? namespaceUri = LookupNamespace(prefix);
                if (namespaceUri is null)
                {
                    Error(XmlCompatibilityMessages.XCRUndefinedPrefix, prefix);
                }
                else
                {
                    yield return namespaceUri;
                }
            }
        }
    }
}
