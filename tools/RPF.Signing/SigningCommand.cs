// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Security.Cryptography.X509Certificates;
using Refit;
using SafeSign.Providers.Certum;
using SafeSign.Signing;

namespace RPF.Signing;

/// <summary>Connects the existing plugin release protocol to SafeSign's managed provider.</summary>
internal static class SigningCommand
{
    /// <summary>Dispatches a signature operation after validating its argument shape.</summary>
    /// <param name="arguments">The operation and file paths.</param>
    /// <returns>The signature operation.</returns>
    internal static async Task ExecuteAsync(string[] arguments)
    {
        if (arguments is ["self-test-sign", var manifest, var cms, var inputZip, var outputZip, var fixtureCertificate])
        {
            using var fixture = new FixtureSigningProvider();
            var certificate = await fixture.GetCertificateAsync(CancellationToken.None);
            await File.WriteAllTextAsync(fixtureCertificate, certificate.Certificate.ExportCertificatePem());
            await File.WriteAllBytesAsync(cms, await DetachedCmsSignature.SignAsync(await File.ReadAllBytesAsync(manifest), fixture, certificate));
            await JetBrainsZipSignature.SignAsync(inputZip, outputZip, fixture, certificate);
            return;
        }

        if (arguments is ["verify-cms", var content, var signature, var author])
        {
            using var certificate = ReadAuthor(author);
            DetachedCmsSignature.Verify(await File.ReadAllBytesAsync(content), await File.ReadAllBytesAsync(signature), certificate);
            return;
        }

        if (arguments is ["verify-zip", var zip, var zipAuthor])
        {
            using var certificate = ReadAuthor(zipAuthor);
            JetBrainsZipSignature.Verify(zip, certificate);
            return;
        }

        if (arguments is not ["sign-cms" or "sign-zip", _, _, _])
        {
            throw new ArgumentException("Expected sign-cms/sign-zip input output certificate, verify-cms content signature certificate, verify-zip archive certificate, or self-test-sign paths.");
        }

        await SignAsync(arguments);
    }

    /// <summary>Signs through the pinned Certum author using SafeSign's cloud provider.</summary>
    /// <param name="arguments">The validated operation and paths.</param>
    /// <returns>The completed signature operation.</returns>
    private static async Task SignAsync(string[] arguments)
    {
        var fingerprint = Required("CERTUM_CERT_FINGERPRINT");
        var provider = new CertumSimplySignProvider(
            new RefitSettings(),
            new CertumOptions
            {
                Email = Required("CERTUM_USER_ID"),
                TotpSecret = Required("CERTUM_OTP_URI"),
                CertificateFingerprint = fingerprint,
            },
            TimeProvider.System);
        var identity = await provider.GetCertificateAsync(CancellationToken.None);
        try
        {
            SigningCertificates.Validate(identity.Certificate, fingerprint);
            foreach (var issuer in identity.Chain)
            {
                SigningCertificates.ValidateLifetime(issuer);
            }

            await File.WriteAllTextAsync(arguments[3], identity.Certificate.ExportCertificatePem());
            if (arguments[0] == "sign-cms")
            {
                await File.WriteAllBytesAsync(arguments[2], await DetachedCmsSignature.SignAsync(await File.ReadAllBytesAsync(arguments[1]), provider, identity));
            }
            else
            {
                await JetBrainsZipSignature.SignAsync(arguments[1], arguments[2], provider, identity);
            }
        }
        finally
        {
            identity.Certificate.Dispose();
            foreach (var issuer in identity.Chain)
            {
                issuer.Dispose();
            }
        }
    }

    /// <summary>Reads the public author certificate and enforces its configured identity.</summary>
    /// <param name="path">The public PEM certificate.</param>
    /// <returns>The validated certificate owned by the caller.</returns>
    private static X509Certificate2 ReadAuthor(string path)
    {
        var certificate = X509Certificate2.CreateFromPem(File.ReadAllText(path));
        try
        {
            SigningCertificates.Validate(certificate, Required("CERTUM_CERT_FINGERPRINT"));
            return certificate;
        }
        catch
        {
            certificate.Dispose();
            throw;
        }
    }

    /// <summary>Reads a credential without including its value in diagnostics.</summary>
    /// <param name="name">The environment variable name.</param>
    /// <returns>The nonempty value.</returns>
    private static string Required(string name) => Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"Required environment variable {name} is missing.");
}
