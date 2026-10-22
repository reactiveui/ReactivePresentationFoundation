// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography;
using System.Security.Cryptography.Pkcs;

namespace RPF.Signing.Tests;

/// <summary>Checks detached CMS interoperability and author/content binding.</summary>
public sealed class DetachedCmsSignatureTests
{
    /// <summary>Verifies SafeSign output independently with the platform CMS implementation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SignAsyncProducesDetachedSha256Signature()
    {
        using var provider = new FixtureSigningProvider();
        var author = await provider.GetCertificateAsync(CancellationToken.None);
        var content = "VSCE manifest fixture"u8.ToArray();
        var signature = await DetachedCmsSignature.SignAsync(content, provider, author);
        var cms = new SignedCms(new ContentInfo(content), detached: true);
        cms.Decode(signature);
        cms.CheckSignature(verifySignatureOnly: true);
        DetachedCmsSignature.Verify(content, signature, author.Certificate);
        await Assert.That(cms.Detached).IsTrue();
        await Assert.That(cms.SignerInfos.Count).IsEqualTo(1);
        await Assert.That(cms.SignerInfos[0].DigestAlgorithm.Value).IsEqualTo("2.16.840.1.101.3.4.2.1");
    }

    /// <summary>Rejects modified content, signature bytes or expected author certificates.</summary>
    /// <param name="scenario">The altered signature input.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("content")]
    [Arguments("signature")]
    [Arguments("author")]
    public async Task VerifyRejectsTampering(string scenario)
    {
        using var provider = new FixtureSigningProvider();
        using var other = new FixtureSigningProvider();
        var author = await provider.GetCertificateAsync(CancellationToken.None);
        var wrongAuthor = await other.GetCertificateAsync(CancellationToken.None);
        var content = "VSCE manifest fixture"u8.ToArray();
        var signature = await DetachedCmsSignature.SignAsync(content, provider, author);
        if (scenario == "content")
        {
            content[0] ^= 1;
        }
        else if (scenario == "signature")
        {
            signature[^1] ^= 1;
        }

        var expected = scenario == "author" ? wrongAuthor.Certificate : author.Certificate;
        await Assert.That(() => DetachedCmsSignature.Verify(content, signature, expected)).Throws<CryptographicException>();
    }

    /// <summary>Rejects a provider that signs with a key unrelated to its claimed certificate.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task SignAsyncRejectsProviderKeyMismatch()
    {
        using var provider = new FixtureSigningProvider();
        using var other = new FixtureSigningProvider();
        var wrongAuthor = await other.GetCertificateAsync(CancellationToken.None);
        await Assert.That(async () => await DetachedCmsSignature.SignAsync("manifest"u8.ToArray(), provider, wrongAuthor)).Throws<CryptographicException>();
    }
}
