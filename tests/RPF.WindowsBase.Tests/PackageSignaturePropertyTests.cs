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

/// <summary>Checks package property validation and persisted signature replacement.</summary>
public sealed class PackageSignaturePropertyTests
{
    /// <summary>The size in bits of the test signing keys.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>Checks property target validation before any cryptographic verification.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidTimeTargetIsRejected()
    {
        using var rsa = RSA.Create(RsaKeySize);
        var request = new CertificateRequest("CN=Property fixture", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        Uri partUri = new("/payload", UriKind.Relative);
        var part = package.CreatePart(partUri, "text/plain");
        var signature = new PackageDigitalSignatureManager(package).Sign([part.Uri], certificate);
        var native = signature.Signature;
        var packageObject = (DataObject)native.ObjectList[0]!;
        await Assert.That(packageObject.Id).IsEqualTo("idPackageObject");
        var element = packageObject.GetXml();
        var property = (XmlElement)element.GetElementsByTagName("SignatureProperty", SignedXml.XmlDsigNamespaceUrl)[0]!;
        property.SetAttribute("Target", "#other");
        var replacement = new DataObject();
        replacement.LoadXml(element);
        native.ObjectList.Clear();
        _ = native.ObjectList.Add(replacement);
        signature.Signature = native;
        await Assert.That(() => signature.SignedParts).Throws<XmlException>();
    }

    /// <summary>Checks that replacements reload persisted bytes rather than retain caller objects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignatureSetterReloadsPersistedValue()
    {
        using var rsa = RSA.Create(RsaKeySize);
        var request = new CertificateRequest("CN=Replacement fixture", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        Uri partUri = new("/payload", UriKind.Relative);
        var part = package.CreatePart(partUri, "text/plain");
        var signature = new PackageDigitalSignatureManager(package).Sign([part.Uri], certificate);
        var native = signature.Signature;
        signature.Signature = native;
        native.SignatureValue = [1];
        await Assert.That(signature.Signature).IsNotSameReferenceAs(native);
        await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
    }
}
