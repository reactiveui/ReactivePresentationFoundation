// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Media.Tests;

/// <summary>Verifies the fallback profile used when no system sRGB file exists.</summary>
public sealed class StandardColorProfileTests
{
    /// <summary>The output is close to the sRGB input with a small color-manager tolerance.</summary>
    private const float Tolerance = 0.01F;

    /// <summary>The generated ICC v2 profile contains the required text and sampled curve tags.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FallbackProfileHasRequiredV2TagsAndStableBytes()
    {
        const int VersionOffset = 8;
        const int TagCountOffset = 128;
        const int TagTableOffset = 132;
        const int EntrySize = 12;
        const int OffsetField = 4;
        const uint VersionTwo = 0x02100000;
        byte[] profile = StandardColorProfile.Build();
        byte[] second = StandardColorProfile.Build();
        await Assert.That(System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(profile, second)).IsTrue();
        await Assert.That(BinaryPrimitives.ReadUInt32BigEndian(profile.AsSpan(VersionOffset))).IsEqualTo(VersionTwo);
        uint tags = BinaryPrimitives.ReadUInt32BigEndian(profile.AsSpan(TagCountOffset));
        bool copyright = false;
        int curves = 0;
        for (int index = 0; index < tags; index++)
        {
            int entry = TagTableOffset + (index * EntrySize);
            uint signature = BinaryPrimitives.ReadUInt32BigEndian(profile.AsSpan(entry));
            int offset = (int)BinaryPrimitives.ReadUInt32BigEndian(profile.AsSpan(entry + OffsetField));
            if (signature == 0x63707274)
            {
                copyright = profile.AsSpan(offset, sizeof(uint)).SequenceEqual("text"u8);
            }

            if (signature is 0x72545243 or 0x67545243 or 0x62545243 && profile.AsSpan(offset, sizeof(uint)).SequenceEqual("curv"u8))
            {
                curves++;
            }
        }

        const int ExpectedCurves = 3;
        await Assert.That(copyright).IsTrue();
        await Assert.That(curves).IsEqualTo(ExpectedCurves);
    }

    /// <summary>Both managed and Windows color management can apply the generated profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FallbackProfileIsAnInteroperableSrgbProfile()
    {
        const float Red = 0.5F;
        const float Green = 0.25F;
        const float Blue = 0.75F;
        byte[] profile = StandardColorProfile.Build();
        var managed = IccMatrixProfile.Parse(profile).ConvertToSrgb(Red, Green, Blue);
        await Assert.That(Math.Abs(managed.R - Red)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(managed.G - Green)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(managed.B - Blue)).IsLessThan(Tolerance);
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var windows = WindowsIccColorTransform.Convert(profile, Red, Green, Blue);
        await Assert.That(Math.Abs(windows.R - Red)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(windows.G - Green)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(windows.B - Blue)).IsLessThan(Tolerance);
    }
}
