// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO;
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks that package signatures need reflection discovery, because the XML signature classes create algorithms by name.</summary>
[NotInParallel]
public sealed class PackageSignatureReflectionSwitchTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The size in bits of the test signing key.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>With reflection discovery on, a part is signed and the signature verifies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SigningAndVerifyingWorkWhenReflectionIsOn()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, true);
        try
        {
            using var rsa = RSA.Create(RsaKeySize);
            using var certificate = CreateCertificate(rsa);
            await using var stream = new MemoryStream();
            using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
            var part = CreatePayload(package);
            var signature = new PackageDigitalSignatureManager(package).Sign([part.Uri], certificate);

            await Assert.That(signature.Verify(certificate)).IsEqualTo(VerifyResult.Success);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, signing reports that it is not supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SigningIsNotSupportedWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            using var rsa = RSA.Create(RsaKeySize);
            using var certificate = CreateCertificate(rsa);
            await using var stream = new MemoryStream();
            using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
            var part = CreatePayload(package);
            var manager = new PackageDigitalSignatureManager(package);

            await Assert.That(() => manager.Sign([part.Uri], certificate)).Throws<NotSupportedException>();
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, reading a stored signature reports that it is not supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReadingASignatureIsNotSupportedWhenReflectionIsOff()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        using var rsa = RSA.Create(RsaKeySize);
        using var certificate = CreateCertificate(rsa);
        await using var stream = new MemoryStream();
        using var package = Package.Open(stream, FileMode.Create, FileAccess.ReadWrite);
        var part = CreatePayload(package);
        _ = new PackageDigitalSignatureManager(package).Sign([part.Uri], certificate);
        var stored = new PackageDigitalSignatureManager(package).Signatures[0];
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            await Assert.That(() => stored.Signature).Throws<NotSupportedException>();
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Adds the part that the tests sign.</summary>
    /// <param name="package">The package.</param>
    /// <returns>The new part.</returns>
    private static PackagePart CreatePayload(Package package) => package.CreatePart(new("/payload", UriKind.Relative), "text/plain");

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
