// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that package signatures work without reflection discovery or dynamic code, as in a Native AOT application.</summary>
[NotInParallel]
public sealed class PackageSignatureReflectionSwitchTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The size in bits of the test signing key.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>The part the tests sign.</summary>
    private const string PayloadPath = "/payload";

    /// <summary>With reflection discovery off, a part is signed and the signature verifies, also after reopening the package.</summary>
    /// <param name="digest">The digest algorithm of the manager.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(SignatureAlgorithms.Sha1)]
    [Arguments(SignatureAlgorithms.Sha256)]
    [Arguments(SignatureAlgorithms.Sha384)]
    [Arguments(SignatureAlgorithms.Sha512)]
    public async Task SigningAndVerifyingWorkWhenReflectionIsOff(string digest)
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var rsa = RSA.Create(RsaKeySize);
            using var certificate = CreateCertificate(rsa);
            await using var stream = new MemoryStream();
            using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
            {
                var part = CreatePayload(package);
                var signature = new PackageDigitalSignatureManager(package) { HashAlgorithm = digest }.Sign([part.Uri], certificate);
                await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            }

            await using var persisted = new MemoryStream(stream.ToArray());
            using var reopened = Package.Open(persisted, FileMode.Open, FileAccess.Read);
            var manager = new PackageDigitalSignatureManager(reopened);
            await Assert.That(manager.Signatures[0].Signature.SignedInfo!.References.Count).IsEqualTo(1);
            await Assert.That(manager.VerifySignatures(false)).IsEqualTo(VerifyResult.Success);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, relationship selections and custom objects with XPointer references are signed and verified.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RelationshipsAndCustomObjectsWorkWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var rsa = RSA.Create(RsaKeySize);
            using var certificate = CreateCertificate(rsa);
            await using var stream = new MemoryStream();
            using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
            var part = CreatePayload(package);
            var relationship = package.CreateRelationship(part.Uri, TargetMode.Internal, "urn:test:payload", "rPayload");
            var document = new System.Xml.XmlDocument { PreserveWhitespace = true };
            document.LoadXml("<custom Id='c1'>text<!--comment--></custom>");
            var data = new DataObject { Id = "customObject", Data = document.ChildNodes };
            var selector = new PackageRelationshipSelector(new("/", UriKind.Relative), PackageRelationshipSelectorType.Id, relationship.Id);
            var signature = new PackageDigitalSignatureManager(package).Sign(
                [part.Uri],
                certificate,
                [selector],
                "signatureId",
                [data],
                [new("#xpointer(id('customObject'))") { DigestMethod = SignatureAlgorithms.Sha256 }, new("#customObject") { DigestMethod = SignatureAlgorithms.Sha256 }]);
            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            await Assert.That(signature.SignedRelationshipSelectors.Count).IsEqualTo(1);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, an elliptic-curve key signs and its signature verifies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EcdsaSigningWorksWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var request = new CertificateRequest("CN=Ecdsa switch fixture", ecdsa, HashAlgorithmName.SHA256);
            var now = TimeProvider.System.GetUtcNow();
            using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
            await using var stream = new MemoryStream();
            using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
            var part = CreatePayload(package);
            var signature = new PackageDigitalSignatureManager(package).Sign([part.Uri], certificate);
            await Assert.That(signature.Signature.SignedInfo!.SignatureMethod).IsEqualTo(SignatureAlgorithms.EcdsaSha256);
            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            await Assert.That(signature.Verify()).IsEqualTo(VerifyResult.Success);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, an algorithm RPF does not implement reports that it is not supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnknownAlgorithmsAreNotSupportedWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var rsa = RSA.Create(RsaKeySize);
            await Assert.That(() => SignatureAlgorithms.Sign("urn:rpf:unknown-signature", rsa, "data"u8)).Throws<NotSupportedException>();
            await Assert.That(() => SignatureAlgorithms.Verify("urn:rpf:unknown-signature", rsa, "data"u8, "signature"u8)).Throws<NotSupportedException>();
            await Assert.That(static () => SignatureAlgorithms.ComputeDigest("urn:rpf:unknown-digest", "data"u8)).Throws<NotSupportedException>();
            await Assert.That(static () => SignatureAlgorithms.VerifyDigest("urn:rpf:unknown-digest", "data"u8, "digest"u8)).Throws<NotSupportedException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Adds the part that the tests sign.</summary>
    /// <param name="package">The package.</param>
    /// <returns>The new part.</returns>
    private static PackagePart CreatePayload(Package package) => package.CreatePart(new(PayloadPath, UriKind.Relative), "text/plain");

    /// <summary>Creates a self-signed certificate for the test package.</summary>
    /// <param name="key">The signing key.</param>
    /// <returns>The certificate.</returns>
    private static X509Certificate2 CreateCertificate(RSA key)
    {
        var request = new CertificateRequest("CN=Reflection switch fixture", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        return request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
    }
}
