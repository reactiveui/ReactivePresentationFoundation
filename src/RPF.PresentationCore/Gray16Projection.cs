// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace System.Windows.Media.Imaging;

/// <summary>Projects Gray16 samples through the WPF reference grayscale conversion.</summary>
internal static class Gray16Projection
{
    /// <summary>Converts little-endian samples to opaque BGRA.</summary>
    /// <param name="pixels">The native samples.</param>
    /// <returns>The projected pixels.</returns>
    internal static byte[] ToBgra(byte[] pixels)
    {
        const int PixelSize = 4;
        const int RedOffset = 2;
        const int AlphaOffset = 3;
        const int BitsPerByte = 8;
        var result = new byte[checked((pixels.Length / sizeof(ushort)) * PixelSize)];
        for (int source = 0, destination = 0; source < pixels.Length; source += sizeof(ushort), destination += PixelSize)
        {
            int sample = pixels[source] | (pixels[source + 1] << BitsPerByte);
            byte gray = Project(sample);
            result[destination] = gray;
            result[destination + 1] = gray;
            result[destination + RedOffset] = gray;
            result[destination + AlphaOffset] = byte.MaxValue;
        }

        return result;
    }

    /// <summary>Returns the WPF-reference eight-bit intensity of a sample.</summary>
    /// <param name="sample">The sixteen-bit intensity.</param>
    /// <returns>The projected intensity.</returns>
    private static byte Project(int sample)
    {
        const int Half = 2;

        // Thresholds measured against every Gray16 input in WPF 10.0.13.
        ReadOnlySpan<ushort> thresholds =
        [
        127, 379, 632, 884, 1_137, 1_389, 1_641, 1_894, 2_146, 2_399,
        2_649, 2_892, 3_122, 3_551, 3_752, 3_946, 4_315, 4_490, 4_827, 4_988,
        5_298, 5_595, 5_737, 6_015, 6_281, 6_538, 6_786, 7_026, 7_373, 7_596,
        7_812, 8_127, 8_330, 8_626, 8_913, 9_099, 9_371, 9_635, 9_893, 10_143,
        10_387, 10_704, 10_935, 11_161, 11_456, 11_671, 11_952, 12_226, 12_493, 12_690,
        12_947, 13_261, 13_506, 13_746, 13_982, 14_270, 14_497, 14_774, 15_046, 15_312,
        15_573, 15_829, 16_081, 16_328, 16_571, 16_810, 17_091, 17_368, 17_594, 17_862,
        18_124, 18_383, 18_637, 18_887, 19_133, 19_416, 19_655, 19_929, 20_160, 20_426,
        20_688, 20_946, 21_201, 21_452, 21_734, 21_977, 22_218, 22_489, 22_755, 22_986,
        23_246, 23_503, 23_787, 24_037, 24_283, 24_557, 24_797, 25_064, 25_328, 25_559,
        25_816, 26_098, 26_349, 26_597, 26_869, 27_111, 27_377, 27_640, 27_874, 28_131,
        28_410, 28_661, 28_909, 29_179, 29_422, 29_687, 29_948, 30_207, 30_462, 30_716,
        30_966, 31_237, 31_482, 31_747, 31_988, 32_248, 32_505, 32_759, 33_032, 33_282,
        33_529, 33_795, 34_057, 34_317, 34_575, 34_830, 35_083, 35_334, 35_601, 35_847,
        36_110, 36_370, 36_627, 36_883, 37_136, 37_387, 37_654, 37_901, 38_163, 38_422,
        38_680, 38_935, 39_189, 39_456, 39_705, 39_969, 40_214, 40_473, 40_730, 40_985,
        41_254, 41_505, 41_769, 42_016, 42_276, 42_534, 42_791, 43_045, 43_312, 43_562,
        43_825, 44_072, 44_331, 44_588, 44_844, 45_097, 45_363, 45_612, 45_874, 46_134,
        46_392, 46_648, 46_902, 47_154, 47_418, 47_680, 47_927, 48_185, 48_442, 48_697,
        48_962, 49_214, 49_476, 49_724, 49_982, 50_239, 50_506, 50_760, 51_011, 51_273,
        51_534, 51_781, 52_037, 52_304, 52_558, 52_810, 53_072, 53_332, 53_590, 53_847,
        54_102, 54_356, 54_608, 54_870, 55_129, 55_388, 55_644, 55_899, 56_153, 56_416,
        56_666, 56_926, 57_183, 57_440, 57_695, 57_958, 58_210, 58_471, 58_729, 58_977,
        59_243, 59_497, 59_751, 60_012, 60_262, 60_520, 60_777, 61_042, 61_297, 61_549,
        61_810, 62_069, 62_327, 62_583, 62_838, 63_092, 63_353, 63_604, 63_862, 64_119,
        64_375, 64_638, 64_891, 65_152, 65_411,
        ];
        int low = 0;
        int high = thresholds.Length;
        while (low < high)
        {
            int middle = low + ((high - low) / Half);
            if (sample < thresholds[middle])
            {
                high = middle;
            }
            else
            {
                low = middle + 1;
            }
        }

        return (byte)low;
    }
}
