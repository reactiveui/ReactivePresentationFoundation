// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace RPF.Media.Tests;

/// <summary>Certificate handling shared by the loopback bitmap and profile servers.</summary>
internal static class BitmapTestTls
{
    /// <summary>Gets the server key storage mode supported by the platform TLS stack.</summary>
    private static X509KeyStorageFlags Storage => OperatingSystem.IsLinux() ? X509KeyStorageFlags.EphemeralKeySet : X509KeyStorageFlags.DefaultKeySet;

    /// <summary>Loads the optional trusted loopback certificate for an HTTPS test.</summary>
    /// <param name="https">Whether to use TLS.</param>
    /// <returns>The server certificate, or null for HTTP.</returns>
    internal static X509Certificate2? Load(bool https)
    {
        if (!https)
        {
            return null;
        }

        var path = Environment.GetEnvironmentVariable("RPF_HTTPS_TEST_CERTIFICATE");
        if (string.IsNullOrEmpty(path))
        {
            Skip.Test("An isolated, trusted HTTPS test certificate is required.");
            return null;
        }

        return X509CertificateLoader.LoadPkcs12FromFile(path, string.Empty, Storage);
    }

    /// <summary>Creates a fresh untrusted leaf with a matching IP address for certificate rejection tests.</summary>
    /// <returns>A server certificate whose issuer is absent from the trust store.</returns>
    internal static X509Certificate2 Untrusted()
    {
        const int KeySize = 2048;
        using var key = RSA.Create(KeySize);
        var request = new CertificateRequest("CN=127.0.0.1", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var names = new SubjectAlternativeNameBuilder();
        names.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(names.Build());
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, true));
        var now = TimeProvider.System.GetUtcNow();
        using var leaf = request.CreateSelfSigned(now.AddMinutes(-1), now.AddHours(1));
        return X509CertificateLoader.LoadPkcs12(leaf.Export(X509ContentType.Pfx), string.Empty, Storage);
    }

    /// <summary>Configures the listener without changing client certificate validation.</summary>
    /// <param name="certificate">The loopback server identity.</param>
    /// <returns>Options for platform negotiation or an explicit test server protocol.</returns>
    internal static SslServerAuthenticationOptions Options(X509Certificate2? certificate) => new()
    {
        ServerCertificate = certificate,
        EnabledSslProtocols = Enum.Parse<SslProtocols>(Environment.GetEnvironmentVariable("RPF_BITMAP_SERVER_PROTOCOL") ?? nameof(SslProtocols.None)),
    };
}
