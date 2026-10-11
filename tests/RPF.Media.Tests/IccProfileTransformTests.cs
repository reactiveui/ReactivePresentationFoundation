// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Media.Tests;

/// <summary>Tests direct RGB matrix-profile conversion through the ICC connection space.</summary>
public sealed class IccProfileTransformTests
{
    /// <summary>The allowed normalized difference from LittleCMS references.</summary>
    private const float Tolerance = 0.003F;

    /// <summary>The sampled sRGB profile fixture.</summary>
    private const string SrgbV2 = "sRGB-v2-nano.icc";

    /// <summary>Tests both directions against LittleCMS 2.16 relative-colorimetric references.</summary>
    /// <param name="reverse">Whether the source is sRGB and destination is Adobe-compatible RGB.</param>
    /// <param name="red">The source red channel.</param>
    /// <param name="green">The source green channel.</param>
    /// <param name="blue">The source blue channel.</param>
    /// <param name="expectedRed">The reference red channel.</param>
    /// <param name="expectedGreen">The reference green channel.</param>
    /// <param name="expectedBlue">The reference blue channel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, 0.5F, 0.25F, 0.75F, 0.5709926F, 0.24078737F, 0.76841384F)]
    [Arguments(false, 0.125F, 0.25F, 0.125F, 0F, 0.24071108F, 0.09045548F)]
    [Arguments(false, 0F, 0.625F, 0.125F, 0F, 0.63123524F, 0F)]
    [Arguments(true, 0.5F, 0.25F, 0.75F, 0.44411382F, 0.25822842F, 0.7317769F)]
    [Arguments(true, 0.125F, 0.25F, 0.125F, 0.1865568F, 0.2582742F, 0.15272754F)]
    [Arguments(true, 0F, 0.625F, 0.125F, 0.34972152F, 0.61907375F, 0.19766536F)]
    public async Task ProfilePairMatchesLittleCms(bool reverse, float red, float green, float blue, float expectedRed, float expectedGreen, float expectedBlue)
    {
        var srgb = Load(SrgbV2);
        var adobe = Load("AdobeCompat-v2.icc");
        var transform = (reverse ? srgb : adobe).CreateTransformTo(reverse ? adobe : srgb);
        var actual = transform.Convert(red, green, blue);
        await Assert.That(Math.Abs(actual.R - expectedRed)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.G - expectedGreen)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.B - expectedBlue)).IsLessThan(Tolerance);
    }

    /// <summary>A wide-gamut profile transformed to itself retains colors outside sRGB.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SameWideGamutProfileDoesNotClipThroughSrgb()
    {
        var profile = Load("AdobeCompat-v2.icc");
        var result = profile.CreateTransformTo(profile).Convert(0, 1, 0);
        await Assert.That(Math.Abs(result.R)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.G - 1)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.B)).IsLessThan(Tolerance);
    }

    /// <summary>A parametric destination profile accepts the sRGB reference values.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ParametricDestinationMatchesSrgb()
    {
        const float Red = 0.5F;
        const float Green = 0.25F;
        const float Blue = 0.75F;
        var source = Load(SrgbV2);
        var destination = Load("sRGB-v4.icc");
        var result = source.CreateTransformTo(destination).Convert(Red, Green, Blue);
        await Assert.That(Math.Abs(result.R - Red)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.G - Green)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.B - Blue)).IsLessThan(Tolerance);
    }

    /// <summary>Rejects nonmonotone destination curves and singular destination matrices.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidDestinationIsRejected()
    {
        const uint RedCurve = 0x72545243;
        const uint RedXyz = 0x7258595A;
        const uint GreenXyz = 0x6758595A;
        const int CurveDataOffset = 12;
        const int XyzTagLength = 20;
        var source = IccMatrixProfile.Parse(StandardColorProfile.Build());
        var nonmonotone = StandardColorProfile.Build();
        int curve = TagOffset(nonmonotone, RedCurve);
        BinaryPrimitives.WriteUInt16BigEndian(nonmonotone.AsSpan(curve + CurveDataOffset), ushort.MaxValue);
        var invalidCurve = IccMatrixProfile.Parse(nonmonotone);
        await Assert.That(() => source.CreateTransformTo(invalidCurve)).Throws<NotSupportedException>();
        var validSourceTransform = invalidCurve.CreateTransformTo(source);
        var sourceResult = validSourceTransform.Convert(0, 0, 0);
        await Assert.That(float.IsFinite(sourceResult.R)).IsTrue();
        var singular = StandardColorProfile.Build();
        singular.AsSpan(TagOffset(singular, RedXyz), XyzTagLength).CopyTo(singular.AsSpan(TagOffset(singular, GreenXyz), XyzTagLength));
        var invalidMatrix = IccMatrixProfile.Parse(singular);
        await Assert.That(() => source.CreateTransformTo(invalidMatrix)).Throws<NotSupportedException>();
    }

    /// <summary>Rejects nonfinite channels before they enter a transform.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NonfiniteInputIsRejected()
    {
        var profile = Load(SrgbV2);
        var transform = profile.CreateTransformTo(profile);
        await Assert.That(() => transform.Convert(float.NaN, 0, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => transform.Convert(0, float.PositiveInfinity, 0)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>A destination curve with a terminal plateau uses its lowest inverse input.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TerminalPlateauUsesLowestInverse()
    {
        const uint RedCurve = 0x72545243;
        const int CountOffset = 8;
        const int SamplesOffset = 12;
        var bytes = StandardColorProfile.Build();
        int curve = TagOffset(bytes, RedCurve);
        int count = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(curve + CountOffset));
        int last = curve + SamplesOffset + ((count - 1) * sizeof(ushort));
        bytes.AsSpan(last - sizeof(ushort), sizeof(ushort)).CopyTo(bytes.AsSpan(last));
        var profile = IccMatrixProfile.Parse(bytes);
        var result = profile.CreateTransformTo(profile).Convert(1, 0, 0);
        await Assert.That(result.R).IsLessThan(1F);
    }

    /// <summary>Loads one of the checked-in genuine ICC fixtures.</summary>
    /// <param name="name">The profile file name.</param>
    /// <returns>The parsed profile.</returns>
    private static IccMatrixProfile Load(string name) => IccMatrixProfile.Parse(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, name)));

    /// <summary>Finds a tag payload in a generated fixture.</summary>
    /// <param name="profile">The generated profile.</param>
    /// <param name="signature">The tag signature.</param>
    /// <returns>The tag payload offset.</returns>
    private static int TagOffset(byte[] profile, uint signature)
    {
        const int TagCountOffset = 128;
        const int TableOffset = 132;
        const int EntrySize = 12;
        const int OffsetField = 4;
        int count = BinaryPrimitives.ReadInt32BigEndian(profile.AsSpan(TagCountOffset));
        for (int index = 0; index < count; index++)
        {
            int entry = TableOffset + (index * EntrySize);
            if (BinaryPrimitives.ReadUInt32BigEndian(profile.AsSpan(entry)) == signature)
            {
                return BinaryPrimitives.ReadInt32BigEndian(profile.AsSpan(entry + OffsetField));
            }
        }

        throw new InvalidOperationException("The fixture is missing a required ICC tag.");
    }
}
