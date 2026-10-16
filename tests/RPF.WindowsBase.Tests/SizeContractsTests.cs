// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Markup;

namespace RPF.WindowsBase.Tests;

/// <summary>Exercises canonical dimensions and the immutable empty sentinel.</summary>
[System.Diagnostics.CodeAnalysis.SuppressMessage("Globalization", "CA1305", Justification = "Tests deliberately exercise the canonical invariant Parse overload and default ToString contract.")]
public sealed class SizeContractsTests
{
    /// <summary>The invariant empty sentinel representation.</summary>
    private const string EmptyText = "Empty";

    /// <summary>The FractionalWidth fixture value.</summary>
    private const double FractionalWidth = 1.5;

    /// <summary>The FractionalHeight fixture value.</summary>
    private const double FractionalHeight = 2.25;

    /// <summary>The OriginalWidth fixture value.</summary>
    private const double OriginalWidth = 3;

    /// <summary>The OriginalHeight fixture value.</summary>
    private const double OriginalHeight = 4;

    /// <summary>The UpdatedWidth fixture value.</summary>
    private const double UpdatedWidth = 5;

    /// <summary>The UpdatedHeight fixture value.</summary>
    private const double UpdatedHeight = 6;

    /// <summary>Dimensions mutate and preserve existing deconstruction and canonical conversions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DimensionsMutateAndConvert()
    {
        var size = new Size(OriginalWidth, OriginalHeight) { Width = UpdatedWidth, Height = UpdatedHeight };
        var (width, height) = size;
        await Assert.That(width).IsEqualTo(UpdatedWidth);
        await Assert.That(height).IsEqualTo(UpdatedHeight);
        await Assert.That((Point)size).IsEqualTo(new(UpdatedWidth, UpdatedHeight));
        await Assert.That((Vector)size).IsEqualTo(new(UpdatedWidth, UpdatedHeight));
        await Assert.That(default(Size).IsEmpty).IsFalse();
    }

    /// <summary>The empty size has negative infinite dimensions and rejects dimension mutation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptySentinelRemainsImmutable()
    {
        var empty = Size.Empty;
        await Assert.That(empty.IsEmpty).IsTrue();
        await Assert.That(double.IsNegativeInfinity(empty.Width) && double.IsNegativeInfinity(empty.Height)).IsTrue();
        await Assert.That(empty.GetHashCode()).IsEqualTo(0);
        await Assert.That(empty.ToString()).IsEqualTo(EmptyText);
        await Assert.That(Size.Parse(" Empty ")).IsEqualTo(empty);
        await Assert.That(Capture(() => empty.Width = 0) is InvalidOperationException).IsTrue();
        await Assert.That(Capture(() => empty.Height = 0) is InvalidOperationException).IsTrue();
        await Assert.That((Vector)empty).IsEqualTo(new(double.NegativeInfinity, double.NegativeInfinity));
    }

    /// <summary>Negative dimensions are rejected while NaN and positive infinity remain valid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DimensionValidationAndNaNEqualityFollowWpf()
    {
        var size = new Size(OriginalWidth, OriginalHeight);
        await Assert.That(Capture(static () => _ = new Size(-1, 0)) is ArgumentException).IsTrue();
        await Assert.That(Capture(static () => _ = new Size(0, -1)) is ArgumentException).IsTrue();
        await Assert.That(Capture(() => size.Width = -1) is ArgumentException).IsTrue();
        await Assert.That(Capture(() => size.Height = -1) is ArgumentException).IsTrue();
        await Assert.That(size).IsEqualTo(new(OriginalWidth, OriginalHeight));
        var first = new Size(double.NaN, double.PositiveInfinity);
        var second = new Size(double.NaN, double.PositiveInfinity);
        await Assert.That(first.IsEmpty).IsFalse();
        await Assert.That(first.Equals(second)).IsTrue();
        await Assert.That(Size.Equals(first, second)).IsTrue();
        await Assert.That(first == second).IsFalse();
        await Assert.That(first.GetHashCode()).IsEqualTo(second.GetHashCode());
    }

    /// <summary>Text conversion handles culture while XAML serialization stays invariant.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CultureAndSerializationRoundTrip()
    {
        var size = new Size(FractionalWidth, FractionalHeight);
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var converter = TypeDescriptor.GetConverter(typeof(Size));
        await Assert.That((Size)converter.ConvertFrom(null, culture, "1.5,2.25")!).IsEqualTo(size);
        await Assert.That((string)converter.ConvertTo(null, culture, size, typeof(string))!).IsEqualTo("1,5;2,25");
        await Assert.That(Size.Parse("1.5 2.25")).IsEqualTo(size);
        await Assert.That(((IFormattable)size).ToString("F1", CultureInfo.InvariantCulture)).IsEqualTo("1.5,2.2");
        var serializer = ValueSerializer.GetSerializerFor(typeof(Size));
        await Assert.That(serializer is System.Windows.Converters.SizeValueSerializer).IsTrue();
        await Assert.That(serializer!.ConvertToString(size, null)).IsEqualTo("1.5,2.25");
        await Assert.That((Size)serializer.ConvertFromString(EmptyText, null)).IsEqualTo(Size.Empty);
        await Assert.That(Capture(static () => Size.Parse("empty")) is FormatException).IsTrue();
        await Assert.That(Capture(static () => Size.Parse("1,2,3")) is InvalidOperationException).IsTrue();
        await Assert.That(Capture(static () => Size.Parse(null!)) is InvalidOperationException).IsTrue();
        await Assert.That(Capture(static () => Size.Parse("1,,2")) is InvalidOperationException).IsTrue();
        await Assert.That(Capture(() => converter.ConvertFrom(null, culture, "1,5;2,25")) is FormatException).IsTrue();
        await Assert.That(converter.CanConvertFrom(typeof(System.ComponentModel.Design.Serialization.InstanceDescriptor))).IsTrue();
        await Assert.That(Capture(() => serializer.ConvertFromString(null!, null)) is NotSupportedException).IsTrue();
    }

    /// <summary>Custom numeric formatting is used for ordinary dimensions while Empty bypasses it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomFormatterAndEmptySentinel()
    {
        var provider = new GeometryFormattingProvider();
        await Assert.That(Size.Empty.ToString(provider)).IsEqualTo(EmptyText);
        await Assert.That(provider.Calls.Count).IsEqualTo(0);
        await Assert.That(new Size(FractionalWidth, FractionalHeight).ToString(provider)).IsEqualTo("<1.5><;><2.25>");
        await Assert.That(string.Join(',', provider.Calls)).IsEqualTo("Double:(null),Char:(null),Double:(null)");
    }

    /// <summary>Records an exception without masking an unexpectedly successful operation.</summary>
    /// <param name="action">The operation to inspect.</param>
    /// <returns>The thrown exception, or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
