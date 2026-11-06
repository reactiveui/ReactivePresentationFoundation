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

    /// <summary>Native XML signatures verify and changes to their exposed state are observed.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task NativeSignatureRoundTripsAndDetectsTampering()
    {
        using var key = RSA.Create(KeySize);
        var native = CreateNative(key);
        native.ComputeSignature();
        await using var source = new MemoryStream(Encoding.UTF8.GetBytes(native.GetXml().OuterXml));
        var signature = SignatureXmlCodec.Parse(source);
        await Assert.That(SignatureXmlCodec.Verify(signature, key)).IsTrue();
        await using var output = new MemoryStream();
        SignatureXmlCodec.Serialize(output, signature);
        output.Position = 0;
        await Assert.That(SignatureXmlCodec.Verify(SignatureXmlCodec.Parse(output), key)).IsTrue();
        signature.SignatureValue![0] ^= 1;
        await Assert.That(SignatureXmlCodec.Verify(signature, key)).IsFalse();
        signature.SignatureValue[0] ^= 1;
        ((Reference)signature.SignedInfo!.References[0]!).DigestValue![0] ^= 1;
        await Assert.That(SignatureXmlCodec.Verify(signature, key)).IsFalse();
    }

    /// <summary>Explicit signing produces a signature accepted by SignedXml, including additional objects.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task ExplicitSigningInteroperatesWithNativeVerifier()
    {
        using var key = RSA.Create(KeySize);
        var native = CreateNative(key);
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml("<extra Id='extra'>text<!--comment--></extra>");
        native.AddObject(new DataObject { Id = "custom", Data = document.ChildNodes });
        var reference = new Reference("#custom") { DigestMethod = SignatureAlgorithms.Sha256 };
        reference.AddTransform(new XmlDsigC14NWithCommentsTransform());
        native.AddReference(reference);
        SignatureXmlCodec.Sign(native.Signature, key);
        await Assert.That(SignatureXmlCodec.Verify(native.Signature, key)).IsTrue();
        var verifier = new SignedXml();
        verifier.LoadXml(native.Signature.GetXml());
        await Assert.That(verifier.CheckSignature(key)).IsTrue();
        await Assert.That(SignatureXmlCodec.GetPackageObject(native.Signature).GetAttribute("Id")).IsEqualTo(SignatureXmlCodec.PackageObjectId);
    }

    /// <summary>External references, unsupported transforms, ambiguous IDs, and DTDs fail explicitly.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task RejectsUnsupportedAndAmbiguousReferences()
    {
        using var key = RSA.Create(KeySize);
        var native = CreateNative(key);
        native.AddReference(new("https://example.invalid/payload"));
        await Assert.That(() => SignatureXmlCodec.Sign(native.Signature, key)).Throws<XmlException>();
        native = CreateNative(key);
        ((Reference)native.SignedInfo!.References[0]!).AddTransform(new XmlDsigEnvelopedSignatureTransform());
        await Assert.That(() => SignatureXmlCodec.Sign(native.Signature, key)).Throws<XmlException>();
        native = CreateNative(key);
        native.AddObject(new DataObject { Id = SignatureXmlCodec.PackageObjectId });
        await Assert.That(() => SignatureXmlCodec.Sign(native.Signature, key)).Throws<XmlException>();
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

    /// <summary>Root namespace declarations remain authenticated after parsing the native Signature object.</summary>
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
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(document.OuterXml));
        var signature = SignatureXmlCodec.Parse(stream);
        var verifier = new SignedXml();
        verifier.LoadXml(document.DocumentElement);
        await Assert.That(verifier.CheckSignature(key)).IsFalse();
        await Assert.That(SignatureXmlCodec.Verify(signature, key)).IsFalse();
        SignatureXmlCodec.Sign(signature, key);
        await Assert.That(SignatureXmlCodec.Verify(signature, key)).IsTrue();
        await using var output = new MemoryStream();
        SignatureXmlCodec.Serialize(output, signature);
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
        var native = CreateNative(key);
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml("<payload>custom<!--comment--></payload>");
        native.AddObject(new DataObject { Id = "custom", Data = document.ChildNodes });
        native.AddReference(new("#xpointer(id('custom'))") { Id = "customReference", DigestMethod = SignatureAlgorithms.Sha256 });
        native.AddReference(new("#customReference") { DigestMethod = SignatureAlgorithms.Sha256 });
        SignatureXmlCodec.Sign(native.Signature, key);
        await Assert.That(SignatureXmlCodec.Verify(native.Signature, key)).IsTrue();
        var verifier = new SignedXml();
        verifier.LoadXml(native.Signature.GetXml());
        await Assert.That(verifier.CheckSignature(key)).IsTrue();
    }

    /// <summary>Applications may register XML signature algorithms as they can with WPF SignedXml.</summary>
    /// <returns>A task representing the test.</returns>
    [Test]
    public async Task SupportsRegisteredSignatureAlgorithms()
    {
        const string algorithm = "urn:rpf-tests:rsa-sha256";
        CryptoConfig.AddAlgorithm(typeof(RegisteredRsaSha256), algorithm);
        using var key = RSA.Create(KeySize);
        var native = CreateNative(key);
        native.SignedInfo!.SignatureMethod = algorithm;
        SignatureXmlCodec.Sign(native.Signature, key);
        await Assert.That(SignatureXmlCodec.Verify(native.Signature, key)).IsTrue();
        var envelope = new XmlDocument { PreserveWhitespace = true };
        envelope.LoadXml(native.Signature.GetXml().OuterXml);
        envelope.DocumentElement!.SetAttribute("xmlns:unused", "urn:changed");
        await using var stream = new MemoryStream(Encoding.UTF8.GetBytes(envelope.OuterXml));
        var changed = SignatureXmlCodec.Parse(stream);
        await Assert.That(SignatureXmlCodec.Verify(changed, key)).IsFalse();
        SignatureXmlCodec.Sign(changed, key);
        await Assert.That(SignatureXmlCodec.Verify(changed, key)).IsTrue();
        native.Signature.SignatureValue![0] ^= 1;
        await Assert.That(SignatureXmlCodec.Verify(native.Signature, key)).IsFalse();
    }

    /// <summary>Creates an OPC signature template for native interoperability checks.</summary>
    /// <param name="key">The test signing key.</param>
    /// <returns>The signature template.</returns>
    private static SignedXml CreateNative(RSA key)
    {
        var document = new XmlDocument { PreserveWhitespace = true };
        document.LoadXml("<root xmlns:ds='http://www.w3.org/2000/09/xmldsig#'><ds:Manifest/><ds:SignatureProperties/></root>");
        var native = new SignedXml { SigningKey = key };
        native.Signature.Id = "SignatureIdValue";
        native.SignedInfo!.SignatureMethod = SignatureAlgorithms.RsaSha256;
        native.AddObject(SignatureXmlCodec.CreatePackageObject((XmlElement)document.DocumentElement!.FirstChild!, (XmlElement)document.DocumentElement.LastChild!));
        native.AddReference(new($"#{SignatureXmlCodec.PackageObjectId}") { DigestMethod = SignatureAlgorithms.Sha256, Type = $"{SignatureManifest.Namespace}Object" });
        return native;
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
