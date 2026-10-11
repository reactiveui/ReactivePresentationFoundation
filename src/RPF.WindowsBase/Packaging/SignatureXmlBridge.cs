// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace System.IO.Packaging;

/// <summary>Converts between the managed signature envelope and the <see cref="Signature"/> class of the WPF public API.</summary>
/// <remarks>
/// Only <see cref="PackageDigitalSignature.Signature"/> needs this: signing, verifying and reading a signature use
/// <see cref="SignatureEnvelope"/> and never create a <see cref="Signature"/>.
/// </remarks>
internal static class SignatureXmlBridge
{
    /// <summary>Creates the public signature object for an envelope.</summary>
    /// <param name="envelope">The signature envelope.</param>
    /// <returns>A mutable signature that holds the XML of the envelope.</returns>
    [RequiresUnreferencedCode("Signature.LoadXml creates the transforms and key information clauses it finds by algorithm name.")]
    [RequiresDynamicCode("Signature.LoadXml creates the transforms and key information clauses it finds by algorithm name.")]
    internal static Signature ToSignature(SignatureEnvelope envelope)
    {
        var signature = new Signature();
        signature.LoadXml(envelope.Root);
        return signature;
    }

    /// <summary>Gets the XML of a public signature object, keeping the declarations the envelope it came from inherited.</summary>
    /// <param name="signature">The signature object.</param>
    /// <param name="original">The envelope element that <paramref name="signature"/> was created from, or null.</param>
    /// <returns>The Signature element, in a new document.</returns>
    internal static XmlElement Export(Signature signature, XmlElement? original)
    {
        var root = signature.GetXml();

        // The element becomes the document element, so a whole-document reference selects it.
        _ = root.OwnerDocument.AppendChild(root);
        if (original is null)
        {
            return root;
        }

        foreach (XmlAttribute attribute in original.Attributes)
        {
            if ((attribute.NamespaceURI == SignatureCanonicalizer.XmlnsNamespace || attribute.NamespaceURI == SignatureCanonicalizer.XmlNamespace)
                && !root.HasAttribute(attribute.LocalName, attribute.NamespaceURI))
            {
                _ = root.SetAttributeNode((XmlAttribute)root.OwnerDocument.ImportNode(attribute, true));
            }
        }

        return root;
    }
}
