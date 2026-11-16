// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
// Adapted from dotnet/wpf v11.0.0, src/Microsoft.DotNet.Wpf/src/PresentationCore/MS/internal/Ink/InkSerializedFormat/MetricEntry.cs.
using System.Buffers.Binary;
using System.Windows.Input;

namespace System.Windows.Ink.Serialization;

#nullable disable annotations

/// <summary>Holds the persisted metrics of one stylus point property.</summary>
internal sealed class MetricEntry
{
    /// <summary>The size of the largest persisted metrics.</summary>
    private const int MaxMetricDataBuffer = 24;

    /// <summary>The stylus point properties whose metrics are only written when they differ from their defaults.</summary>
    private static readonly OptionalMetric[] OptionalMetrics =
    [
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.X, StylusPointPropertyInfoDefaults.X),
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.Y, StylusPointPropertyInfoDefaults.Y),
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.Z, StylusPointPropertyInfoDefaults.Z),
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.NormalPressure, StylusPointPropertyInfoDefaults.NormalPressure),
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.TangentPressure, StylusPointPropertyInfoDefaults.TangentPressure),
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.ButtonPressure, StylusPointPropertyInfoDefaults.ButtonPressure),
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.XTiltOrientation, StylusPointPropertyInfoDefaults.XTiltOrientation),
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.YTiltOrientation, StylusPointPropertyInfoDefaults.YTiltOrientation),
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.AzimuthOrientation, StylusPointPropertyInfoDefaults.AzimuthOrientation),
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.AltitudeOrientation, StylusPointPropertyInfoDefaults.AltitudeOrientation),
        new(KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.TwistOrientation, StylusPointPropertyInfoDefaults.TwistOrientation),
    ];

    /// <summary>Stores the bytes of the metrics.</summary>
    private readonly byte[] _data = new byte[MaxMetricDataBuffer];

    /// <summary>Gets the optional metrics, which are the properties that are only written when they differ from their defaults.</summary>
    internal static ReadOnlySpan<OptionalMetric> Optional => OptionalMetrics;

    /// <summary>Gets or sets the tag of the property.</summary>
    internal uint Tag { get; set; }

    /// <summary>Gets the number of bytes of the metrics.</summary>
    internal uint Size { get; private set; }

    /// <summary>Gets the bytes of the metrics.</summary>
    internal byte[] Data => _data;

    /// <summary>Gets the tags of the properties whose metrics are always written.</summary>
    private static ReadOnlySpan<uint> MustTags =>
    [
        KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.PitchRotation,
        KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.RollRotation,
        KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.YawRotation,
    ];

    /// <summary>Gets the tags of the properties whose metrics are never written.</summary>
    private static ReadOnlySpan<uint> NeverTags =>
    [
        KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.PacketStatus,
        KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.TimerTick,
        KnownIdCache.KnownGuidBaseIndex + (uint)OriginalIsfIdIndex.SerialNumber,
    ];

    /// <summary>Copies persisted metrics into the entry, dropping what does not fit.</summary>
    /// <param name="data">The persisted metrics.</param>
    internal void SetData(byte[] data)
    {
        Size = (uint)Math.Min(data.Length, MaxMetricDataBuffer);
        Array.Copy(data, _data, (int)Size);
    }

    /// <summary>Reports whether another entry holds the same tag and metrics.</summary>
    /// <param name="metricEntry">The entry to compare with.</param>
    /// <returns>Whether the entries are equal.</returns>
    internal bool Compare(MetricEntry metricEntry)
    {
        if (Tag != metricEntry.Tag || Size != metricEntry.Size)
        {
            return false;
        }

        return _data.AsSpan(0, (int)Size).SequenceEqual(metricEntry._data.AsSpan(0, (int)Size));
    }

    /// <summary>Fills the entry for a property and tells how the property is treated.</summary>
    /// <param name="propertyInfo">The metrics of the property.</param>
    /// <param name="tag">The tag of the property.</param>
    /// <returns>When the metrics are written.</returns>
    internal MetricEntryType CreateMetricEntry(StylusPointPropertyInfo propertyInfo, uint tag)
    {
        Tag = tag;
        if (!IsValidMetricEntry(propertyInfo, tag, out var type, out var index))
        {
            return type;
        }

        if (type == MetricEntryType.Optional)
        {
            Initialize(propertyInfo, OptionalMetrics[index].PropertyMetrics);
        }
        else
        {
            Initialize(propertyInfo, StylusPointPropertyInfoDefaults.DefaultValue);
        }

        return type;
    }

    /// <summary>Tells whether the metrics of a property are written, and in which way.</summary>
    /// <param name="propertyInfo">The metrics of the property.</param>
    /// <param name="tag">The tag of the property.</param>
    /// <param name="metricEntryType">Receives when the metrics are written.</param>
    /// <param name="index">Receives the position of the property in the optional properties.</param>
    /// <returns>Whether the metrics differ from the defaults and are written.</returns>
    private static bool IsValidMetricEntry(StylusPointPropertyInfo propertyInfo, uint tag, out MetricEntryType metricEntryType, out int index)
    {
        index = 0;
        var neutral = StylusPointPropertyInfoDefaults.DefaultValue;
        if (tag >= KnownIdCache.CustomGuidBaseIndex)
        {
            metricEntryType = MetricEntryType.Custom;
            return !SameMetrics(propertyInfo, neutral);
        }

        if (NeverTags.Contains(tag))
        {
            metricEntryType = MetricEntryType.Never;
            return false;
        }

        if (MustTags.Contains(tag))
        {
            metricEntryType = MetricEntryType.Must;
            return !SameMetrics(propertyInfo, neutral);
        }

        for (var optional = 0; optional < OptionalMetrics.Length; optional++)
        {
            if (OptionalMetrics[optional].Tag != tag)
            {
                continue;
            }

            metricEntryType = MetricEntryType.Optional;
            index = optional;
            return !SameMetrics(propertyInfo, OptionalMetrics[optional].PropertyMetrics);
        }

        metricEntryType = MetricEntryType.Must;
        return true;
    }

    /// <summary>Reports whether two property metrics hold the same range, unit and resolution.</summary>
    /// <param name="left">The first metrics.</param>
    /// <param name="right">The second metrics.</param>
    /// <returns>Whether the metrics are equal.</returns>
    private static bool SameMetrics(StylusPointPropertyInfo left, StylusPointPropertyInfo right) =>
        left.Minimum == right.Minimum
        && left.Maximum == right.Maximum
        && left.Unit == right.Unit
        && IsfMath.AreClose(left.Resolution, right.Resolution);

    /// <summary>Writes the metrics that differ from the defaults into the entry.</summary>
    /// <param name="originalInfo">The metrics of the property.</param>
    /// <param name="defaultInfo">The default metrics.</param>
    private void Initialize(StylusPointPropertyInfo originalInfo, StylusPointPropertyInfo defaultInfo)
    {
        Size = 0;
        using var strm = new MemoryStream(_data);
        if (!IsfMath.AreClose(originalInfo.Resolution, defaultInfo.Resolution))
        {
            Size += SerializationHelper.SignEncode(strm, originalInfo.Minimum);
            Size += SerializationHelper.SignEncode(strm, originalInfo.Maximum);
            Size += SerializationHelper.Encode(strm, (uint)originalInfo.Unit);
            Span<byte> resolution = stackalloc byte[(int)IsfNative.SizeOfFloat];
            BinaryPrimitives.WriteSingleLittleEndian(resolution, originalInfo.Resolution);
            strm.Write(resolution);
            Size += IsfNative.SizeOfFloat;
        }
        else if (originalInfo.Unit != defaultInfo.Unit)
        {
            Size += SerializationHelper.SignEncode(strm, originalInfo.Minimum);
            Size += SerializationHelper.SignEncode(strm, originalInfo.Maximum);
            Size += SerializationHelper.Encode(strm, (uint)originalInfo.Unit);
        }
        else if (originalInfo.Maximum != defaultInfo.Maximum)
        {
            Size += SerializationHelper.SignEncode(strm, originalInfo.Minimum);
            Size += SerializationHelper.SignEncode(strm, originalInfo.Maximum);
        }
        else if (originalInfo.Minimum != defaultInfo.Minimum)
        {
            Size += SerializationHelper.SignEncode(strm, originalInfo.Minimum);
        }
    }
}

#nullable restore annotations
