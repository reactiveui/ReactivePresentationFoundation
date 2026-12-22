// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Text;
using BenchmarkDotNet.Attributes;

namespace RPF.Media.Benchmarks;

/// <summary>Measures source admission up to session lookup, without starting a decoder.</summary>
public class SourceBenchmarks
{
    /// <summary>The UTF-8 packet payload.</summary>
    private byte[] _bytes = [];

    /// <summary>Gets or sets whether to use HTTPS instead of a local file.</summary>
    [Params(false, true)]
    public bool Network { get; set; }

    /// <summary>Gets or sets the length of the variable path segment.</summary>
    [Params(12, 180)]
    public int Length { get; set; }

    /// <summary>Builds the packet payload outside the measured operation.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var name = $"{new string('a', Length)}.asf";
        _bytes = Encoding.UTF8.GetBytes(Network ? $"https://example.invalid/media/{name}" : Path.GetFullPath(name));
    }

    /// <summary>Requests open with an unassigned handle so no file or network I/O occurs.</summary>
    /// <returns>The source rejection or unknown-session status.</returns>
    [Benchmark]
    public unsafe uint Admit()
    {
        fixed (byte* source = _bytes)
        {
            var open = new NativeOpen
            {
                ByteSize = NativeOpen.PacketBytes,
                AbiVersion = NativeMethods.AbiVersion,
                SourceGeneration = 1,
                Source = (nint)source,
                SourceLength = (ulong)_bytes.Length,
                DesiredState = NativeProtocol.StatePlaying,
                Rate = 1,
            };
            return NativeMethods.Open(0, ref open);
        }
    }
}
