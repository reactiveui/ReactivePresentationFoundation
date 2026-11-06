// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography.Xml;
using System.Xml;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks WPF's distinction between null and empty part collections for custom-only signatures.</summary>
public sealed class SignatureCustomOnlyParityTests
{
    /// <summary>The disposable signing key size.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>Null parts reject signing, while empty parts produce a signature whose package manifest cannot be parsed.</summary>
    /// <param name="nullParts">Whether to pass a null part collection.</param>
    /// <returns>The asynchronous assertion operation.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CustomOnlySignaturePreservesPartCollectionDistinction(bool nullParts)
    {
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var manager = new PackageDigitalSignatureManager(package);
        var document = new XmlDocument { XmlResolver = null };
        document.LoadXml("<payload>custom</payload>");
        var signatureObject = new DataObject { Id = "custom", Data = document.ChildNodes };
        var reference = new Reference("#custom");
        if (nullParts)
        {
            await Assert.That(() => manager.Sign(null!, certificate, [], "customSignature", [signatureObject], [reference])).Throws<ArgumentException>();
            return;
        }

        var signature = manager.Sign([], certificate, [], "customSignature", [signatureObject], [reference]);
        await Assert.That(signature).IsNotNull();
        await Assert.That(() => signature.SignedParts).Throws<XmlException>();
        await Assert.That(() => signature.Verify(certificate)).Throws<XmlException>();
    }

    /// <summary>Creates a disposable self-signed certificate.</summary>
    /// <param name="rsa">The signing key.</param>
    /// <returns>The certificate containing the signing key.</returns>
    private static X509Certificate2 CreateCertificate(RSA rsa)
    {
        var request = new CertificateRequest("CN=SignatureCustomOnlyOracle", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return request.CreateSelfSigned(TimeProvider.System.GetUtcNow().AddDays(-1), TimeProvider.System.GetUtcNow().AddDays(1));
    }
}
