// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Media.Tests;

/// <summary>Verifies ICC matrix and tone-curve profile parsing and conversion.</summary>
public sealed class IccMatrixProfileTests
{
    /// <summary>The unsupported ICC version used in validation.</summary>
    private const byte UnsupportedVersion = 5;

    /// <summary>CC0 sRGB-v2-nano.icc from Compact-ICC-Profiles; SHA-256 72C1355AC9FA7C7E626E1FAA30BD4EF89E57A3D039DF249F9CA3F0AED98B3C58.</summary>
    private const string SampledSrgbProfile =
        "AAABmmxjbXMCEAAAbW50clJHQiBYWVogB+IAAwAUAAkADgAdYWNzcE1TRlQAAAAAc2F3c2N0cmwAAAAAAAAAAAAAAAAAAPbWAAEAAAAA0y1oYW5k63cfPKpTUQLpPihskUauVwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAJZGVzYwAAAPAAAABfd3RwdAAAAQwAAAAUclhZWgAAASAAAAAUZ1hZWgAAATQAAAAUYlhZWgAAAUgAAAAUclRSQwAAAVwAAAA0Z1RSQwAAAVwAAAA0YlRSQwAAAVwAAAA0Y3BydAAAAZAAAAAKZGVzYwAAAAAAAAAFblJHQgAAAAAAAAAAAAAAAFhZWiAAAAAAAADzVAABAAAAARbJWFlaIAAAAAAAAG+gAAA48gAAA49YWVogAAAAAAAAYpYAALeJAAAY2lhZWiAAAAAAAAAkoAAAD4UAALbEY3VydgAAAAAAAAAUAAABBwK1BWsJNg5QFLEcgCXIMKE9GUtAWyds24BrleOtUMbC4jH//3RleHQAAAAAMAA=";

    /// <summary>CC0 AdobeCompat-v2.icc from Compact-ICC-Profiles; SHA-256 60FB2ADECACF82132DB0B1C09B303316F3BBD9E2823E7BA096D01627D12D57C9.</summary>
    private const string GammaAdobeProfile =
        "AAABdkFEQkUCEAAAbW50clJHQiBYWVogB+IAAwAUAAkADgAdYWNzcE1TRlQAAAAAc2F3c2N0cmwAAAAAAAAAAAAAAAAAAPbWAAEAAAAA0y1oYW5kXsIZ29tUzMjeAr7E6+G1DAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAJZGVzYwAAAPAAAABfY3BydAAAAQwAAAAMd3RwdAAAARgAAAAUclhZWgAAASwAAAAUZ1hZWgAAAUAAAAAUYlhZWgAAAVQAAAAUclRSQwAAAWgAAAAOZ1RSQwAAAWgAAAAOYlRSQwAAAWgAAAAOZGVzYwAAAAAAAAAFQTk4QwAAAAAAAAAAAAAAAHRleHQAAAAAQ0MwAFhZWiAAAAAAAADzUQABAAAAARbMWFlaIAAAAAAAAJwYAABPpQAABPxYWVogAAAAAAAANI0AAKAsAAAPlVhZWiAAAAAAAAAmMQAAEC8AAL6cY3VydgAAAAAAAAABAjM=";

    /// <summary>Permitted difference from reference conversion values.</summary>
    private const float Tolerance = 0.003F;

