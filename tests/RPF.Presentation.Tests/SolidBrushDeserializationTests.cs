// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF BAML brush tags, cache identity and invariant numeric brush conversion.</summary>
public sealed class SolidBrushDeserializationTests
{
    /// <summary>The packed ARGB brush tag.</summary>
    private const byte PackedTag = 1;

    /// <summary>The string brush tag.</summary>
    private const byte StringTag = 2;

    /// <summary>A packed opaque red color sharing Brushes.Red.</summary>
    private const uint PackedRed = 0xFFFF_0000;

    /// <summary>A packed color with independently distinguishable alpha and RGB channels.</summary>
    private const uint PackedChannels = 0x1234_5678;

    /// <summary>The expected alpha channel.</summary>
    private const byte Alpha = 0x12;

    /// <summary>The expected red channel.</summary>
    private const byte Red = 0x34;

    /// <summary>The expected green channel.</summary>
    private const byte Green = 0x56;

    /// <summary>The expected blue channel.</summary>
    private const byte Blue = 0x78;

    /// <summary>The linear test channel.</summary>
    private const float LinearChannel = 0.5F;

    /// <summary>A trailing record marker that must remain available after brush decoding.</summary>
    private const byte TrailingMarker = 73;

    /// <summary>Packed values preserve all channels and share frozen brush instances.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PackedColorsAreFrozenAndCached()
    {
        var first = Read(PackedTag, static writer => writer.Write(PackedChannels));
        var second = Read(PackedTag, static writer => writer.Write(PackedChannels));
        await Assert.That(first.Color).IsEqualTo(Color.FromArgb(Alpha, Red, Green, Blue));
        await Assert.That(first.IsFrozen).IsTrue();
        await Assert.That(first).IsSameReferenceAs(second);
        await Assert.That(Read(PackedTag, static writer => writer.Write(PackedRed))).IsSameReferenceAs(Brushes.Red);
    }

    /// <summary>Named strings share the canonical frozen brushes; hexadecimal strings stay mutable.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task StringKindsPreserveCacheAndMutability()
    {
        await Assert.That(Read(StringTag, static writer => writer.Write(" red "))).IsSameReferenceAs(Brushes.Red);
        var first = Read(StringTag, static writer => writer.Write("#F00"));
        var second = Read(StringTag, static writer => writer.Write("#F00"));
        await Assert.That(first.Color).IsEqualTo(Colors.Red);
        await Assert.That(first.IsFrozen).IsFalse();
        await Assert.That(first).IsNotSameReferenceAs(second);
    }

    /// <summary>String decoding uses invariant scRGB syntax independently of ambient culture.</summary>
    /// <param name="cultureName">The ambient culture to exercise.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("fr-FR")]
    [Arguments("de-DE")]
    public async Task StringNumbersAreInvariant(string cultureName)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            var brush = Read(StringTag, static writer => writer.Write("sc#1, 0.5, 0.5, 0.5"));
            await Assert.That(brush.Color.ScR).IsEqualTo(LinearChannel);
            await Assert.That(brush.IsFrozen).IsFalse();
            var converted = (SolidColorBrush)new BrushConverter().ConvertFrom(null!, CultureInfo.CurrentCulture, "sc#1, 0.5, 0.5, 0.5");
            await Assert.That(converted.Color).IsEqualTo(brush.Color);
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }

    /// <summary>Unknown tags preserve WPF's generic exception and English resource text.</summary>
    /// <param name="tag">The unsupported tag.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments((byte)0)]
    [Arguments(byte.MaxValue)]
    public async Task UnknownTagThrowsCanonicalException(byte tag)
    {
        Exception? failure = null;
        try
        {
            _ = Read(tag, static _ => { });
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        await Assert.That(failure?.GetType()).IsEqualTo(typeof(Exception));
        await Assert.That(failure?.Message).IsEqualTo("Unrecognized brush type in BAML file.");
    }

    /// <summary>Incomplete fields preserve BinaryReader errors and malformed strings fail parsing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TruncatedAndMalformedPayloadsFail()
    {
        await Assert.That(static () => Read(PackedTag, static _ => { })).Throws<EndOfStreamException>();
        await Assert.That(static () => Read(StringTag, static _ => { })).Throws<EndOfStreamException>();
        await Assert.That(static () => Read(StringTag, static writer => writer.Write(string.Empty))).Throws<FormatException>();
        await Assert.That(static () => Read(StringTag, static writer => writer.Write("not-a-color"))).Throws<FormatException>();
        await Assert.That(static () => SolidColorBrush.DeserializeFrom(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>The public method preserves WPF's return type, parameter name and nullable-oblivious metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MethodMetadataMatchesWpf()
    {
        var method = typeof(SolidColorBrush).GetMethod(nameof(SolidColorBrush.DeserializeFrom), [typeof(BinaryReader)])!;
        NullabilityInfoContext context = new();
        await Assert.That(method.ReturnType).IsEqualTo(typeof(object));
        await Assert.That(method.GetParameters()[0].Name).IsEqualTo("reader");
        await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        await Assert.That(context.Create(method.GetParameters()[0]).ReadState).IsEqualTo(NullabilityState.Unknown);
        var formatting = typeof(Brush).GetInterfaceMap(typeof(IFormattable)).TargetMethods[0];
        await Assert.That(formatting.GetParameters()[1].Name).IsEqualTo("provider");
    }

    /// <summary>Decoding consumes exactly one brush and preserves the caller's reader.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReaderRemainsOpenAtNextRecord()
    {
        await using MemoryStream stream = new();
        await using (BinaryWriter writer = new(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(PackedTag);
            writer.Write(PackedRed);
            writer.Write(TrailingMarker);
        }

        stream.Position = 0;
        using BinaryReader reader = new(stream);
        _ = SolidColorBrush.DeserializeFrom(reader);
        await Assert.That(reader.ReadByte()).IsEqualTo(TrailingMarker);
        await Assert.That(stream.CanRead).IsTrue();
    }

    /// <summary>An absent tag propagates an end-of-stream error before reading any payload.</summary>
    /// <returns>The asynchronous assertion.</returns>
    [Test]
    public async Task EmptyStreamFailsWithoutInventingBrush()
    {
        await using MemoryStream stream = new();
        using BinaryReader reader = new(stream);
        await Assert.That(() => SolidColorBrush.DeserializeFrom(reader)).Throws<EndOfStreamException>();
    }

    /// <summary>Writes a tagged payload and reads it through the public WPF-compatible entry point.</summary>
    /// <param name="tag">The brush encoding tag.</param>
    /// <param name="write">The payload writer.</param>
    /// <returns>The decoded brush.</returns>
    private static SolidColorBrush Read(byte tag, Action<BinaryWriter> write)
    {
        using MemoryStream stream = new();
        using (BinaryWriter writer = new(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(tag);
            write(writer);
        }

        stream.Position = 0;
        using BinaryReader reader = new(stream);
        return (SolidColorBrush)SolidColorBrush.DeserializeFrom(reader);
    }
}
