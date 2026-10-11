// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
// Licensed to the .NET Foundation under one or more agreements under the MIT license.

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Xml;

namespace System.Windows.Markup;

/// <summary>Implements WPF streaming XML markup compatibility preprocessing.</summary>
internal sealed partial class XmlCompatibilityReader
{
    /// <summary>Advances the reader to the next known namespace/attribute pair.</summary>
    /// <returns>True if a known namespace/attribute pair was found.</returns>
    private bool SkipToKnownAttribute()
    {
        bool result = true;
        while (result && ShouldIgnoreNamespace(NamespaceURI))
        {
            result = Reader.MoveToNextAttribute();
        }

        return result;
    }

    /// <summary>
    /// Scans the current element for compatibility attributes. Pushes a new scope onto the stack under the following conditions: 1) Ignorable or
    /// MustUnderstand attribute read 2) current element has not previously declared an Ignorable or MustUnderstand attribute However, if a last
    /// condition is not fulfilled, then the scope is popped off before the function returns 3) current element is not empty stores in
    /// _ignoredAttributeCount the number of attributes on the current element that should be ignored, for the sake of improving perf in
    /// attribute-related methods/properties.
    /// </summary>
    /// <param name="elementDepth">The depth of the Reader at the element currently being processed.</param>
    private void ScanForCompatibility(int elementDepth)
    {
        bool onAttribute = Reader.MoveToFirstAttribute();
        _ignoredAttributeCount = 0;
        if (!onAttribute)
        {
            return;
        }

        _attributePosition = 0;
        do
        {
            ScanCompatibilityAttribute(elementDepth);
            onAttribute = Reader.MoveToNextAttribute();
            _attributePosition++;
        }
        while (onAttribute);
        if (Scope.Depth == elementDepth)
        {
            Scope.Verify();
        }

        _ = Reader.MoveToElement();
    }

    /// <summary>Processes the current compatibility attribute and counts filtered attributes.</summary>
    /// <param name="elementDepth">The owning element's physical depth.</param>
    private void ScanCompatibilityAttribute(int elementDepth)
    {
        string namespaceName = NamespaceURI;
        if (!ShouldIgnoreNamespace(namespaceName))
        {
            return;
        }

        if (ReferenceEquals(namespaceName, CompatibilityUri))
        {
            string attributeName = Reader.LocalName;
            if (!_attributeHandler.TryGetValue(attributeName, out HandleAttributeCallback? callback))
            {
                Error(XmlCompatibilityMessages.XCRUnknownCompatAttrib, attributeName);
            }

            callback(elementDepth);
        }

        _ignoredAttributeCount++;
    }

    /// <summary>Pops a scope if the end of a compatibility region.</summary>
    /// <param name="elementDepth">The depth of the Reader at the element currently being processed.</param>
    private void ScanForEndCompatibility(int elementDepth)
    {
        if (elementDepth != Scope.Depth)
        {
            return;
        }

        PopScope();
    }

    /// <summary>Pushes a new scope onto the stack with a depth passed as an arg. PushScope does not push a scope if the top scope on the stack is not a lower depth.</summary>
    /// <param name="elementDepth">The depth of the Reader at the element currently being processed.</param>
    private void PushScope(int elementDepth)
    {
        if (Scope.Depth >= elementDepth)
        {
            return;
        }

        _compatibilityScope = new(Scope, elementDepth, this);
    }

    /// <summary>Pops a scope off the top of the stack. PopScope *always* pops, it does not check the depth before doing so.</summary>
    private void PopScope()
    {
        _compatibilityScope = Scope.Previous;
    }

    /// <summary>
    /// Handles mc:AlternateContent element a good way to think of AlternateContent blocks is as a switch/case statement. The AlternateContent tag is
    /// like switch, Choice is like case, and Fallback is like default.
    /// </summary>
    /// <param name="elementDepth">The depth of the Reader at the element currently being processed.</param>
    /// <param name="more">Returns whether the Reader has more to be read.</param>
    private void HandleAlternateContent(int elementDepth, ref bool more)
    {
        if (Scope.InAlternateContent)
        {
            Error(XmlCompatibilityMessages.Format(XmlCompatibilityMessages.XCRInvalidACChild, Reader.Name));
        }

        if (Reader.IsEmptyElement)
        {
            Error(XmlCompatibilityMessages.XCRChoiceNotFound);
        }

        ScanForCompatibility(elementDepth);
        PushScope(elementDepth);
        Scope.InAlternateContent = true;
        _depthOffset++;
        more = Reader.Read();
    }

