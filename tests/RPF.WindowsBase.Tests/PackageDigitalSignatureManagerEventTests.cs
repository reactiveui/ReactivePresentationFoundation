// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks signature collection changes made by verification event handlers.</summary>
public sealed class PackageDigitalSignatureManagerEventTests
{
    /// <summary>The RSA key size in bits.</summary>
    private const int KeySize = 2048;

    /// <summary>The callback count when each callback removes its current signature.</summary>
    private const int IndividualRemovalEventCount = 2;

    /// <summary>Matches WPF's live indexed traversal when a handler removes signatures.</summary>
    /// <param name="removeAll">Whether the callback removes every signature.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task VerifySignaturesAllowsRemovalFromFailureCallback(bool removeAll)
    {
        using var rsa = RSA.Create(KeySize);
        var request = new CertificateRequest("CN=RPF Signature Events", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        using var certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var partUri = new Uri("/event-payload.txt", UriKind.Relative);
        _ = package.CreatePart(partUri, "text/plain");
        var manager = new PackageDigitalSignatureManager(package);
        _ = manager.Sign([partUri], certificate);
        var middleSignature = manager.Sign([partUri], certificate);
        _ = manager.Sign([partUri], certificate);
        package.DeletePart(partUri);
        var eventCount = 0;
        manager.InvalidSignatureEvent += (_, args) =>
        {
            eventCount++;
            if (removeAll)
            {
                manager.RemoveAllSignatures();
            }
            else
            {
                manager.RemoveSignature(args.Signature.SignaturePart.Uri);
            }
        };

        await Assert.That(manager.VerifySignatures(false)).IsEqualTo(VerifyResult.ReferenceNotFound);
        await Assert.That(eventCount).IsEqualTo(removeAll ? 1 : IndividualRemovalEventCount);
        await Assert.That(manager.Signatures.Count).IsEqualTo(removeAll ? 0 : 1);
        if (removeAll)
        {
            return;
        }

        await Assert.That(manager.Signatures[0]).IsSameReferenceAs(middleSignature);
    }
}
