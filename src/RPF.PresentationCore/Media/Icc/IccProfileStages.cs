// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Buffers.Binary;
using System.Collections.Generic;

namespace System.Windows.Media;

/// <summary>The stages that convert between the device values of one ICC profile and D50 XYZ.</summary>
internal sealed class IccProfileStages
{
    /// <summary>The perceptual rendering intent.</summary>
    internal const int Perceptual = 0;

    /// <summary>The relative colorimetric rendering intent.</summary>
    internal const int RelativeColorimetric = 1;

    /// <summary>The saturation rendering intent.</summary>
    internal const int Saturation = 2;

    /// <summary>The number of channels of a gray profile.</summary>
    private const int GrayChannels = 1;

    /// <summary>The number of channels of an RGB profile.</summary>
    private const int RgbChannels = 3;

    /// <summary>The number of channels of a CMYK profile.</summary>
    private const int CmykChannels = 4;

    /// <summary>The number of rendering intents with a lookup tag.</summary>
    private const int IntentCount = 3;

    /// <summary>The XYZ tag type signature.</summary>
    private const uint XyzType = 0x58595A20;

    /// <summary>The size of an XYZ tag with one value.</summary>
    private const int XyzTagSize = 20;

    /// <summary>The offset of the XYZ value of an XYZ tag.</summary>
    private const int XyzDataOffset = 8;

    /// <summary>The size of an s15Fixed16 number.</summary>
    private const int FixedSize = 4;

    /// <summary>The scale of an s15Fixed16 number.</summary>
    private const double FixedScale = 65_536;

    /// <summary>The number of entries of a 3x3 matrix.</summary>
    private const int MatrixEntries = 9;

    /// <summary>The gray tone reproduction curve tag.</summary>
    private const uint GrayCurveTag = 0x6B545243;

    /// <summary>The device to connection space tags in order of the intents 0, 1 and 2.</summary>
    private static readonly uint[] ToPcsTags = [0x41324230, 0x41324231, 0x41324232];

    /// <summary>The connection space to device tags in order of the intents 0, 1 and 2.</summary>
    private static readonly uint[] FromPcsTags = [0x42324130, 0x42324131, 0x42324132];

    /// <summary>The red, green and blue colorant tags.</summary>
    private static readonly uint[] ColorantTags = [0x7258595A, 0x6758595A, 0x6258595A];

    /// <summary>The red, green and blue tone reproduction curve tags.</summary>
    private static readonly uint[] CurveTags = [0x72545243, 0x67545243, 0x62545243];

    /// <summary>Initializes a new instance of the <see cref="IccProfileStages"/> class.</summary>
    /// <param name="space">The data colour space.</param>
    /// <param name="toPcs">The stages from device values to XYZ.</param>
    /// <param name="fromPcs">The stages from XYZ to device values, or null when the profile has no such transform.</param>
    /// <param name="unavailableReason">Why there are no stages from XYZ to device values, when that is the case.</param>
    private IccProfileStages(IccColorSpace space, IIccStage[] toPcs, IIccStage[]? fromPcs, string? unavailableReason)
    {
        Space = space;
        ToPcs = toPcs;
        FromPcs = fromPcs;
        FromPcsUnavailableReason = unavailableReason;
    }

    /// <summary>Gets the data colour space.</summary>
    internal IccColorSpace Space { get; }

    /// <summary>Gets the number of device channels.</summary>
    internal int Channels => ChannelCount(Space);

    /// <summary>Gets the stages from normalized device values to D50 XYZ.</summary>
    internal IIccStage[] ToPcs { get; }

    /// <summary>Gets the stages from D50 XYZ to clipped, normalized device values, or null when the profile has no such transform.</summary>
    internal IIccStage[]? FromPcs { get; }

    /// <summary>Gets why the profile cannot be a destination, or null when it can.</summary>
    internal string? FromPcsUnavailableReason { get; }