    /// <summary>
    /// Handles mc:Choice element a good way to think of AlternateContent blocks is as a switch/case statement. The AlternateContent tag is like switch,
    /// Choice is like case, and Fallback is like default.
    /// </summary>
    /// <param name="elementDepth">The depth of the Reader at the element currently being processed.</param>
    /// <param name="more">Returns whether the Reader has more to be read.</param>
    private void HandleChoice(int elementDepth, ref bool more)
    {
        if (!Scope.InAlternateContent)
        {
            Error(XmlCompatibilityMessages.XCRChoiceOnlyInAC);
        }

        if (Scope.FallbackSeen)
        {
            Error(XmlCompatibilityMessages.XCRChoiceAfterFallback);
        }

        string? requiresValue = Reader.GetAttribute(Requires);
        if (requiresValue is null)
        {
            Error(XmlCompatibilityMessages.XCRRequiresAttribNotFound);
        }

        if (requiresValue.Length == 0)
        {
            Error(XmlCompatibilityMessages.XCRInvalidRequiresAttribute);
        }

        CompatibilityScope scope = Scope;
        ScanForCompatibility(elementDepth);
        ValidateChoiceAttributes();
        if (scope.ChoiceTaken)
        {
            ScanForEndCompatibility(elementDepth);
            Reader.Skip();
            return;
        }

        scope.ChoiceSeen = true;
        if (AreChoiceNamespacesKnown(requiresValue))
        {
            scope.ChoiceTaken = true;
            PushScope(elementDepth);
            _depthOffset++;
            more = Reader.Read();
            return;
        }

        ScanForEndCompatibility(elementDepth);
        Reader.Skip();
    }

    /// <summary>Rejects attributes other than the required Choice prefix list.</summary>
    private void ValidateChoiceAttributes()
    {
        if (AttributeCount == 1)
        {
            return;
        }

        _ = MoveToFirstAttribute();
        if (Reader.LocalName == Requires)
        {
            _ = MoveToNextAttribute();
        }

        string attributeName = Reader.LocalName;
        _ = MoveToElement();
        Error(XmlCompatibilityMessages.XCRInvalidAttribInElement, attributeName, Choice);
    }

    /// <summary>Checks the required prefix list, stopping at the first unknown namespace.</summary>
    /// <param name="requiresValue">The required namespace prefix list.</param>
    /// <returns>Whether every visited required namespace is known.</returns>
    private bool AreChoiceNamespacesKnown(string requiresValue)
    {
        bool somethingSeen = false;
        foreach (string namespaceUri in PrefixesToNamespaces(requiresValue))
        {
            somethingSeen = true;
            if (!IsNamespaceKnown(namespaceUri))
            {
                return false;
            }
        }

        VerifyChoiceHasNamespace(somethingSeen);
        return true;
    }

    /// <summary>Rejects a Choice whose Requires value contains no namespace prefixes.</summary>
    /// <param name="somethingSeen">Whether a namespace prefix was found.</param>
    private void VerifyChoiceHasNamespace(bool somethingSeen)
    {
        if (somethingSeen)
        {
            return;
        }

        Error(XmlCompatibilityMessages.XCRInvalidRequiresAttribute);
    }

    /// <summary>
    /// Handles mc:Fallback element a good way to think of AlternateContent blocks is as a switch/case statement. The AlternateContent tag is like
    /// switch, Choice is like case, and Fallback is like default.
    /// </summary>
    /// <param name="elementDepth">The depth of the Reader at the element currently being processed.</param>
    /// <param name="more">Returns whether the Reader has more to be read.</param>
    private void HandleFallback(int elementDepth, ref bool more)
    {
        if (!Scope.InAlternateContent)
        {
            Error(XmlCompatibilityMessages.XCRFallbackOnlyInAC);
        }

        if (!Scope.ChoiceSeen)
        {
            Error(XmlCompatibilityMessages.XCRChoiceNotFound);
        }

        if (Scope.FallbackSeen)
        {
            Error(XmlCompatibilityMessages.XCRMultipleFallbackFound);
        }

        Scope.FallbackSeen = true;
        bool choiceTaken = Scope.ChoiceTaken;
        ScanForCompatibility(elementDepth);
        if (AttributeCount != 0)
        {
            _ = MoveToFirstAttribute();
            string attributeName = Reader.LocalName;
            _ = MoveToElement();
            Error(XmlCompatibilityMessages.XCRInvalidAttribInElement, attributeName, Fallback);
        }

        if (choiceTaken)
        {
            ScanForEndCompatibility(elementDepth);
            Reader.Skip();
        }
        else
        {
            if (!Reader.IsEmptyElement)
            {
                PushScope(elementDepth);
                _depthOffset++;
            }

            more = Reader.Read();
        }
    }

