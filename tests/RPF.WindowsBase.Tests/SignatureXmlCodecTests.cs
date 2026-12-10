// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Text;
using System.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises OPC signature envelopes against the platform XML signature implementation.</summary>
public sealed class SignatureXmlCodecTests
{
    /// <summary>The RSA test key size.</summary>
    private const int KeySize = 2048;

    /// <summary>The identifier of the test signature.</summary>
    private const string TestSignatureId = "SignatureIdValue";

    /// <summary>The name of the signature value element.</summary>
    private const string SignatureValueName = "SignatureValue";

    /// <summary>Native XML signatures verify, and a changed signature value or digest is detected.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NativeSignatureRoundTripsAndDetectsTampering()
    {
        using var key = RSA.Create(KeySize);
        var native = CreateNative(key);
        native.ComputeSignature();
        var xml = native.GetXml().OuterXml;
        var envelope = Parse(xml);
        await Assert.That(SignatureXmlCodec.Verify(envelope, key)).IsTrue();
        await using var output = new MemoryStream();
        SignatureXmlCodec.Serialize(output, envelope);
        output.Position = 0;
        await Assert.That(SignatureXmlCodec.Verify(SignatureXmlCodec.Parse(output), key)).IsTrue();
        await Assert.That(SignatureXmlCodec.Verify(Parse(FlipFirstByte(xml, SignatureValueName)), key)).IsFalse();
        await Assert.That(SignatureXmlCodec.Verify(Parse(FlipFirstByte(xml, "DigestValue")), key)).IsFalse();
    }

    /// <summary>Explicit signing produces a signature accepted by SignedXml, including additional objects.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ExplicitSigningInteroperatesWithNativeVerifier()
    {
        using var key = RSA.Create(KeySize);
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml("<extra Id='extra'>text<!--comment--></extra>");
        var reference = new Reference("#custom") { DigestMethod = SignatureAlgorithms.Sha256 };
        reference.AddTransform(new XmlDsigC14NWithCommentsTransform());
        var envelope = CreateEnvelope([new DataObject { Id = "custom", Data = document.ChildNodes }], [reference]);
        SignatureXmlCodec.Sign(envelope, key);
        await Assert.That(SignatureXmlCodec.Verify(envelope, key)).IsTrue();
        var verifier = new SignedXml();
        verifier.LoadXml(envelope.Root);
        await Assert.That(verifier.CheckSignature(key)).IsTrue();
        await Assert.That(SignatureXmlCodec.GetPackageObject(envelope).GetAttribute("Id")).IsEqualTo(SignatureXmlCodec.PackageObjectId);
    }

    /// <summary>External references, unsupported transforms, ambiguous IDs, and DTDs fail explicitly.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RejectsUnsupportedAndAmbiguousReferences()
    {
        using var key = RSA.Create(KeySize);
        var external = CreateEnvelope([], [new("https://example.invalid/payload")]);
        await Assert.That(() => SignatureXmlCodec.Sign(external, key)).Throws<XmlException>();
        var enveloped = new Reference("#idPackageObject");
        enveloped.AddTransform(new XmlDsigEnvelopedSignatureTransform());
        await Assert.That(() => SignatureXmlCodec.Sign(CreateEnvelope([], [enveloped]), key)).Throws<XmlException>();
        var duplicate = CreateEnvelope([new DataObject { Id = SignatureXmlCodec.PackageObjectId }], []);
        await Assert.That(() => SignatureXmlCodec.Sign(duplicate, key)).Throws<XmlException>();
        await using var dtd = new MemoryStream("<!DOCTYPE Signature [<!ENTITY x 'payload'>]><Signature/>"u8.ToArray());
        await Assert.That(() => SignatureXmlCodec.Parse(dtd)).Throws<XmlException>();
    }

