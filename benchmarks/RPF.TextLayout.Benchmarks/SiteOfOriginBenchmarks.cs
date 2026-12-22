// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Packaging;
using System.Net;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures failed file lookups beside the application, including exception construction.</summary>
public class SiteOfOriginBenchmarks : IDisposable
{
    /// <summary>The missing bitmap URI.</summary>
    private Uri _image = null!;

    /// <summary>The missing ICC profile URI.</summary>
    private Uri _profile = null!;

    /// <summary>The loopback FTP fixture.</summary>
    private RPF.Media.Tests.FakeFtpServer _server = null!;

    /// <summary>The unavailable profile on the loopback server.</summary>
    private Uri _remote = null!;

    /// <summary>Creates unique names in the application directory without touching the filesystem.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _server = new(new());
        _remote = _server.GetUri("missing.icc");
        var site = new Uri("siteoforigin://");
        var name = Path.GetRandomFileName();
        _image = PackUriHelper.Create(site, new($"/{name}.bmp", UriKind.Relative));
        _profile = PackUriHelper.Create(site, new($"/{name}%20profile.icc", UriKind.Relative));
    }

    /// <summary>Stops the loopback listener.</summary>
    [GlobalCleanup]
    public void Cleanup() => Dispose();

    /// <inheritdoc/>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>Loads a profile rejected by the FTP server.</summary>
    /// <returns>The reported failure type.</returns>
    [Benchmark]
    public Type? MissingFtpProfile()
    {
        try
        {
            _ = new ColorContext(_remote);
            return null;
        }
        catch (Exception error) when (error is FileNotFoundException or WebException)
        {
            return error.GetType();
        }
    }

    /// <summary>Decodes a missing bitmap.</summary>
    /// <returns>The path reported by the decoder.</returns>
    [Benchmark]
    public string? MissingImage()
    {
        try
        {
            _ = BitmapDecoder.Create(_image, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            return null;
        }
        catch (FileNotFoundException error)
        {
            return error.FileName;
        }
    }

    /// <summary>Loads a missing profile with an escaped space.</summary>
    /// <returns>The path reported by the color context.</returns>
    [Benchmark]
    public string? MissingProfile()
    {
        try
        {
            _ = new ColorContext(_profile);
            return null;
        }
        catch (FileNotFoundException error)
        {
            return error.FileName;
        }
    }

    /// <summary>Releases the listener when the workload finishes.</summary>
    /// <param name="disposing">Whether to release managed objects.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (disposing)
        {
            _server?.Dispose();
        }
    }
}
