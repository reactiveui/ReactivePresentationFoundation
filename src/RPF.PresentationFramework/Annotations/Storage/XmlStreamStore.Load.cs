// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Annotations/Storage/XmlStreamStore.cs.
using System.Windows.Markup;
using System.Xml;
using System.Xml.XPath;

namespace System.Windows.Annotations.Storage;

/// <summary>The loading of the stream into the XML document of the store.</summary>
public sealed partial class XmlStreamStore
{
    /// <summary>The XML of a store that has no content: the root element with the core and base namespace prefixes.</summary>
    private const string EmptyStoreXml =
        $"<?xml version=\"1.0\" encoding=\"utf-8\"?> <{AnnotationXml.CorePrefix}:Annotations "
        + $"xmlns:{AnnotationXml.CorePrefix}=\"{AnnotationXml.CoreNamespace}\" xmlns:{AnnotationXml.BasePrefix}=\"{AnnotationXml.BaseNamespace}\" />";

    /// <summary>Checks that the known namespaces contain no null or duplicated namespace.</summary>
    /// <param name="knownNamespaces">The namespaces to check, which may be null.</param>
    private static void CheckKnownNamespaces(IDictionary<Uri, IList<Uri>>? knownNamespaces)
    {
        if (knownNamespaces is null)
        {
            return;
        }

        HashSet<string> all = [];
        foreach (var predefined in PredefinedNamespaces)
        {
            _ = all.Add(predefined.ToString());
        }

        foreach (var known in knownNamespaces.Keys)
        {
            AddUnique(all, known, nameof(knownNamespaces));
        }

        foreach (var compatible in knownNamespaces.Values)
        {
            if (compatible is null)
            {
                continue;
            }

            foreach (var name in compatible)
            {
                AddUnique(all, name, nameof(knownNamespaces));
            }
        }
    }

    /// <summary>Adds a namespace to a set, rejecting null and duplicated values.</summary>
    /// <param name="all">The set.</param>
    /// <param name="name">The namespace.</param>
    /// <param name="parameterName">The parameter name for the exception.</param>
    private static void AddUnique(HashSet<string> all, Uri? name, string parameterName)
    {
        if (name is null)
        {
            throw new ArgumentException("A namespace is null.", parameterName);
        }

        if (all.Add(name.ToString()))
        {
            return;
        }

        throw new ArgumentException("A namespace is duplicated.", parameterName);
    }

    /// <summary>Declares the namespaces that a known namespace is compatible with.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="knownNamespaces">The known namespaces and the old namespaces that they replace.</param>
    private static void DeclareCompatibility(XmlCompatibilityReader reader, IDictionary<Uri, IList<Uri>>? knownNamespaces)
    {
        if (knownNamespaces is null)
        {
            return;
        }

        foreach (var item in knownNamespaces)
        {
            if (item.Value is null)
            {
                continue;
            }

            foreach (var name in item.Value)
            {
                reader.DeclareNamespaceCompatibility(item.Key.ToString(), name.ToString());
            }
        }
    }

    /// <summary>Gets the namespaces that the compatibility reader supports: the predefined ones and the registered ones.</summary>
    /// <param name="knownNamespaces">The registered namespaces, which may be null.</param>
    /// <returns>The supported namespaces.</returns>
    private static List<string> GetSupportedNamespaces(IDictionary<Uri, IList<Uri>>? knownNamespaces)
    {
        List<string> supported = [];
        foreach (var predefined in PredefinedNamespaces)
        {
            supported.Add(predefined.ToString());
        }

        if (knownNamespaces is null)
        {
            return supported;
        }

        foreach (var known in knownNamespaces.Keys)
        {
            supported.Add(known.ToString());
        }

        return supported;
    }

    /// <summary>Loads the stream into the document, or creates the document of an empty store.</summary>
    /// <param name="knownNamespaces">The known namespaces and the old namespaces that they replace, or null.</param>
    private void LoadStream(IDictionary<Uri, IList<Uri>>? knownNamespaces)
    {
        CheckKnownNamespaces(knownNamespaces);
        _document = new() { PreserveWhitespace = false };
        if (_stream!.Length == 0)
        {
            _document.LoadXml(EmptyStoreXml);
        }
        else
        {
            // WPF reads the stream from its current position; a caller that reopens a stream it wrote rewinds it first.
            _ignoredNamespaces.Clear();
            using var baseReader = XmlReader.Create(_stream, new() { DtdProcessing = DtdProcessing.Prohibit, CloseInput = false });
            using var reader = new XmlCompatibilityReader(baseReader, IsXmlNamespaceSupported, GetSupportedNamespaces(knownNamespaces));
            DeclareCompatibility(reader, knownNamespaces);
            _document.Load(reader);
        }

        _namespaceManager = new(_document.NameTable);
        _namespaceManager.AddNamespace(AnnotationXml.CorePrefix, AnnotationXml.CoreNamespace);
        _namespaceManager.AddNamespace(AnnotationXml.BasePrefix, AnnotationXml.BaseNamespace);
        var iterator = _document.CreateNavigator()!.Select($"//{AnnotationXml.CorePrefix}:Annotations", _namespaceManager);
        if (iterator.Count != 1 || !iterator.MoveNext())
        {
            throw new XmlException("The stream does not contain exactly one annotations element.");
        }

        _rootNavigator = iterator.Current!.Clone();
    }

    /// <summary>Records a namespace that the store does not know as ignored, and reports that it is not supported.</summary>
    /// <param name="xmlNamespace">The namespace.</param>
    /// <param name="newXmlNamespace">The replacement namespace, which is never given.</param>
    /// <returns>False.</returns>
    private bool IsXmlNamespaceSupported(string xmlNamespace, out string newXmlNamespace)
    {
        newXmlNamespace = null!;
        if (string.IsNullOrEmpty(xmlNamespace))
        {
            return false;
        }

        if (!Uri.IsWellFormedUriString(xmlNamespace, UriKind.RelativeOrAbsolute))
        {
            throw new ArgumentException($"The namespace '{xmlNamespace}' is not a valid URI.", nameof(xmlNamespace));
        }

        Uri namespaceUri = new(xmlNamespace, UriKind.RelativeOrAbsolute);
        if (_ignoredNamespaces.Contains(namespaceUri))
        {
            return false;
        }

        _ignoredNamespaces.Add(namespaceUri);
        return false;
    }
}