    /// <summary>
    /// Handles mc:Ignorable="foo" attribute Ignorable is used to indicate that the namespace the prefix is mapped to can be ignored, i.e. when the
    /// namespace/element or namespace/attribute occurs it is not returned by the reader.
    /// </summary>
    /// <param name="elementDepth">The element depth.</param>
    private void HandleIgnorable(int elementDepth)
    {
        PushScope(elementDepth);
        foreach (string namespaceUri in PrefixesToNamespaces(Reader.Value))
        {
            Scope.Ignorable(namespaceUri);
        }

        if (_ignoredAttributeCount >= _attributePosition)
        {
            return;
        }

        _ignoredAttributeCount = 0;
        _ = Reader.MoveToFirstAttribute();
        for (int i = 0; i < _attributePosition; i++)
        {
            if (ShouldIgnoreNamespace(Reader.NamespaceURI))
            {
                _ignoredAttributeCount++;
            }

            _ = Reader.MoveToNextAttribute();
        }
    }

    /// <summary>
    /// Handles mc:MustUnderstand="foo" attribute MustUnderstand is used to indicate that the namespace the prefix is mapped to cannot be handled, and if
    /// it is not understood an exception is thrown.
    /// </summary>
    /// <param name="_">The unused owning element depth.</param>
    private void HandleMustUnderstand(int _)
    {
        foreach (string namespaceUri in PrefixesToNamespaces(Reader.Value))
        {
            if (!IsNamespaceKnown(namespaceUri))
            {
                Error(XmlCompatibilityMessages.XCRMustUnderstandFailed, namespaceUri);
            }
        }
    }

    /// <summary>
    /// Handles mc:ProcessContent="foo:bar" attribute ProcessContent is used to indicate that an ignorable namespace has some elements that should be
    /// skipped, but contain child elements that should be processed. The wildcard token ("foo:*") indicates that the children of any element in that
    /// namespace should be processed.
    /// </summary>
    /// <param name="elementDepth">The element depth.</param>
    private void HandleProcessContent(int elementDepth)
    {
        PushScope(elementDepth);
        foreach (NamespaceElementPair pair in ParseContentToNamespaceElementPair(Reader.Value, ProcessContent))
        {
            Scope.ProcessContent(pair.NamespaceName, pair.ItemName);
        }
    }

    /// <summary>Handles mc:PreserveElements="foo:bar" attribute functionality is supported, but not implemented.</summary>
    /// <param name="elementDepth">The element depth.</param>
    private void HandlePreserveElements(int elementDepth)
    {
        PushScope(elementDepth);
        foreach (NamespaceElementPair pair in ParseContentToNamespaceElementPair(Reader.Value, PreserveElements))
        {
            Scope.PreserveElement(pair.NamespaceName, pair.ItemName);
        }
    }

    /// <summary>Handles mc:PreserveAttributes="foo:bar" attribute functionality is supported, but not implemented.</summary>
    /// <param name="elementDepth">The element depth.</param>
    private void HandlePreserveAttributes(int elementDepth)
    {
        PushScope(elementDepth);
        foreach (NamespaceElementPair pair in ParseContentToNamespaceElementPair(Reader.Value, PreserveAttributes))
        {
            Scope.PreserveAttribute(pair.NamespaceName, pair.ItemName);
        }
    }

    /// <summary>Helper method to generate an exception.</summary>
    /// <param name="message">The message.</param>
    /// <param name="args">The args.</param>
    [DoesNotReturn]
    private void Error(string message, params object[] args)
    {
        IXmlLineInfo? info = Reader as IXmlLineInfo;
        throw new XmlException(string.Format(CultureInfo.InvariantCulture, message, args), null, info is null ? 1 : info.LineNumber, info is null ? 1 : info.LinePosition);
    }
}
