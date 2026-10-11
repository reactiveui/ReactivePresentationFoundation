// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Compression;

namespace System.Windows.Media.Imaging;

/// <summary>Maps Gray16 samples to wide RGB channels using WPF reference data.</summary>
internal static class Gray16WideProjection
{
    /// <summary>Four packed two-bit deltas per byte, indexed by the source sample.</summary>
    private static readonly byte[] s_deltas = CreateDeltas();

    /// <summary>Converts one sixteen-bit grayscale sample.</summary>
    /// <param name="sample">The source sample.</param>
    /// <returns>The corresponding wide RGB channel.</returns>
    internal static int Convert(int sample)
    {
        const int SampleMask = 3;
        const int BitsPerDelta = 2;
        int packed = s_deltas[sample >> BitsPerDelta];
        int delta = (packed >> ((sample & SampleMask) * BitsPerDelta)) & SampleMask;
        return sample + delta - 1;
    }

    /// <summary>Inflates the WPF 10.0.13 reference deltas once.</summary>
    /// <returns>The packed deltas for every sixteen-bit sample.</returns>
    private static byte[] CreateDeltas()
    {
        const int PackedLength = 16_384;
        const string Compressed = "G/8/+I2Uq4N7sMJ7ENiCAI8xsPRyUMAyVh5wjMOKTgAMHkgBtYL+g5sAIPDE51/92PXyWyK9bGVIl5uyaGVIlxuJlCZXFk1OIr1s" +
            "ZdDkJFKaXBnpSMqiyUmkl00iTUdS1nIjkdIkUlp5JOlIyqJJyrpskrJoZUiXm7JoEimtPGUtNxIpTa6s5Uaajpw0HYk0nTLSkUjT" +
            "kVAhNHnyLX/I0cooz3KQS0ciRytDSpOUJUcriyaRyqUjlUtHIkeTlJWORCq3HKQ0SVlyNIk0nbLSkcilU5YcTSKVu4yy5GgSuXSk" +
            "cjRJWXKXURZNUpbccigPTSJNp6x0ykqnLLnl8PQA";
        byte[] compressed = System.Convert.FromBase64String(Compressed);
        var data = new byte[PackedLength];
        if (!BrotliDecoder.TryDecompress(compressed, data, out int written) || written != data.Length)
        {
            throw new InvalidOperationException("The Gray16 conversion reference data is invalid.");
        }

        return data;
    }
}