    /// <summary>Gets the number of channels of a colour space.</summary>
    /// <param name="space">The colour space.</param>
    /// <returns>The channel count.</returns>
    internal static int ChannelCount(IccColorSpace space) => space switch
    {
        IccColorSpace.Gray => GrayChannels,
        IccColorSpace.Rgb => RgbChannels,
        _ => CmykChannels,
    };

    /// <summary>Reads the transforms of a profile.</summary>
    /// <param name="profile">The profile bytes.</param>
    /// <param name="intent">The rendering intent that selects between the lookup tags: 0 perceptual, 1 relative colorimetric, 2 saturation.</param>
    /// <returns>The stages.</returns>
    /// <exception cref="FormatException">The profile is malformed.</exception>
    /// <exception cref="NotSupportedException">The profile has no supported transform.</exception>
    internal static IccProfileStages Read(byte[] profile, int intent = Perceptual)
    {
        var table = IccTagTable.Parse(profile);
        int channels = ChannelCount(table.Space);
        var toPcs = new List<IIccStage>();
        ReadOnlySpan<byte> toTag = Select(table, ToPcsTags, intent);
        if (!toTag.IsEmpty)
        {
            IccLutReader.ReadToPcs(toTag, channels, table.PcsIsLab, toPcs);
        }
        else if (!TryAddMatrixToPcs(table, toPcs))
        {
            throw new NotSupportedException("The ICC profile has no transform from device values to the connection space.");
        }

        List<IIccStage>? fromPcs = null;
        string? reason = null;
        try
        {
            fromPcs = ReadFromPcs(table, channels, intent);
        }
        catch (NotSupportedException exception)
        {
            reason = exception.Message;
        }

        reason ??= fromPcs is null ? "The profile has no transform from the connection space to device values." : null;
        return new(table.Space, [.. toPcs], fromPcs is null ? null : [.. fromPcs], reason);
    }

    /// <summary>Reads the connection space to device transform, if the profile has one.</summary>
    /// <param name="table">The tag table.</param>
    /// <param name="channels">The device channels.</param>
    /// <param name="intent">The rendering intent.</param>
    /// <returns>The stages, or null.</returns>
    private static List<IIccStage>? ReadFromPcs(IccTagTable table, int channels, int intent)
    {
        List<IIccStage> stages = [];
        ReadOnlySpan<byte> fromTag = Select(table, FromPcsTags, intent);
        if (!fromTag.IsEmpty)
        {
            IccLutReader.ReadFromPcs(fromTag, channels, table.PcsIsLab, stages);
            return stages;
        }

        return TryAddMatrixFromPcs(table, stages) ? stages : null;
    }

    /// <summary>Chooses the lookup tag for a rendering intent, falling back to the other intents.</summary>
    /// <param name="table">The tag table.</param>
    /// <param name="tags">The tags in intent order.</param>
    /// <param name="intent">The rendering intent.</param>
    /// <returns>The payload, or an empty span.</returns>
    private static ReadOnlySpan<byte> Select(IccTagTable table, uint[] tags, int intent)
    {
        int first = intent is >= 0 and < IntentCount ? intent : Perceptual;
        ReadOnlySpan<byte> chosen = table.Find(tags[first]);
        for (int index = 0; chosen.IsEmpty && index < IntentCount; index++)
        {
            chosen = table.Find(tags[index]);
        }

        return chosen;
    }

