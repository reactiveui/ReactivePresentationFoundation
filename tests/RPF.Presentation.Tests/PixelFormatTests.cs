// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel.Design.Serialization;
using System.Globalization;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

#nullable disable annotations

/// <summary>Checks pixel format identity and converter behavior.</summary>
public sealed class PixelFormatTests
{
    /// <summary>The canonical four-channel byte layout name.</summary>
    private const string BgraName = "Bgra32";

    /// <summary>The parsing constructor parameter name.</summary>
    private const string FormatParameter = "pixelFormatString";

    /// <summary>Every named format roundtrips independently of caller culture.</summary>
    [Test]
    public void EveryBuiltInFormatRoundtripsAndHasConsistentStorage()
    {
        const int ByteBits = 8;
        const int ByteRounding = ByteBits - 1;
        var converter = new PixelFormatConverter();
        foreach (var property in typeof(PixelFormats).GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static))
        {
            var format = (PixelFormat)property.GetValue(null)!;
            Require(format.ToString() == property.Name);
            Require(Equals(converter.ConvertFromString(property.Name.ToLowerInvariant()), format));
            if (format == PixelFormats.Default)
            {
                continue;
            }

            Require(format.BitsPerPixel > 0);
            var masks = format.Masks;
            Require(masks.Count > 0);
            foreach (var mask in masks)
            {
                Require(mask.Mask.Count == (format.BitsPerPixel + ByteRounding) / ByteBits);
            }
        }
    }

    /// <summary>Unspecified layouts cannot supply native component metadata.</summary>
    [Test]
    public void UnspecifiedFormatsRejectComponentMetadata()
    {
        PixelFormat empty = default;
        Reject<NotSupportedException>(() => _ = empty.BitsPerPixel);
        Reject<NotSupportedException>(() => _ = empty.Masks);
        Reject<NotSupportedException>(static () => _ = PixelFormats.Default.BitsPerPixel);
        Reject<NotSupportedException>(static () => _ = PixelFormats.Default.Masks);
    }

    /// <summary>Distinguishes an uninitialized format from the built-in default.</summary>
    [Test]
    public void DefaultIdentitiesAreDistinct()
    {
        Require(System.ComponentModel.TypeDescriptor.GetConverter(typeof(PixelFormat)) is PixelFormatConverter);
        PixelFormat empty = default;
        Require(empty != PixelFormats.Default);
        Require(empty.ToString() == PixelFormats.Default.ToString());
        Require(empty.GetHashCode() == Guid.Empty.GetHashCode());
        Require(PixelFormats.Default.GetHashCode() == new Guid("6fddc324-4e03-4bfe-b185-3d77768dc900").GetHashCode());
    }

    /// <summary>Checks case-insensitive parsing with no whitespace or numeric enum tolerance.</summary>
    [Test]
    public void ParsingAndCulturePreserveWpfRules()
    {
        PixelFormatConverter converter = new();
        Require(Equals(converter.ConvertFrom(null, CultureInfo.GetCultureInfo("tr-TR"), "indexed1"), PixelFormats.Indexed1));
        Require(converter.ConvertFromString(null) is null);
        Require(converter.ConvertFrom(null, CultureInfo.InvariantCulture, null) is null);
        Require(!converter.CanConvertFrom(null, typeof(InstanceDescriptor)));
        Reject<ArgumentException>(() => converter.ConvertFromString(" Bgr24"), FormatParameter);
        Reject<ArgumentException>(() => converter.ConvertFromString("12"), FormatParameter);
        Reject<ArgumentException>(() => converter.ConvertFromString("Extended"), "format");
        Reject<ArgumentNullException>(() => converter.ConvertFrom(null, null, new()), FormatParameter);
    }

    /// <summary>Checks native identity, bit counts, channel order and independent mask snapshots.</summary>
    [Test]
    public void BuiltInMasksAreReadOnlyIndependentSnapshots()
    {
        const int BgrBits = 16;
        const int ChannelCount = 3;
        const byte BlueMask = 0x1f;
        const byte GreenLowMask = 0xe0;
        const byte GreenHighMask = 0x07;
        const byte RedHighMask = 0xf8;
        const int RedChannel = 2;
        PixelFormat format = PixelFormats.Bgr565;
        Require(format.BitsPerPixel == BgrBits);
        Require(format.Masks.Count == ChannelCount);
        Require(format.Masks[0].Mask[0] == BlueMask && format.Masks[0].Mask[1] == 0);
        Require(format.Masks[1].Mask[0] == GreenLowMask && format.Masks[1].Mask[1] == GreenHighMask);
        Require(format.Masks[RedChannel].Mask[0] == 0 && format.Masks[RedChannel].Mask[1] == RedHighMask);
        Require(!ReferenceEquals(format.Masks, format.Masks));
        Reject<NotSupportedException>(() => format.Masks[0].Mask[0] = 0);
        Reject<NotSupportedException>(() => format.Masks.Clear());
        Require(format.GetHashCode() == new Guid("6fddc324-4e03-4bfe-b185-3d77768dc90a").GetHashCode());
    }

    /// <summary>Checks converter result types and exception precedence.</summary>
    [Test]
    public void ConverterPreservesDescriptorAndValidationBehavior()
    {
        PixelFormatConverter converter = new();
        Require(converter.CanConvertTo(null, typeof(InstanceDescriptor)));
        Require(Equals(converter.ConvertTo(null, CultureInfo.InvariantCulture, PixelFormats.Bgra32, typeof(string)), BgraName));
        InstanceDescriptor descriptor = (InstanceDescriptor)converter.ConvertTo(null, null, PixelFormats.Bgra32, typeof(InstanceDescriptor));
        Require(descriptor.MemberInfo is null);
        Require(descriptor.Arguments.Count == 1);
        foreach (var argument in descriptor.Arguments)
        {
            Require(Equals(argument, BgraName));
        }

        Reject<ArgumentNullException>(() => converter.ConvertTo(null, null, null, null), "destinationType");
        Reject<ArgumentNullException>(() => converter.ConvertTo(null, null, null, typeof(string)), "value");
        Reject<ArgumentException>(() => converter.ConvertTo(null, null, string.Empty, typeof(string)));
        Reject<NotSupportedException>(() => converter.ConvertTo(null, null, PixelFormats.Bgra32, typeof(int)));
    }

    /// <summary>Requires a condition to hold.</summary>
    /// <param name="condition">The observed condition.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("Pixel format behavior differs from the canonical contract.");
    }

    /// <summary>Requires the specified exception and optional parameter.</summary>
    /// <typeparam name="TException">The required exception type.</typeparam>
    /// <param name="action">The operation.</param>
    /// <param name="parameter">The required argument parameter, if specified.</param>
    private static void Reject<TException>(Action action, string parameter = null)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException exception)
        {
            Require(parameter is null || (exception is ArgumentException argument && argument.ParamName == parameter));
            return;
        }

        throw new InvalidOperationException("The expected pixel format exception was not thrown.");
    }
}
