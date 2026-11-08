// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;

namespace RPF.Media.Tests;

/// <summary>Tests parametric curves used by ICC matrix profiles.</summary>
public sealed class IccParametricCurveTests
{
    /// <summary>Allows for fixed-point profile coefficients and matrix rounding.</summary>
    private const float Tolerance = 0.003F;

    /// <summary>CC0 sRGB-v4.icc from Compact-ICC-Profiles; SHA-256 C56E1685D888F5EDB92FE07F2750F387F8FE8E91B32FF8FB0B56BFBBB9458353.</summary>
    private const string GenuineSrgbV4 = "AAAB4GxjbXMEIAAAbW50clJHQiBYWVogB+IAAwAUAAkADgAdYWNzcE1TRlQAAAAAc2F3c2N0cmwAAAAAAAAAAAAAAAAAAPbWAAEAAAAA0y1oYW5keem/Vlo+AbaDI4VVRvdPqgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAKZGVzYwAAAPwAAAAkY3BydAAAASAAAAAid3RwdAAAAUQAAAAUY2hhZAAAAVgAAAAsclhZWgAAAYQAAAAUZ1hZWgAAAZgAAAAUYlhZWgAAAawAAAAUclRSQwAAAcAAAAAgZ1RSQwAAAcAAAAAgYlRSQwAAAcAAAAAgbWx1YwAAAAAAAAABAAAADGVuVVMAAAAIAAAAHABzAFIARwBCbWx1YwAAAAAAAAABAAAADGVuVVMAAAAGAAAAHABDAEMAMAAAWFlaIAAAAAAAAPbWAAEAAAAA0y1zZjMyAAAAAAABDD8AAAXd///zJgAAB5AAAP2S///7of///aIAAAPcAADAcVhZWiAAAAAAAABvoAAAOPIAAAOPWFlaIAAAAAAAAGKWAAC3iQAAGNpYWVogAAAAAAAAJKAAAA+FAAC2xHBhcmEAAAAAAAMAAAACZmkAAPKnAAANWQAAE9AAAApb";

