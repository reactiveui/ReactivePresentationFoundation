// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Net;
using System.Net.Cache;
using System.Net.Http;
using System.Reflection;
using System.Windows.Media.Imaging;
using BenchmarkDotNet.Attributes;

namespace RPF.TextLayout.Benchmarks;

/// <summary>Measures next-cache request creation before transport I/O.</summary>
public class BitmapRequestPolicyBenchmarks
{
    /// <summary>The shared image address.</summary>
    private readonly Uri _uri = new("http://localhost/image.png");

    /// <summary>The next-cache policy.</summary>
    private readonly HttpRequestCachePolicy _policy = new(HttpRequestCacheLevel.CacheOrNextCacheOnly);

    /// <summary>The production entry point resolved during setup.</summary>
    private Func<Uri, RequestCachePolicy, HttpRequestMessage>? _create;

    /// <summary>Resolves the internal entry point once, outside measurement.</summary>
    [GlobalSetup]
    public void Setup() => _create = typeof(BitmapDecoder).Assembly.GetType("System.Windows.Media.Imaging.BitmapRequestPolicy")!
        .GetMethod("CreateRequest", BindingFlags.Static | BindingFlags.NonPublic)!
        .CreateDelegate<Func<Uri, RequestCachePolicy, HttpRequestMessage>>();

    /// <summary>Creates and disposes a next-cache request, including the baseline error.</summary>
    [Benchmark]
    public void CreateNextCacheRequest()
    {
        try
        {
            using var request = _create!(_uri, _policy);
        }
        catch (WebException)
        {
            // The baseline rejects this policy before transport.
        }
    }
}
