// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks application certificate selection without displaying a dialog.</summary>
public class SignatureCertificateSelectorTests
{
    /// <summary>The RSA test key size.</summary>
    private const int RsaKeySize = 2048;

    /// <summary>The sample parent handle.</summary>
    private const int ParentHandle = 123;

    /// <summary>The configured selector takes precedence and receives the owner handle.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ConfiguredSelectorReceivesParentWindowAndReturnsCertificate()
    {
        using var rsa = RSA.Create(RsaKeySize);
        var request = new CertificateRequest("CN=selector test", rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var certificate = request.CreateSelfSigned(TimeProvider.System.GetUtcNow().AddDays(-1), TimeProvider.System.GetUtcNow().AddDays(1));
        var parent = new IntPtr(ParentHandle);
        var observed = IntPtr.Zero;
        var platformCalled = false;
        var result = SignatureCertificateSelector.Select(
            handle =>
            {
                observed = handle;
                return certificate;
            },
            _ =>
            {
                platformCalled = true;
                return null;
            },
            parent);
        await Assert.That(result).IsSameReferenceAs(certificate);
        await Assert.That(observed).IsEqualTo(parent);
        await Assert.That(platformCalled).IsFalse();
        certificate.Dispose();
    }

    /// <summary>A configured selector can cancel without invoking the platform selector.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ConfiguredSelectorCanCancel()
    {
        var platformCalled = false;
        var result = SignatureCertificateSelector.Select(
            static _ => null,
            _ =>
            {
                platformCalled = true;
                return null;
            },
            IntPtr.Zero);
        await Assert.That(result).IsNull();
        await Assert.That(platformCalled).IsFalse();
    }

    /// <summary>The platform selector receives the owner when no callback is configured.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task PlatformSelectorReceivesParentWindow()
    {
        var parent = new IntPtr(ParentHandle);
        var observed = IntPtr.Zero;
        var result = SignatureCertificateSelector.Select(
            null,
            handle =>
            {
                observed = handle;
                return null;
            },
            parent);
        await Assert.That(result).IsNull();
        await Assert.That(observed).IsEqualTo(parent);
    }

    /// <summary>Unsupported platforms require an application-provided selector.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task MissingSelectorThrowsClearException()
    {
        var exception = await Assert.That(static () => SignatureCertificateSelector.Select(null, null, IntPtr.Zero)).Throws<PlatformNotSupportedException>();
        await Assert.That(exception!.Message).Contains("CertificateSelector");
    }

    /// <summary>The real platform entry point uses the configured selector on every platform.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ConfiguredSelectorWorksThroughPlatformEntryPoint()
    {
        var observed = IntPtr.Zero;
        var parent = new IntPtr(ParentHandle);
        var result = SignatureCertificateSelector.Select(
            handle =>
            {
                observed = handle;
                return null;
            },
            parent);
        await Assert.That(result).IsNull();
        await Assert.That(observed).IsEqualTo(parent);
    }

    /// <summary>On non-Windows systems, an absent callback fails without opening a dialog.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NonWindowsRequiresConfiguredSelector()
    {
        if (OperatingSystem.IsWindows())
        {
            return;
        }

        var exception = await Assert.That(static () => SignatureCertificateSelector.Select(null, IntPtr.Zero)).Throws<PlatformNotSupportedException>();
        await Assert.That(exception!.Message).Contains("CertificateSelector");
    }
}
