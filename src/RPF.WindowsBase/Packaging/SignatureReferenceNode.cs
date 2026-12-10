// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Xml;

namespace System.IO.Packaging;

/// <summary>A Reference element of the SignedInfo of a signature envelope.</summary>
internal sealed class SignatureReferenceNode
{
    /// <summary>Initializes a new instance of the <see cref="SignatureReferenceNode"/> class.</summary>
    /// <param name="element">The Reference element.</param>
    /// <param name="digestValueElement">The DigestValue child element.</param>
    /// <param name="uri">The URI attribute, or null.</param>
    /// <param name="digestMethod">The digest algorithm URI.</param>
    /// <param name="transforms">The algorithm URIs of the transforms, in order.</param>
    /// <param name="digestValue">The decoded digest.</param>
    internal SignatureReferenceNode(XmlElement element, XmlElement digestValueElement, string? uri, string digestMethod, string[] transforms, byte[] digestValue)
    {
        Element = element;
        DigestValueElement = digestValueElement;
        Uri = uri;
        DigestMethod = digestMethod;
        Transforms = transforms;
        DigestValue = digestValue;
    }

    /// <summary>Gets the Reference element.</summary>
    internal XmlElement Element { get; }

    /// <summary>Gets the DigestValue child element.</summary>
    internal XmlElement DigestValueElement { get; }

    /// <summary>Gets the URI attribute, or null.</summary>
    internal string? Uri { get; }

    /// <summary>Gets the digest algorithm URI.</summary>
    internal string DigestMethod { get; }

    /// <summary>Gets the algorithm URIs of the transforms, in order.</summary>
    internal string[] Transforms { get; }

    /// <summary>Gets the decoded digest.</summary>
    internal byte[] DigestValue { get; private set; }

    /// <summary>Sets the digest, in the element and in the decoded form.</summary>
    /// <param name="digest">The digest bytes.</param>
    internal void SetDigestValue(byte[] digest)
    {
        DigestValueElement.InnerText = Convert.ToBase64String(digest);
        DigestValue = digest;
    }
}
