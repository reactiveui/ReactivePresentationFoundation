// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Signs, verifies and countersigns packages with reflection discovery off, as in a Native AOT application.</summary>
[NotInParallel]
public sealed class PackageSignatureWithoutReflectionTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The number of signatures after signing twice and countersigning.</summary>
    private const int SignatureCount = 3;

    /// <summary>The second signed part.</summary>
    private const string SecondPath = "/second.txt";

    /// <summary>A package is signed, countersigned, saved, reopened and verified without reading the native signature object.</summary>
    /// <param name="option">Where the certificate is embedded.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(CertificateEmbeddingOption.InCertificatePart)]
    [Arguments(CertificateEmbeddingOption.InSignaturePart)]
    [Arguments(CertificateEmbeddingOption.NotEmbedded)]
    public async Task SignVerifyAndCountersignWorkWhenReflectionIsOff(CertificateEmbeddingOption option)
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            await Assert.That(RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
            using var certificate = SignaturePackageTestSupport.CreateCertificate();
            var embedded = option != CertificateEmbeddingOption.NotEmbedded;
            await using var stream = new MemoryStream();
            using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
            {
                _ = package.CreatePart(SignaturePackageTestSupport.PayloadUri, SignaturePackageTestSupport.PayloadContentType);
                _ = package.CreatePart(new(SecondPath, UriKind.Relative), SignaturePackageTestSupport.PayloadContentType);
                var manager = new PackageDigitalSignatureManager(package) { CertificateOption = option };
                var first = manager.Sign([SignaturePackageTestSupport.PayloadUri], certificate);
                await Assert.That(first.Verify(certificate)).IsEqualTo(VerifyResult.Success);
                await Assert.That(first.Verify()).IsEqualTo(embedded ? VerifyResult.Success : VerifyResult.CertificateRequired);
                await Assert.That(first.Signer is null).IsEqualTo(!embedded);
                var second = manager.Sign([new(SecondPath, UriKind.Relative)], certificate);
                var counter = manager.Countersign(certificate);
                await Assert.That(counter.Verify(certificate)).IsEqualTo(VerifyResult.Success);
                await Assert.That(counter.SignedParts.Count).IsEqualTo(SignatureCount - 1);
                await Assert.That(counter.SignedParts.Contains(second.SignaturePart.Uri)).IsTrue();
                await Assert.That(manager.VerifySignatures(false)).IsEqualTo(embedded ? VerifyResult.Success : VerifyResult.CertificateRequired);
                await Assert.That(manager.Signatures.Count).IsEqualTo(SignatureCount);
            }

            await using var persisted = new MemoryStream(stream.ToArray());
            using var reopened = Package.Open(persisted, FileMode.Open, FileAccess.Read);
            var reopenedManager = new PackageDigitalSignatureManager(reopened);
            await Assert.That(reopenedManager.Signatures.Count).IsEqualTo(SignatureCount);
            foreach (var signature in reopenedManager.Signatures)
            {
                await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
                await Assert.That(signature.SignatureValue.Length).IsGreaterThan(0);
                await Assert.That(signature.CertificateEmbeddingOption).IsEqualTo(option);
            }

            if (option == CertificateEmbeddingOption.InSignaturePart)
            {
                await Assert.That(reopenedManager.Signatures[0].Signer!.GetRawCertData()).IsEquivalentTo(certificate.GetRawCertData());
            }
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, custom objects and references are signed, and the references receive their digests.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomObjectsAndReferencesWorkWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var certificate = SignaturePackageTestSupport.CreateCertificate();
            await using var stream = new MemoryStream();
            using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
            _ = package.CreatePart(SignaturePackageTestSupport.PayloadUri, SignaturePackageTestSupport.PayloadContentType);
            var document = new XmlDocument { PreserveWhitespace = true };
            document.LoadXml("<custom Id='c1'>text<!--comment--></custom>");
            var reference = new Reference("#customObject") { DigestMethod = SignatureAlgorithms.Sha256 };
            reference.AddTransform(new XmlDsigC14NWithCommentsTransform());
            var signature = new PackageDigitalSignatureManager(package).Sign(
                [SignaturePackageTestSupport.PayloadUri],
                certificate,
                null,
                "signatureId",
                [new DataObject { Id = "customObject", Data = document.ChildNodes }],
                [reference]);
            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            await Assert.That(reference.DigestValue!.Length).IsGreaterThan(0);
            using var key = certificate.GetRSAPublicKey()!;
            var verifier = new SignedXml();
            await using (var input = signature.SignaturePart.GetStream(FileMode.Open, FileAccess.Read))
            {
                var signed = new XmlDocument { PreserveWhitespace = true };
                signed.Load(input);
                verifier.LoadXml(signed.DocumentElement!);
            }

            await Assert.That(verifier.CheckSignature(key)).IsTrue();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, a changed signed part is detected on a reopened package.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangedPartIsDetectedWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var certificate = SignaturePackageTestSupport.CreateCertificate();
            var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate, CertificateEmbeddingOption.InSignaturePart);
            await using var stream = new MemoryStream(bytes);
            using var package = Package.Open(stream, FileMode.Open, FileAccess.ReadWrite);
            await using (var output = package.GetPart(SignaturePackageTestSupport.PayloadUri).GetStream(FileMode.Append, FileAccess.Write))
            {
                await output.WriteAsync("changed"u8.ToArray());
            }

            var signature = new PackageDigitalSignatureManager(package).Signatures[0];
            await Assert.That(signature.Verify()).IsEqualTo(VerifyResult.InvalidSignature);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Changes made to the native signature object are verified, and setting it persists them.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChangesToTheNativeSignatureAreVerified()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        await using var stream = new MemoryStream(bytes);
        using var package = Package.Open(stream, FileMode.Open, FileAccess.ReadWrite);
        var signature = new PackageDigitalSignatureManager(package).Signatures[0];
        var native = signature.Signature;
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        native.SignatureValue![0] ^= 1;
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.InvalidSignature);
        native.SignatureValue[0] ^= 1;
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        ((Reference)native.SignedInfo!.References[0]!).DigestValue![0] ^= 1;
        signature.Signature = native;
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.InvalidSignature);
        await Assert.That(signature.Signature.Id).IsEqualTo(native.Id);
    }

    /// <summary>The native signature object has the identifier of the signature element, and reading it leaves verification intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NativeSignatureHasTheIdOfTheSignatureElement()
    {
        using var certificate = SignaturePackageTestSupport.CreateCertificate();
        var bytes = SignaturePackageTestSupport.CreateManagerSignedPackage(certificate);
        await using var stream = new MemoryStream(bytes);
        using var package = Package.Open(stream, FileMode.Open, FileAccess.ReadWrite);
        var signature = new PackageDigitalSignatureManager(package).Signatures[0];
        var document = new XmlDocument { PreserveWhitespace = true };
        await using (var input = signature.SignaturePart.GetStream(FileMode.Open, FileAccess.Read))
        {
            document.Load(input);
        }

        await Assert.That(signature.Signature.Id).IsEqualTo(document.DocumentElement!.GetAttribute("Id"));
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
    }
}