    /// <summary>Sampled tone curves agree with a LittleCMS relative-colorimetric reference.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ConvertToSrgbSampledCurveMatchesLittleCms()
    {
        const float red = 0.5F;
        const float green = 0.25F;
        const float blue = 0.75F;
        const float expectedRed = 0.50032258F;
        const float expectedGreen = 0.250120997F;
        const float expectedBlue = 0.750058949F;
        var profile = IccMatrixProfile.Parse(Convert.FromBase64String(SampledSrgbProfile));
        var result = profile.ConvertToSrgb(red, green, blue);
        await Assert.That(Math.Abs(result.R - expectedRed)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.G - expectedGreen)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.B - expectedBlue)).IsLessThan(Tolerance);
    }

    /// <summary>Gamma tone curves and a non-sRGB matrix agree with a LittleCMS reference.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ConvertToSrgbGammaCurveMatchesLittleCms()
    {
        const float red = 0.5F;
        const float green = 0.25F;
        const float blue = 0.75F;
        const float expectedRed = 0.570874274F;
        const float expectedGreen = 0.241195455F;
        const float expectedBlue = 0.768584192F;
        var profile = IccMatrixProfile.Parse(Convert.FromBase64String(GammaAdobeProfile));
        var result = profile.ConvertToSrgb(red, green, blue);
        await Assert.That(Math.Abs(result.R - expectedRed)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.G - expectedGreen)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.B - expectedBlue)).IsLessThan(Tolerance);
    }

    /// <summary>Identity curves preserve linear light before sRGB encoding.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ConvertToSrgbIdentityCurveEncodesLinearLight()
    {
        const int curveCountOffset = 0x164;
        const int redSizeOffset = 200;
        const int greenSizeOffset = 212;
        const int blueSizeOffset = 224;
        const uint identityCurveSize = 12;
        const float input = 0.5F;
        const float expected = 0.73535F;
        byte[] data = Convert.FromBase64String(SampledSrgbProfile);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(redSizeOffset), identityCurveSize);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(greenSizeOffset), identityCurveSize);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(blueSizeOffset), identityCurveSize);
        BinaryPrimitives.WriteUInt32BigEndian(data.AsSpan(curveCountOffset), 0);
        var result = IccMatrixProfile.Parse(data).ConvertToSrgb(input, input, input);
        await Assert.That(Math.Abs(result.R - expected)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.G - expected)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.B - expected)).IsLessThan(Tolerance);
    }

    /// <summary>Sampled curve knots agree with independent LittleCMS results.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ConvertToSrgbSampledKnotsMatchLittleCms()
    {
        const float firstKnot = 1F / 19F;
        const float middleKnot = 10F / 19F;
        const float expectedFirst = 0.05085336F;
        const float expectedMiddle = 0.52576435F;
        var profile = IccMatrixProfile.Parse(Convert.FromBase64String(SampledSrgbProfile));
        foreach (var knot in new (float Input, float Expected)[] { (0, 0), (firstKnot, expectedFirst), (middleKnot, expectedMiddle), (1, 1) })
        {
            var result = profile.ConvertToSrgb(knot.Input, knot.Input, knot.Input);
            await Assert.That(Math.Abs(result.R - knot.Expected)).IsLessThan(Tolerance);
            await Assert.That(Math.Abs(result.G - knot.Expected)).IsLessThan(Tolerance);
            await Assert.That(Math.Abs(result.B - knot.Expected)).IsLessThan(Tolerance);
        }
    }

    /// <summary>Out-of-range channels are clipped on input and output.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ConvertToSrgbOutOfRangeClipsChannels()
    {
        var profile = IccMatrixProfile.Parse(Convert.FromBase64String(GammaAdobeProfile));
        const float belowRange = -2;
        const float middle = 0.5F;
        const float aboveRange = 3;
        var result = profile.ConvertToSrgb(belowRange, middle, aboveRange);
        var bounded = profile.ConvertToSrgb(0, middle, 1);
        await Assert.That(result).IsEqualTo(bounded);
        await Assert.That(result.R >= 0 && result.R <= 1).IsTrue();
        await Assert.That(result.G >= 0 && result.G <= 1).IsTrue();
        await Assert.That(result.B >= 0 && result.B <= 1).IsTrue();
    }

    /// <summary>Nonfinite channels are rejected rather than producing nonfinite colors.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ConvertToSrgbNonfiniteChannelThrows()
    {
        var profile = IccMatrixProfile.Parse(Convert.FromBase64String(SampledSrgbProfile));
        await Assert.That(() => profile.ConvertToSrgb(float.NaN, 0, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => profile.ConvertToSrgb(0, float.PositiveInfinity, 0)).Throws<ArgumentOutOfRangeException>();
        await Assert.That(() => profile.ConvertToSrgb(0, 0, float.NegativeInfinity)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>Incomplete data and invalid header signatures are rejected as malformed.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ParseTruncatedOrInvalidHeaderThrowsFormatException()
    {
        byte[] profile = Convert.FromBase64String(SampledSrgbProfile);
        byte[] truncated = profile[..^1];
        const int signatureOffset = 36;
        profile[signatureOffset] = 0;
        await Assert.That(static () => IccMatrixProfile.Parse(Array.Empty<byte>())).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(truncated)).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(profile)).Throws<FormatException>();
    }

    /// <summary>Tag table offsets and sizes are checked before slicing profile bytes.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ParseOversizedTagOffsetOrLengthThrowsFormatException()
    {
        byte[] invalidOffset = Convert.FromBase64String(SampledSrgbProfile);
        byte[] invalidSize = Convert.FromBase64String(SampledSrgbProfile);
        const int firstTagOffsetField = 136;
        const int firstTagSizeField = 140;
        BinaryPrimitives.WriteUInt32BigEndian(invalidOffset.AsSpan(firstTagOffsetField), uint.MaxValue);
        BinaryPrimitives.WriteUInt32BigEndian(invalidSize.AsSpan(firstTagSizeField), uint.MaxValue);
        await Assert.That(() => IccMatrixProfile.Parse(invalidOffset)).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(invalidSize)).Throws<FormatException>();
    }

    /// <summary>Declared tag and curve counts cannot exceed the available data.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ParseOversizedCountsThrowsFormatException()
    {
        byte[] tagCount = Convert.FromBase64String(SampledSrgbProfile);
        byte[] curveCount = Convert.FromBase64String(SampledSrgbProfile);
        const int tagCountOffset = 128;
        BinaryPrimitives.WriteUInt32BigEndian(tagCount.AsSpan(tagCountOffset), uint.MaxValue);
        BinaryPrimitives.WriteUInt32BigEndian(curveCount.AsSpan(0x164), uint.MaxValue);
        await Assert.That(() => IccMatrixProfile.Parse(tagCount)).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(curveCount)).Throws<FormatException>();
    }

    /// <summary>Fully aliased consumed tags are accepted and partial overlaps are rejected.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ParseConsumedTagAliasesAndPartialOverlap()
    {
        const int greenCurveOffsetField = 208;
        const uint partialCurveOffset = 0x160;
        byte[] valid = Convert.FromBase64String(SampledSrgbProfile);
        byte[] overlap = (byte[])valid.Clone();
        BinaryPrimitives.WriteUInt32BigEndian(overlap.AsSpan(greenCurveOffsetField), partialCurveOffset);
        var profile = IccMatrixProfile.Parse(valid);
        var result = profile.ConvertToSrgb(0, 0, 0);
        await Assert.That(result.R).IsEqualTo(0);
        await Assert.That(() => IccMatrixProfile.Parse(overlap)).Throws<FormatException>();
    }

    /// <summary>Resource budgets reject values beyond their limits even when the supplied data is large enough.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ParseResourceBudgetsRejectExcess()
    {
        const int maximumProfileBytes = 16 * 1024 * 1024;
        const int maximumTags = 4096;
        const int maximumSamples = 65_536;
        const int tagTableOffset = 132;
        const int tagEntrySize = 12;
        const int tagCountOffset = 128;
        const int curveOffset = 0x15c;
        const int curveCountOffset = 0x164;
        const int curveHeaderSize = 12;
        const int sampleSize = 2;
        const int redSizeOffset = 200;
        const int greenSizeOffset = 212;
        const int blueSizeOffset = 224;
        byte[] fixture = Convert.FromBase64String(SampledSrgbProfile);
        byte[] oversizedProfile = new byte[maximumProfileBytes + 1];
        fixture.CopyTo(oversizedProfile, 0);
        BinaryPrimitives.WriteUInt32BigEndian(oversizedProfile, (uint)oversizedProfile.Length);
        byte[] oversizedTagTable = new byte[tagTableOffset + ((maximumTags + 1) * tagEntrySize)];
        fixture.CopyTo(oversizedTagTable, 0);
        BinaryPrimitives.WriteUInt32BigEndian(oversizedTagTable, (uint)oversizedTagTable.Length);
        BinaryPrimitives.WriteUInt32BigEndian(oversizedTagTable.AsSpan(tagCountOffset), maximumTags + 1);
        int curveSize = curveHeaderSize + ((maximumSamples + 1) * sampleSize);
        byte[] oversizedCurve = new byte[curveOffset + curveSize];
        fixture.CopyTo(oversizedCurve, 0);
        BinaryPrimitives.WriteUInt32BigEndian(oversizedCurve, (uint)oversizedCurve.Length);
        BinaryPrimitives.WriteUInt32BigEndian(oversizedCurve.AsSpan(redSizeOffset), (uint)curveSize);
        BinaryPrimitives.WriteUInt32BigEndian(oversizedCurve.AsSpan(greenSizeOffset), (uint)curveSize);
        BinaryPrimitives.WriteUInt32BigEndian(oversizedCurve.AsSpan(blueSizeOffset), (uint)curveSize);
        BinaryPrimitives.WriteUInt32BigEndian(oversizedCurve.AsSpan(curveCountOffset), maximumSamples + 1);
        await Assert.That(() => IccMatrixProfile.Parse(oversizedProfile)).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(oversizedTagTable)).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(oversizedCurve)).Throws<FormatException>();
    }

    /// <summary>Reserved bytes and the PCS illuminant must describe a valid ICC header.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ParseInvalidReservedBytesOrIlluminantThrowsFormatException()
    {
        byte[] reserved = Convert.FromBase64String(SampledSrgbProfile);
        byte[] illuminant = Convert.FromBase64String(SampledSrgbProfile);
        const int reservedOffset = 100;
        const int illuminantOffset = 68;
        reserved[reservedOffset] = 1;
        BinaryPrimitives.WriteUInt32BigEndian(illuminant.AsSpan(illuminantOffset), 0);
        await Assert.That(() => IccMatrixProfile.Parse(reserved)).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(illuminant)).Throws<FormatException>();
    }

    /// <summary>Unsupported profile versions and malformed parametric tags have explicit failures.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ParseUnsupportedProfileVariantThrowsNotSupportedException()
    {
        byte[] unsupportedVersion = Convert.FromBase64String(GammaAdobeProfile);
        byte[] parametricCurve = Convert.FromBase64String(GammaAdobeProfile);
        const int versionOffset = 8;
        unsupportedVersion[versionOffset] = UnsupportedVersion;

        // The shared rTRC, gTRC and bTRC payload starts at offset 0x168.
        BinaryPrimitives.WriteUInt32BigEndian(parametricCurve.AsSpan(0x168), 0x70617261);
        await Assert.That(() => IccMatrixProfile.Parse(unsupportedVersion)).Throws<NotSupportedException>();
        await Assert.That(() => IccMatrixProfile.Parse(parametricCurve)).Throws<FormatException>();
    }
}