    /// <summary>Adds the gray or matrix and curve stages that map device values to XYZ.</summary>
    /// <param name="table">The tag table.</param>
    /// <param name="stages">Receives the stages.</param>
    /// <returns>Whether the profile has the tags.</returns>
    private static bool TryAddMatrixToPcs(IccTagTable table, List<IIccStage> stages)
    {
        if (table.Space == IccColorSpace.Gray)
        {
            ReadOnlySpan<byte> gray = table.Find(GrayCurveTag);
            if (gray.IsEmpty)
            {
                return false;
            }

            stages.Add(new IccCurveStage([IccCurve.Parse(gray, out _)], inverse: false));
            stages.Add(new IccGrayStage(toXyz: true, lightness: table.PcsIsLab));
            return true;
        }

        if (table.Space != IccColorSpace.Rgb || table.PcsIsLab || !TryReadRgbMatrix(table, out IccCurve[] curves, out double[] matrix))
        {
            return false;
        }

        stages.Add(new IccCurveStage(curves, inverse: false));
        stages.Add(new IccMatrixStage(matrix, stackalloc double[RgbChannels]));
        return true;
    }

    /// <summary>Adds the stages that map XYZ to gray or matrix and curve device values.</summary>
    /// <param name="table">The tag table.</param>
    /// <param name="stages">Receives the stages.</param>
    /// <returns>Whether the profile has the tags and they can be inverted.</returns>
    private static bool TryAddMatrixFromPcs(IccTagTable table, List<IIccStage> stages)
    {
        if (table.Space == IccColorSpace.Gray)
        {
            ReadOnlySpan<byte> gray = table.Find(GrayCurveTag);
            if (gray.IsEmpty)
            {
                return false;
            }

            var grayCurve = IccCurve.Parse(gray, out _);
            RequireMonotone(grayCurve);
            stages.Add(new IccGrayStage(toXyz: false, lightness: table.PcsIsLab));
            stages.Add(new IccCurveStage([grayCurve], inverse: true));
            return true;
        }

        if (table.Space != IccColorSpace.Rgb || table.PcsIsLab || !TryReadRgbMatrix(table, out IccCurve[] curves, out double[] matrix))
        {
            return false;
        }

        Span<double> inverse = stackalloc double[MatrixEntries];
        if (!IccMatrixStage.TryInvert(matrix, inverse))
        {
            throw new NotSupportedException("The destination profile has a singular colorant matrix.");
        }

        foreach (IccCurve curve in curves)
        {
            RequireMonotone(curve);
        }

        stages.Add(new IccMatrixStage(inverse, stackalloc double[RgbChannels]));
        stages.Add(new IccCurveStage(curves, inverse: true));
        return true;
    }

    /// <summary>Rejects a tone curve that cannot be inverted.</summary>
    /// <param name="curve">The curve.</param>
    private static void RequireMonotone(IccCurve curve)
    {
        if (curve.IsMonotone())
        {
            return;
        }

        throw new NotSupportedException("The destination profile has a nonmonotonic tone curve.");
    }

    /// <summary>Reads the colorants and tone curves of an RGB matrix profile.</summary>
    /// <param name="table">The tag table.</param>
    /// <param name="curves">Receives the red, green and blue curves.</param>
    /// <param name="matrix">Receives the nine row-major entries that map linear device values to XYZ.</param>
    /// <returns>Whether all six tags are present.</returns>
    private static bool TryReadRgbMatrix(IccTagTable table, out IccCurve[] curves, out double[] matrix)
    {
        curves = new IccCurve[RgbChannels];
        matrix = new double[MatrixEntries];
        for (int c = 0; c < RgbChannels; c++)
        {
            ReadOnlySpan<byte> colorant = table.Find(ColorantTags[c]);
            ReadOnlySpan<byte> curve = table.Find(CurveTags[c]);
            if (colorant.IsEmpty || curve.IsEmpty)
            {
                return false;
            }

            if (colorant.Length < XyzTagSize || BinaryPrimitives.ReadUInt32BigEndian(colorant) != XyzType)
            {
                throw new FormatException("The ICC colorant tag is malformed.");
            }

            for (int row = 0; row < RgbChannels; row++)
            {
                matrix[(row * RgbChannels) + c] = BinaryPrimitives.ReadInt32BigEndian(colorant[(XyzDataOffset + (row * FixedSize))..]) / FixedScale;
            }

            curves[c] = IccCurve.Parse(curve, out _);
        }

        return true;
    }
}
