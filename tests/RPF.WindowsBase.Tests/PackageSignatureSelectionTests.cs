// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.WindowsBase.Tests;

/// <summary>Tests certificate selection through package signing operations.</summary>
public sealed class PackageSignatureSelectionTests
{
    /// <summary>The test signing key size.</summary>
    private const int KeySize = 2048;

    /// <summary>The sample parent window handle.</summary>
    private const int ParentHandle = 123;

    /// <summary>The test part path.</summary>
    private const string PayloadPath = "/payload.txt";

    /// <summary>The test part content type.</summary>
    private const string PayloadContentType = "text/plain";

    /// <summary>The signature count after one countersignature.</summary>
    private const int CountersignedCount = 2;

    /// <summary>The signature count after two countersignatures.</summary>
    private const int TwiceCountersignedCount = 3;

    /// <summary>Signing uses the selected certificate and forwards the parent handle.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignSelectedCertificateCreatesValidSignature()
    {
        using var rsa = RSA.Create(KeySize);
        var certificate = CreateCertificate(rsa);
        try
        {
            await using var stream = new MemoryStream();
            using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
            var uri = new Uri(PayloadPath, UriKind.Relative);
            _ = package.CreatePart(uri, PayloadContentType);
            var parent = new IntPtr(ParentHandle);
            var observed = IntPtr.Zero;
            var calls = 0;
            var manager = new PackageDigitalSignatureManager(package)
            {
                ParentWindow = parent,
                CertificateSelector = handle =>
                {
                    calls++;
                    observed = handle;
                    return certificate;
                },
            };

            var signature = manager.Sign([uri]);

            await Assert.That(calls).IsEqualTo(1);
            await Assert.That(observed).IsEqualTo(parent);
            await Assert.That(signature).IsNotNull();
            await Assert.That(signature!.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            await Assert.That(manager.Signatures.Count).IsEqualTo(1);
            await Assert.That(signature.SignedParts.Contains(uri)).IsTrue();
        }
        finally
        {
            certificate.Dispose();
        }
    }

    /// <summary>Canceling certificate selection leaves an unsigned package unchanged.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task SignCanceledSelectionDoesNotCreateSignature()
    {
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri(PayloadPath, UriKind.Relative);
        _ = package.CreatePart(uri, PayloadContentType);
        var calls = 0;
        var manager = new PackageDigitalSignatureManager(package)
        {
            CertificateSelector = _ =>
            {
                calls++;
                return null;
            },
        };

        var signature = manager.Sign([uri]);

        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(signature).IsNull();
        await Assert.That(manager.IsSigned).IsFalse();
        await Assert.That(manager.Signatures.Count).IsEqualTo(0);
    }

    /// <summary>Countersigning uses the selected certificate and signs the existing signature.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CountersignSelectedCertificateCreatesValidCountersignature()
    {
        using var rsa = RSA.Create(KeySize);
        var certificate = CreateCertificate(rsa);
        try
        {
            await using var stream = new MemoryStream();
            using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
            var uri = new Uri(PayloadPath, UriKind.Relative);
            _ = package.CreatePart(uri, PayloadContentType);
            var parent = new IntPtr(ParentHandle);
            var observed = IntPtr.Zero;
            var calls = 0;
            var manager = new PackageDigitalSignatureManager(package)
            {
                ParentWindow = parent,
                CertificateSelector = handle =>
                {
                    calls++;
                    observed = handle;
                    return certificate;
                },
            };
            var original = manager.Sign([uri], certificate);

            var counter = manager.Countersign();

            await Assert.That(calls).IsEqualTo(1);
            await Assert.That(observed).IsEqualTo(parent);
            await Assert.That(counter).IsNotNull();
            await Assert.That(counter!.Verify(certificate)).IsEqualTo(VerifyResult.Success);
            await Assert.That(counter.SignedParts.Contains(original.SignaturePart.Uri)).IsTrue();
            await Assert.That(manager.Signatures.Count).IsEqualTo(CountersignedCount);
        }
        finally
        {
            certificate.Dispose();
        }
    }

    /// <summary>Canceling countersigning preserves the existing signature.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task CountersignCanceledSelectionPreservesExistingSignature()
    {
        using var rsa = RSA.Create(KeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri(PayloadPath, UriKind.Relative);
        _ = package.CreatePart(uri, PayloadContentType);
        var calls = 0;
        var manager = new PackageDigitalSignatureManager(package)
        {
            CertificateSelector = _ =>
            {
                calls++;
                return null;
            },
        };
        var original = manager.Sign([uri], certificate);

        var counter = manager.Countersign();

        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(counter).IsNull();
        await Assert.That(manager.Signatures.Count).IsEqualTo(1);
        await Assert.That(manager.Signatures[0]).IsSameReferenceAs(original);
        await Assert.That(original.Verify(certificate)).IsEqualTo(VerifyResult.Success);
    }

    /// <summary>Explicit certificate overloads do not invoke the configured selector.</summary>
    /// <returns>A task representing the asynchronous test.</returns>
    [Test]
    public async Task ExplicitCertificateDoesNotInvokeSelector()
    {
        using var rsa = RSA.Create(KeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var uri = new Uri(PayloadPath, UriKind.Relative);
        _ = package.CreatePart(uri, PayloadContentType);
        var calls = 0;
        var manager = new PackageDigitalSignatureManager(package)
        {
            CertificateSelector = _ =>
            {
                calls++;
                return null;
            },
        };

        var original = manager.Sign([uri], certificate);
        var counter = manager.Countersign(certificate);
        var selectedCounter = manager.Countersign(certificate, [original.SignaturePart.Uri]);

        await Assert.That(calls).IsEqualTo(0);
        await Assert.That(original.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        await Assert.That(counter.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        await Assert.That(selectedCounter.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        await Assert.That(manager.Signatures.Count).IsEqualTo(TwiceCountersignedCount);
    }

    /// <summary>Creates a self-signed certificate with a private key.</summary>
    /// <param name="rsa">The key for the certificate.</param>
    /// <returns>The disposable signing certificate.</returns>
    private static X509Certificate2 CreateCertificate(RSA rsa)
    {
        var request = new CertificateRequest("CN=Package selector test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        return request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
    }
}
