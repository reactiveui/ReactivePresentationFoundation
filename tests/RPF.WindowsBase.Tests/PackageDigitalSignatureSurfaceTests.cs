// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.WindowsBase.Tests;

/// <summary>Tests the packaging digital signature public surface.</summary>
public sealed class PackageDigitalSignatureSurfaceTests
{
    /// <summary>The size in bits of the test signing keys.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>Verifies an externally supplied signed package and optional certificate.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task VerifyExternalInteropPackageWhenRequested()
    {
        var input = Environment.GetEnvironmentVariable("RPF_SIGNATURE_INTEROP_INPUT");
        if (string.IsNullOrWhiteSpace(input))
        {
            return;
        }

        var expectedText = Environment.GetEnvironmentVariable("RPF_SIGNATURE_INTEROP_EXPECTED") ?? nameof(VerifyResult.Success);
        var expected = Enum.Parse<VerifyResult>(expectedText, ignoreCase: true);
        using var package = Package.Open(input, FileMode.Open, FileAccess.Read);
        var manager = new PackageDigitalSignatureManager(package);
        await Assert.That(manager.IsSigned).IsTrue();
        await Assert.That(manager.Signatures.Count > 0).IsTrue();
        await Assert.That(manager.VerifySignatures(false)).IsEqualTo(expected);
        await Assert.That(manager.VerifySignatures(true)).IsEqualTo(expected);

        var certificatePath = Environment.GetEnvironmentVariable("RPF_SIGNATURE_INTEROP_CERTIFICATE");
        if (string.IsNullOrWhiteSpace(certificatePath))
        {
            return;
        }

        using var certificate = certificatePath.EndsWith(".pem", StringComparison.OrdinalIgnoreCase)
            ? X509Certificate2.CreateFromPem(await File.ReadAllTextAsync(certificatePath))
            : X509CertificateLoader.LoadCertificateFromFile(certificatePath);
        var explicitExpectedText = Environment.GetEnvironmentVariable("RPF_SIGNATURE_INTEROP_CERTIFICATE_EXPECTED") ?? expectedText;
        var explicitExpected = Enum.Parse<VerifyResult>(explicitExpectedText, ignoreCase: true);
        foreach (var signature in manager.Signatures)
        {
            await Assert.That(signature.Verify(certificate)).IsEqualTo(explicitExpected);
        }
    }

    /// <summary>Signs a sample package and optionally writes it for interoperability checks.</summary>
    /// <param name="name">The name used for the sample files.</param>
    /// <param name="hash">The signing hash algorithm URI.</param>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    [Arguments("sha256", "http://www.w3.org/2001/04/xmlenc#sha256")]
    [Arguments("sha1", "http://www.w3.org/2000/09/xmldsig#sha1")]
    public async Task PersistInteropSample(string name, string hash)
    {
        var output = Environment.GetEnvironmentVariable("RPF_SIGNATURE_ORACLE_OUTPUT");
        const int ValidityDays = 30;
        using var rsa = RSA.Create(RsaKeySize);
        var request = new CertificateRequest("CN=Disposable RPF Signature Oracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(ValidityDays));
        await using var stream = new MemoryStream();
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            var uri = new Uri("/payload.txt", UriKind.Relative);
            await using (var writer = new StreamWriter(package.CreatePart(uri, "text/plain").GetStream()))
            {
                await writer.WriteAsync("RPF interoperability payload");
            }

            var manager = new PackageDigitalSignatureManager(package) { HashAlgorithm = hash };
            var signature = manager.Sign([uri], certificate);
            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            var xml = signature.Signature;
            await Assert.That(signature.Signature).IsSameReferenceAs(xml);
            await Assert.That(() => signature.Signature = null!).Throws<ArgumentNullException>();
            signature.Signature = xml;
            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            if (output is not null)
            {
                _ = Directory.CreateDirectory(output);
                using var reader = new StreamReader(signature.SignaturePart.GetStream());
                await File.WriteAllTextAsync(Path.Combine(output, $"{name}-signature.xml"), await reader.ReadToEndAsync());
                await File.WriteAllTextAsync(Path.Combine(output, $"{name}-certificate.pem"), certificate.ExportCertificatePem());
                await File.WriteAllTextAsync(Path.Combine(output, $"{name}-private-key.pem"), rsa.ExportPkcs8PrivateKeyPem());
                await File.WriteAllBytesAsync(Path.Combine(output, $"{name}-certificate.pfx"), certificate.Export(X509ContentType.Pfx));
            }
        }

        if (output is null)
        {
            return;
        }

        await File.WriteAllBytesAsync(Path.Combine(output, $"{name}.zip"), stream.ToArray());
    }

