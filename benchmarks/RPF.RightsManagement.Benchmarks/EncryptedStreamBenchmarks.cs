// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Security.RightsManagement;
using BenchmarkDotNet.Attributes;
using MS.Internal.IO.Packaging.CompoundFile;

namespace RPF.RightsManagement.Benchmarks;

/// <summary>Writes clear text through the encrypted stream, as a package envelope does when it is saved.</summary>
[Config(typeof(StreamBenchmarkConfig))]
public class EncryptedStreamBenchmarks : IDisposable
{
    /// <summary>The first fill byte.</summary>
    private const byte FirstFill = 3;

    /// <summary>The second fill byte.</summary>
    private const byte SecondFill = 9;

    /// <summary>The encrypted stream.</summary>
    private RightsManagementEncryptedStream? _stream;

    /// <summary>The crypto provider.</summary>
    private CryptoProvider? _provider;

    /// <summary>The content currently stored.</summary>
    private byte[] _stored = [];

    /// <summary>The content that differs from the stored one.</summary>
    private byte[] _other = [];

    /// <summary>Gets or sets the size of the clear text in bytes.</summary>
    [Params(4096, 1_048_576)]
    public int Size { get; set; }

    /// <summary>Creates a stream that already holds the stored content.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _stored = new byte[Size];
        _other = new byte[Size];
        Array.Fill(_stored, FirstFill);
        Array.Fill(_other, SecondFill);
        _provider = new(new XorCryptoProvider());
        _stream = new(new MemoryStream(), _provider);
        _stream.Write(_stored, 0, _stored.Length);
        _stream.Flush();
    }

    /// <summary>Disposes the stream and the provider.</summary>
    [GlobalCleanup]
    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Writes the clear text that is already stored, then flushes.</summary>
    [Benchmark]
    public void WriteIdenticalContent()
    {
        var stream = _stream!;
        stream.Position = 0;
        stream.Write(_stored, 0, _stored.Length);
        stream.Flush();
    }

    /// <summary>Writes different clear text, then flushes, then restores the stored content.</summary>
    [Benchmark]
    public void WriteChangedContent()
    {
        var stream = _stream!;
        stream.Position = 0;
        stream.Write(_other, 0, _other.Length);
        stream.Flush();
        stream.Position = 0;
        stream.Write(_stored, 0, _stored.Length);
        stream.Flush();
    }

    /// <summary>Releases the stream and the provider.</summary>
    /// <param name="disposing">Whether managed resources are released.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (!disposing)
        {
            return;
        }

        _stream?.Dispose();
        _provider?.Dispose();
    }
}