    /// <summary>Canonicalization carries inherited namespaces and xml attributes into the subtree.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task CanonicalizationPreservesContext()
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml("<root xmlns:p='urn:p' xml:lang='en'><child><!--comment--><p:item/></child></root>");
        var child = (XmlElement)document.DocumentElement!.FirstChild!;
        var bytes = SignatureXmlCodec.Canonicalize(child, SignatureManifest.Canonicalization);
        await Assert.That(Encoding.UTF8.GetString(bytes)).IsEqualTo("<child xmlns:p=\"urn:p\" xml:lang=\"en\"><p:item></p:item></child>");
        await Assert.That(Encoding.UTF8.GetString(SignatureXmlCodec.Canonicalize(child, SignatureManifest.CanonicalizationWithComments))).Contains("<!--comment-->");
        await Assert.That(() => SignatureXmlCodec.Canonicalize(child, "urn:unsupported")).Throws<XmlException>();
    }

    /// <summary>Root namespace declarations remain authenticated after parsing a native signature.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task PreservesAuthenticatedEnvelopeNamespaceContext()
    {
        using var key = RSA.Create(KeySize);
        var native = CreateNative(key);
        native.ComputeSignature();
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml(native.GetXml().OuterXml);
        document.DocumentElement!.SetAttribute("xmlns:unused", "urn:tampered");
        var envelope = Parse(document.OuterXml);
        var verifier = new SignedXml();
        verifier.LoadXml(document.DocumentElement);
        await Assert.That(verifier.CheckSignature(key)).IsFalse();
        await Assert.That(SignatureXmlCodec.Verify(envelope, key)).IsFalse();
        SignatureXmlCodec.Sign(envelope, key);
        await Assert.That(SignatureXmlCodec.Verify(envelope, key)).IsTrue();
        await using var output = new MemoryStream();
        SignatureXmlCodec.Serialize(output, envelope);
        output.Position = 0;
        var serialized = new XmlDocument { PreserveWhitespace = true };
        serialized.Load(output);
        verifier.LoadXml(serialized.DocumentElement!);
        await Assert.That(verifier.CheckSignature(key)).IsTrue();
    }

    /// <summary>XPointer references and reference dependencies use the native compatibility resolver.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SignsExtendedReferences()
    {
        using var key = RSA.Create(KeySize);
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml("<payload>custom<!--comment--></payload>");
        var envelope = CreateEnvelope(
            [new DataObject { Id = "custom", Data = document.ChildNodes }],
            [new("#xpointer(id('custom'))") { Id = "customReference", DigestMethod = SignatureAlgorithms.Sha256 }, new("#customReference") { DigestMethod = SignatureAlgorithms.Sha256 }]);
        SignatureXmlCodec.Sign(envelope, key);
        await Assert.That(SignatureXmlCodec.Verify(envelope, key)).IsTrue();
        var verifier = new SignedXml();
        verifier.LoadXml(envelope.Root);
        await Assert.That(verifier.CheckSignature(key)).IsTrue();
    }

    /// <summary>A reference to the whole document covers its own digest, so signing it is rejected.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RejectsWholeDocumentReferenceThatCoversItself()
    {
        using var key = RSA.Create(KeySize);
        var envelope = CreateEnvelope([], [new("#xpointer(/)") { DigestMethod = SignatureAlgorithms.Sha256 }]);
        await Assert.That(() => SignatureXmlCodec.Sign(envelope, key)).Throws<CryptographicException>();
    }

    /// <summary>Applications may register XML signature algorithms as they can with WPF SignedXml.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SupportsRegisteredSignatureAlgorithms()
    {
        const string algorithm = "urn:rpf-tests:rsa-sha256";
        CryptoConfig.AddAlgorithm(typeof(RegisteredRsaSha256), algorithm);
        using var key = RSA.Create(KeySize);
        var envelope = CreateEnvelope([], []);
        envelope.SetSignatureMethod(algorithm);
        SignatureXmlCodec.Sign(envelope, key);
        await Assert.That(SignatureXmlCodec.Verify(envelope, key)).IsTrue();
        var changed = new XmlDocument { PreserveWhitespace = true };
        changed.LoadXml(envelope.Root.OuterXml);
        changed.DocumentElement!.SetAttribute("xmlns:unused", "urn:changed");
        var parsed = Parse(changed.OuterXml);
        await Assert.That(SignatureXmlCodec.Verify(parsed, key)).IsFalse();
        SignatureXmlCodec.Sign(parsed, key);
        await Assert.That(SignatureXmlCodec.Verify(parsed, key)).IsTrue();
        await Assert.That(SignatureXmlCodec.Verify(Parse(FlipFirstByte(envelope.Root.OuterXml, SignatureValueName)), key)).IsFalse();
    }

    /// <summary>Creates an unsigned OPC signature envelope with the SHA-256 and RSA SHA-256 algorithms.</summary>
    /// <param name="objects">The additional objects.</param>
    /// <param name="references">The references to the additional objects.</param>
    /// <returns>The envelope.</returns>
    private static SignatureEnvelope CreateEnvelope(IReadOnlyList<DataObject> objects, IReadOnlyList<Reference> references)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml("<root xmlns:ds='http://www.w3.org/2000/09/xmldsig#'><ds:Manifest/><ds:SignatureProperties/></root>");
        var envelope = SignatureEnvelope.Create(
            TestSignatureId,
            (XmlElement)document.DocumentElement!.FirstChild!,
            (XmlElement)document.DocumentElement.LastChild!,
            SignatureAlgorithms.Sha256,
            objects,
            references,
            null);
        envelope.SetSignatureMethod(SignatureAlgorithms.RsaSha256);
        return envelope;
    }

    /// <summary>Creates an OPC signature template for SignedXml, to compare with the managed code.</summary>
    /// <param name="key">The test signing key.</param>
    /// <returns>The signature template.</returns>
    private static SignedXml CreateNative(RSA key)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml("<root xmlns:ds='http://www.w3.org/2000/09/xmldsig#'><ds:Manifest/><ds:SignatureProperties/></root>");
        var native = new SignedXml { SigningKey = key };
        native.Signature.Id = TestSignatureId;
        native.SignedInfo!.SignatureMethod = SignatureAlgorithms.RsaSha256;
        native.AddObject(SignaturePackageTestSupport.CreatePackageObject((XmlElement)document.DocumentElement!.FirstChild!, (XmlElement)document.DocumentElement.LastChild!));
        native.AddReference(new($"#{SignatureXmlCodec.PackageObjectId}") { DigestMethod = SignatureAlgorithms.Sha256, Type = $"{SignatureManifest.Namespace}Object" });
        return native;
    }

    /// <summary>Reads a signature envelope from XML text.</summary>
    /// <param name="xml">The signature XML.</param>
    /// <returns>The envelope.</returns>
    private static SignatureEnvelope Parse(string xml)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(xml));
        return SignatureXmlCodec.Parse(stream);
    }

    /// <summary>Changes the first byte of the base64 value of the first element with a name.</summary>
    /// <param name="xml">The signature XML.</param>
    /// <param name="name">The element name.</param>
    /// <returns>The changed XML.</returns>
    private static string FlipFirstByte(string xml, string name)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml(xml);
        var element = (XmlElement)document.GetElementsByTagName(name, SignatureManifest.Namespace)[0]!;
        var value = Convert.FromBase64String(element.InnerText);
        value[0] ^= 1;
        element.InnerText = Convert.ToBase64String(value);
        return document.OuterXml;
    }

    /// <summary>A registered algorithm with the ordinary RSA-SHA256 wire representation.</summary>
    public sealed class RegisteredRsaSha256 : SignatureDescription
    {
        /// <summary>Initializes a new instance of the <see cref="RegisteredRsaSha256"/> class.</summary>
        public RegisteredRsaSha256() => KeyAlgorithm = typeof(RSA).AssemblyQualifiedName;

        /// <inheritdoc/>
        public override HashAlgorithm CreateDigest() => SHA256.Create();

        /// <inheritdoc/>
        public override AsymmetricSignatureFormatter CreateFormatter(AsymmetricAlgorithm key)
        {
            var formatter = new RSAPKCS1SignatureFormatter(key);
            formatter.SetHashAlgorithm(nameof(SHA256));
            return formatter;
        }

        /// <inheritdoc/>
        public override AsymmetricSignatureDeformatter CreateDeformatter(AsymmetricAlgorithm key)
        {
            var formatter = new RSAPKCS1SignatureDeformatter(key);
            formatter.SetHashAlgorithm(nameof(SHA256));
            return formatter;
        }
    }
}