    /// <summary>Verifies the defaults of a manager for an unsigned package.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task EmptyManagerDefaults()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var manager = new PackageDigitalSignatureManager(package);
        await Assert.That(manager.IsSigned).IsFalse();
        await Assert.That(manager.Signatures.Count).IsEqualTo(0);
        await Assert.That(manager.CertificateOption).IsEqualTo(CertificateEmbeddingOption.InCertificatePart);
        await Assert.That(manager.HashAlgorithm).IsEqualTo("http://www.w3.org/2001/04/xmlenc#sha256");
        await Assert.That(manager.TimeFormat).IsEqualTo("YYYY-MM-DDThh:mm:ss.sTZD");
        await Assert.That(manager.VerifySignatures(false)).IsEqualTo(VerifyResult.NotSigned);
        await Assert.That(manager.VerifySignatures(true)).IsEqualTo(VerifyResult.NotSigned);
        Uri absent = new("/absent.psdsxs", UriKind.Relative);
        await Assert.That(manager.GetSignature(absent)).IsNull();
        manager.RemoveSignature(absent);
        manager.RemoveAllSignatures();
        await Assert.That(package.GetParts()).IsEmpty();
    }

    /// <summary>Verifies argument validation for the manager and its properties.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task InvalidArguments()
    {
        const CertificateEmbeddingOption InvalidOption = (CertificateEmbeddingOption)42;
        await Assert.That(static () => new PackageDigitalSignatureManager(null!)).Throws<ArgumentNullException>();
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var manager = new PackageDigitalSignatureManager(package);
        await Assert.That(() => manager.GetSignature(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => manager.RemoveSignature(null!)).Throws<ArgumentNullException>();
        await Assert.That(() => manager.HashAlgorithm = null!).Throws<ArgumentNullException>();
        await Assert.That(() => manager.TimeFormat = null!).Throws<ArgumentNullException>();
        await Assert.That(() => manager.TimeFormat = "invalid").Throws<FormatException>();
        await Assert.That(() => manager.CertificateOption = InvalidOption).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Verifies signing, reopening, tampering detection, and removal.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignVerifyReopenAndRemove()
    {
        using var rsa = RSA.Create(RsaKeySize);
        var request = new CertificateRequest("CN=RPF Signature Oracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        await using var stream = new MemoryStream();
        Uri signatureUri;
        var partUri = new Uri("/payload.txt", UriKind.Relative);
        byte[] bytes;
        using (var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite))
        {
            var part = package.CreatePart(partUri, "text/plain");
            await using (var writer = new StreamWriter(part.GetStream()))
            {
                await writer.WriteAsync("signed payload");
            }

            var manager = new PackageDigitalSignatureManager(package);
            var signature = manager.Sign([partUri], certificate);
            signatureUri = signature.SignaturePart.Uri;
            await AssertSignedPackage(manager, signature, partUri, certificate);
            package.Flush();
        }

        bytes = stream.ToArray();

        await using var reopenedStream = new MemoryStream();
        await reopenedStream.WriteAsync(bytes);
        reopenedStream.Position = 0;
        using var reopened = Package.Open(reopenedStream, FileMode.Open, FileAccess.ReadWrite);
        var reopenedManager = new PackageDigitalSignatureManager(reopened);
        await Assert.That(reopenedManager.IsSigned).IsTrue();
        await Assert.That(reopenedManager.VerifySignatures(false)).IsEqualTo(VerifyResult.Success);
        await using (var writer = new StreamWriter(reopened.GetPart(partUri).GetStream(FileMode.Create, FileAccess.Write)))
        {
            await writer.WriteAsync("tampered payload");
        }

        SignatureVerificationEventArgs? invalid = null;
        object? sender = null;
        reopenedManager.InvalidSignatureEvent += (source, args) =>
        {
            sender = source;
            invalid = args;
        };
        await Assert.That(reopenedManager.VerifySignatures(false)).IsEqualTo(VerifyResult.InvalidSignature);
        await Assert.That(sender).IsSameReferenceAs(reopenedManager);
        await Assert.That(invalid).IsNotNull();
        await Assert.That(invalid!.VerifyResult).IsEqualTo(VerifyResult.InvalidSignature);
        await Assert.That(invalid.Signature).IsSameReferenceAs(reopenedManager.Signatures[0]);
        reopenedManager.RemoveSignature(signatureUri);
        await Assert.That(reopenedManager.IsSigned).IsFalse();
        await Assert.That(reopenedManager.Signatures.Count).IsEqualTo(0);
        await Assert.That(reopened.PartExists(partUri)).IsTrue();
        await Assert.That(reopened.PartExists(signatureUri)).IsFalse();
    }

    /// <summary>Checks the properties and verification of a new signature.</summary>
    /// <param name="manager">The signature manager.</param>
    /// <param name="signature">The newly created signature.</param>
    /// <param name="partUri">The signed part URI.</param>
    /// <param name="certificate">The signing certificate.</param>
    /// <returns>A task representing the asynchronous assertions.</returns>
    private static async Task AssertSignedPackage(PackageDigitalSignatureManager manager, PackageDigitalSignature signature, Uri partUri, X509Certificate2 certificate)
    {
        await Assert.That(manager.IsSigned).IsTrue();
        await Assert.That(manager.Signatures.Count).IsEqualTo(1);
        await Assert.That(manager.GetSignature(signature.SignaturePart.Uri)).IsSameReferenceAs(signature);
        await Assert.That(signature.SignedParts.Count).IsEqualTo(1);
        await Assert.That(signature.SignedParts[0]).IsEqualTo(partUri);
        await Assert.That(signature.SignedRelationshipSelectors.Count).IsEqualTo(0);
        await Assert.That(signature.CertificateEmbeddingOption).IsEqualTo(CertificateEmbeddingOption.InCertificatePart);
        await Assert.That(signature.Signer!.GetCertHashString()).IsEqualTo(certificate.GetCertHashString());
        await Assert.That(signature.SignatureValue.Length > 0).IsTrue();
        await Assert.That(signature.GetPartTransformList(partUri).Count).IsEqualTo(0);
        await Assert.That(signature.Signature).IsNotNull();
        await Assert.That(() => signature.Verify(null!)).Throws<ArgumentNullException>();
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        await Assert.That(manager.VerifySignatures(false)).IsEqualTo(VerifyResult.Success);
    }
}