    /// <summary>The generated standard profile converts neutral sRGB values to themselves.</summary>
    /// <param name="channel">The encoded neutral channel.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0.01F)]
    [Arguments(0.04F)]
    [Arguments(0.5F)]
    [Arguments(0.9F)]
    public async Task StandardProfileConvertsNeutralSrgb(float channel)
    {
        var transform = IccMatrixProfile.Parse(StandardColorProfile.Build());
        var result = transform.ConvertToSrgb(channel, channel, channel);
        await Assert.That(Math.Abs(result.R - channel)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.G - channel)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.B - channel)).IsLessThan(Tolerance);
    }

    /// <summary>A genuine ICC v4 profile agrees with Windows color management for a non-neutral input.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GenuineV4ProfileMatchesWindowsColorManager()
    {
        const float Red = 0.5F;
        const float Green = 0.25F;
        const float Blue = 0.75F;
        const float NativeTolerance = 0.01F;
        byte[] bytes = Convert.FromBase64String(GenuineSrgbV4);
        var actual = IccMatrixProfile.Parse(bytes).ConvertToSrgb(Red, Green, Blue);
        await Assert.That(Math.Abs(actual.R - Red)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.G - Green)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(actual.B - Blue)).IsLessThan(Tolerance);
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        var reference = WindowsIccColorTransform.Convert(bytes, Red, Green, Blue);
        await Assert.That(Math.Abs(actual.R - reference.R)).IsLessThan(NativeTolerance);
        await Assert.That(Math.Abs(actual.G - reference.G)).IsLessThan(NativeTolerance);
        await Assert.That(Math.Abs(actual.B - reference.B)).IsLessThan(NativeTolerance);
    }

    /// <summary>A public profile-backed color can use a genuine parametric v4 profile.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ProfileBackedColorAcceptsGenuineV4Profile()
    {
        const byte Red = 128;
        const byte Green = 64;
        const byte Blue = 191;
        const int ByteTolerance = 2;
        const float InputRed = 0.5F;
        const float InputGreen = 0.25F;
        const float InputBlue = 0.75F;
        string path = Path.Combine(Path.GetTempPath(), Path.GetRandomFileName());
        try
        {
            await File.WriteAllBytesAsync(path, Convert.FromBase64String(GenuineSrgbV4));
            var color = Color.FromValues([InputRed, InputGreen, InputBlue], new(path));
            await Assert.That(Math.Abs(color.R - Red)).IsLessThanOrEqualTo(ByteTolerance);
            await Assert.That(Math.Abs(color.G - Green)).IsLessThanOrEqualTo(ByteTolerance);
            await Assert.That(Math.Abs(color.B - Blue)).IsLessThanOrEqualTo(ByteTolerance);
        }
        finally
        {
            File.Delete(path);
        }
    }

    /// <summary>Exercises both branches of the five ICC parametric functions.</summary>
    /// <param name="function">The curve function number.</param>
    /// <param name="channel">The input channel.</param>
    /// <param name="expected">The expected sRGB output.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(0, 0.5F, 0.537099F)]
    [Arguments(1, 0.1F, 0F)]
    [Arguments(1, 0.5F, 0.277304F)]
    [Arguments(2, 0.1F, 0.388573F)]
    [Arguments(2, 0.5F, 0.470214F)]
    [Arguments(3, 0.1F, 0.247801F)]
    [Arguments(3, 0.5F, 0.537099F)]
    [Arguments(4, 0.1F, 0.455331F)]
    [Arguments(4, 0.5F, 0.646077F)]
    public async Task ParametricFunctionsEvaluateTheirBranches(int function, float channel, float expected)
    {
        var transform = IccMatrixProfile.Parse(CreateProfile((ushort)function));
        var result = transform.ConvertToSrgb(channel, channel, channel);
        await Assert.That(Math.Abs(result.R - expected)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.G - expected)).IsLessThan(Tolerance);
        await Assert.That(Math.Abs(result.B - expected)).IsLessThan(Tolerance);
    }

    /// <summary>Malformed parametric tag lengths, exponents and reserved fields are rejected.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MalformedParametricCurvesAreRejected()
    {
        const int FunctionReservedOffset = 10;
        const int ExponentOffset = 12;
        const int PowerTagSize = 16;
        const int FunctionOffset = 8;
        const int MultiplierOffset = 16;
        const int AddendOffset = 20;
        const int OffsetPowerTagSize = 24;
        const int LinearPowerTagSize = 32;
        const int UnsupportedFunction = 99;
        const int FixedMinusOne = -65_536;
        var reserved = CreateProfile(0);
        var zeroExponent = CreateProfile(0);
        var zeroMultiplier = CreateProfile((ushort)ParametricFunction.OffsetPower);
        var negativePowerBase = CreateProfile((ushort)ParametricFunction.LinearPower);
        var unsupported = CreateProfile(0);
        int offset = reserved.Length - PowerTagSize;
        reserved[offset + FunctionReservedOffset] = 1;
        BinaryPrimitives.WriteInt32BigEndian(zeroExponent.AsSpan(offset + ExponentOffset), 0);
        BinaryPrimitives.WriteInt32BigEndian(zeroMultiplier.AsSpan(zeroMultiplier.Length - OffsetPowerTagSize + MultiplierOffset), 0);
        BinaryPrimitives.WriteInt32BigEndian(negativePowerBase.AsSpan(negativePowerBase.Length - LinearPowerTagSize + AddendOffset), FixedMinusOne);
        BinaryPrimitives.WriteUInt16BigEndian(unsupported.AsSpan(offset + FunctionOffset), UnsupportedFunction);
        await Assert.That(() => IccMatrixProfile.Parse(reserved)).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(zeroExponent)).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(zeroMultiplier)).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(negativePowerBase)).Throws<FormatException>();
        await Assert.That(() => IccMatrixProfile.Parse(unsupported)).Throws<NotSupportedException>();
    }

    /// <summary>Builds a profile with all three channels sharing a chosen parametric curve.</summary>
    /// <param name="function">The ICC function number.</param>
    /// <returns>The profile bytes.</returns>
    private static byte[] CreateProfile(ushort function)
    {
        const int HeaderSize = 128;
        const int TableStart = 132;
        const int EntrySize = 12;
        const int TagOffsetField = 4;
        const int TagSizeField = 8;
        const int TagHeaderSize = 12;
        const int FunctionOffset = 8;
        const int SignatureSuffixLength = 3;
        const int FixedScale = 65_536;
        const double Gamma = 2;
        const double Offset = -0.25;
        const double Shift = 0.125;
        const double Slope = 0.5;
        const double Threshold = 0.25;
        double[] values = (ParametricFunction)function switch
        {
            ParametricFunction.Power => [Gamma],
            ParametricFunction.OffsetPower => [Gamma, 1, Offset],
            ParametricFunction.ShiftedPower => [Gamma, 1, Offset, Shift],
            ParametricFunction.LinearPower => [Gamma, 1, 0, Slope, Threshold],
            ParametricFunction.ShiftedLinearPower => [Gamma, 1, 0, Slope, Threshold, Shift, Shift],
            _ => throw new ArgumentOutOfRangeException(nameof(function)),
        };
        byte[] original = StandardColorProfile.Build();
        int curveSize = TagHeaderSize + (sizeof(int) * values.Length);
        byte[] profile = new byte[original.Length + curveSize];
        original.CopyTo(profile, 0);
        BinaryPrimitives.WriteInt32BigEndian(profile, profile.Length);
        int curveOffset = original.Length;
        "para"u8.CopyTo(profile.AsSpan(curveOffset));
        BinaryPrimitives.WriteUInt16BigEndian(profile.AsSpan(curveOffset + FunctionOffset), function);
        for (int i = 0; i < values.Length; i++)
        {
            BinaryPrimitives.WriteInt32BigEndian(profile.AsSpan(curveOffset + TagHeaderSize + (i * sizeof(int))), (int)(values[i] * FixedScale));
        }

        int count = BinaryPrimitives.ReadInt32BigEndian(profile.AsSpan(HeaderSize));
        for (int i = 0; i < count; i++)
        {
            int entry = TableStart + (i * EntrySize);
            if (profile.AsSpan(entry + 1, SignatureSuffixLength).SequenceEqual("TRC"u8))
            {
                BinaryPrimitives.WriteInt32BigEndian(profile.AsSpan(entry + TagOffsetField), curveOffset);
                BinaryPrimitives.WriteInt32BigEndian(profile.AsSpan(entry + TagSizeField), curveSize);
            }
        }

        return profile;
    }
}
