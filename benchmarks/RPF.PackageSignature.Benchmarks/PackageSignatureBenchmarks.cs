// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Engines;

namespace RPF.PackageSignature.Benchmarks;

/// <summary>Signs, countersigns and verifies packages through the public package signature manager.</summary>
[Config(typeof(SignatureBenchmarkConfig))]
public class PackageSignatureBenchmarks : IDisposable
{
    /// <summary>The size in bits of the signing key.</summary>
    private const int KeySize = 2048;

    /// <summary>The content type of the signed parts.</summary>
    private const string PartContentType = "text/plain";

    /// <summary>The text of each signed part.</summary>
    private const string PartText = "package signature benchmark payload";

    /// <summary>The consumer of the results, so that the measured calls are not removed.</summary>
    private readonly Consumer _consumer = new();

    /// <summary>The signing key.</summary>
    private RSA? _rsa;

    /// <summary>The signing certificate.</summary>
    private X509Certificate2? _certificate;

    /// <summary>The URIs of the signed parts.</summary>
    private Uri[] _parts = [];

    /// <summary>The bytes of a package that holds one signature.</summary>
    private byte[] _signed = [];

    /// <summary>The stream of the package that the iteration signs.</summary>
    private MemoryStream? _stream;

    /// <summary>The package that the iteration signs.</summary>
    private Package? _package;

    /// <summary>The signature manager of the package that the iteration signs.</summary>
    private PackageDigitalSignatureManager? _manager;

    /// <summary>Gets or sets the number of signed parts.</summary>
    [Params(1, 16)]
    public int Parts { get; set; }

    /// <summary>Creates the key, the certificate and the signed package.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _rsa = RSA.Create(KeySize);
        var request = new CertificateRequest("CN=RPF package signature benchmark", _rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        var now = TimeProvider.System.GetUtcNow();
        _certificate = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(1));
        _parts = new Uri[Parts];
        for (var index = 0; index < _parts.Length; index++)
        {
            _parts[index] = new($"/part{index}.txt", UriKind.Relative);
        }

        CreatePackage();
        _ = _manager!.Sign(_parts, _certificate);
        DisposePackage();
        _signed = _stream!.ToArray();
        _stream.Dispose();
        _stream = null;
    }

    /// <summary>Releases the key, the certificate and the package of the iteration.</summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Creates the unsigned package that <see cref="Sign"/> signs.</summary>
    [IterationSetup(Target = nameof(Sign))]
    public void PrepareSign() => CreatePackage();

    /// <summary>Creates the package with one signature that <see cref="Countersign"/> signs.</summary>
    [IterationSetup(Target = nameof(Countersign))]
    public void PrepareCountersign()
    {
        CreatePackage();
        _ = _manager!.Sign(_parts, _certificate!);
    }

    /// <summary>Releases the package of the iteration.</summary>
    [IterationCleanup(Targets = [nameof(Sign), nameof(Countersign)])]
    public void DisposePackage()
    {
        _package?.Close();
        _package = null;
    }

    /// <summary>Signs the parts, which writes the signature part and its certificate.</summary>
    [Benchmark]
    public void Sign() => _consumer.Consume(_manager!.Sign(_parts, _certificate!));

    /// <summary>Signs the signature of a package.</summary>
    [Benchmark]
    public void Countersign() => _consumer.Consume(_manager!.Countersign(_certificate!));

    /// <summary>Opens a signed package and verifies its signature.</summary>
    [Benchmark]
    public void Verify()
    {
        using var stream = new MemoryStream(_signed, false);
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        _consumer.Consume(new PackageDigitalSignatureManager(package).VerifySignatures(false));
    }

    /// <summary>Opens a signed package and lists its signatures, without verifying them.</summary>
    [Benchmark]
    public void OpenOnly()
    {
        using var stream = new MemoryStream(_signed, false);
        using var package = Package.Open(stream, FileMode.Open, FileAccess.Read);
        _consumer.Consume(new PackageDigitalSignatureManager(package).Signatures.Count);
    }

    /// <summary>Releases the key, the certificate and the package of the iteration.</summary>
    /// <param name="disposing">Whether managed resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        DisposePackage();
        _stream?.Dispose();
        _certificate?.Dispose();
        _rsa?.Dispose();
    }

    /// <summary>Creates a package with the parts to sign, and a manager for it.</summary>
    private void CreatePackage()
    {
        _stream = new();
        _package = Package.Open(_stream, FileMode.Create, FileAccess.ReadWrite);
        foreach (var uri in _parts)
        {
            using var writer = new StreamWriter(_package.CreatePart(uri, PartContentType).GetStream(FileMode.Create, FileAccess.Write));
            writer.Write(PartText);
        }

        _manager = new(_package);
    }
}
