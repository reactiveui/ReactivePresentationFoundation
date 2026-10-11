// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.

using System.Diagnostics;

namespace System.Windows.Markup;

/// <summary>Implements WPF streaming XML markup compatibility preprocessing.</summary>
internal sealed partial class XmlCompatibilityReader
{
    /// <summary>Used to handle 'start element' tags. These are actually just called 'element' tags, the 'start' is just for clarity.</summary>
    /// <param name="more">Is set to true if there is the document contains more elements, false if the end of the document has been reached.</param>
    /// <returns>True if an element was read that should not be ignored false if the element read should be ignored or the end of document has been reached.</returns>
    private bool ReadStartElement(ref bool more)
    {
        int elementDepth = Reader.Depth;
        int depthOffset = _depthOffset;
        bool isEmpty = Reader.IsEmptyElement;
        string namespaceName = NamespaceURI;
        bool result = false;
        if (ReferenceEquals(namespaceName, CompatibilityUri))
        {
            string elementName = Reader.LocalName;
            if (!_elementHandler.TryGetValue(elementName, out HandleElementCallback? callback))
            {
                Error(XmlCompatibilityMessages.XCRUnknownCompatElement, elementName);
            }

            callback(elementDepth, ref more);
        }
        else
        {
            result = ReadOrdinaryStartElement(elementDepth, namespaceName, ref more);
        }

        if (isEmpty)
        {
            _isPreviousElementEmpty = true;
            _previousElementDepth = elementDepth;
            _depthOffset = depthOffset;
        }

        return result;
    }

    /// <summary>Processes a start element outside the markup compatibility namespace.</summary>
    /// <param name="elementDepth">The physical element depth.</param>
    /// <param name="namespaceName">The mapped element namespace.</param>
    /// <param name="more">Whether the source has more nodes.</param>
    /// <returns>Whether the current element is visible.</returns>
    private bool ReadOrdinaryStartElement(int elementDepth, string namespaceName, ref bool more)
    {
        ScanForCompatibility(elementDepth);
        if (!ShouldIgnoreNamespace(namespaceName))
        {
            if (Scope.InAlternateContent)
            {
                Error(XmlCompatibilityMessages.XCRInvalidACChild, Reader.Name);
            }

            return true;
        }

        if (Scope.ShouldProcessContent(namespaceName, Reader.LocalName))
        {
            if (Scope.Depth == elementDepth)
            {
                Scope.InProcessContent = true;
            }

            _depthOffset++;
            more = Reader.Read();
            return false;
        }

        ScanForEndCompatibility(elementDepth);
        Reader.Skip();
        return false;
    }

    /// <summary>Used to handle any end element tag.</summary>
    /// <param name="more">Is set to true if there is the document contains more elements, false if the end of the document has been reached.</param>
    /// <returns>True if an element was read that should not be ignored false if the element read should be ignored or the end of document has been reached.</returns>
    private bool ReadEndElement(ref bool more)
    {
        int elementDepth = Reader.Depth;
        string namespaceName = NamespaceURI;
        bool result = false;
        if (object.ReferenceEquals(namespaceName, CompatibilityUri))
        {
            string elementName = Reader.LocalName;
            if (ReferenceEquals(elementName, AlternateContent) && !Scope.ChoiceSeen)
            {
                Error(XmlCompatibilityMessages.XCRChoiceNotFound);
            }

            _depthOffset--;
            PopScope();
            more = Reader.Read();
        }
        else if (ShouldIgnoreNamespace(namespaceName))
        {
            Debug.Assert(Scope.ShouldProcessContent(namespaceName, Reader.LocalName), "An ignored end element must belong to a processed-content scope.");
            ScanForEndCompatibility(elementDepth);
            _depthOffset--;
            more = Reader.Read();
        }
        else
        {
            ScanForEndCompatibility(elementDepth);
            result = true;
        }

        return result;
    }
}
