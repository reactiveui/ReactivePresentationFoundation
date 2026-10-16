// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Media.Tests;

/// <summary>Verifies finite and symbolic duration arithmetic and serialization.</summary>
public sealed class DurationTests
{
    /// <summary>The second finite tick count.</summary>
    private const long SecondTicks = 2;

    /// <summary>The expected finite addition result.</summary>
    private const long SumTicks = 3;

    /// <summary>The symbolic arithmetic fixture tick count.</summary>
    private const long SymbolicFixtureTicks = 7;

    /// <summary>The serialization precision fixture tick count.</summary>
    private const long SerializationTicks = 123_456_789;

    /// <summary>The short-frame width.</summary>
    private const int ShortFrameWidth = 3;

    /// <summary>The short-frame height.</summary>
    private const int ShortFrameHeight = 2;

    /// <summary>The short-frame valid minimum row stride.</summary>
    private const long ShortFrameStride = 12;

    /// <summary>The short-frame allocation missing its final byte.</summary>
    private const long ShortFrameBytes = 23;

    /// <summary>The negotiated short-frame byte budget.</summary>
    private const long FrameBudgetBytes = 100;

    /// <summary>Automatic is the default, finite zero remains distinct, and Forever is symbolic.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task SymbolicDurationsRemainDistinct()
    {
        var automatic = default(Duration);
        var zero = new Duration(TimeSpan.Zero);
        await Assert.That(automatic).IsEqualTo(Duration.Automatic);
        await Assert.That(zero.HasTimeSpan).IsTrue();
        await Assert.That(automatic.HasTimeSpan).IsFalse();
        await Assert.That(Duration.Forever.HasTimeSpan).IsFalse();
        await Assert.That(automatic == zero).IsFalse();
        await Assert.That(() => automatic.TimeSpan).Throws<InvalidOperationException>();
    }

    /// <summary>Checked finite arithmetic preserves tick precision and rejects negative results.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task FiniteArithmeticPreservesTicks()
    {
        Duration one = TimeSpan.FromTicks(1);
        Duration two = TimeSpan.FromTicks(SecondTicks);
        await Assert.That((one + two).TimeSpan.Ticks).IsEqualTo(SumTicks);
        await Assert.That((two - one).TimeSpan.Ticks).IsEqualTo(1L);
        await Assert.That(() => one - two).ThrowsExactly<ArgumentException>().WithParameterName("timeSpan");
        await Assert.That(() => new Duration(TimeSpan.MaxValue) + one).Throws<OverflowException>();
    }

    /// <summary>Symbolic arithmetic does not invent finite answers.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task SymbolicArithmeticIsExplicit()
    {
        var finite = new Duration(TimeSpan.FromTicks(SymbolicFixtureTicks));
        await Assert.That(Duration.Forever + finite).IsEqualTo(Duration.Forever);
        await Assert.That(Duration.Automatic + Duration.Forever).IsEqualTo(Duration.Automatic);
        await Assert.That(Duration.Forever.Subtract(Duration.Forever)).IsEqualTo(Duration.Automatic);
        await Assert.That(finite - Duration.Forever).IsEqualTo(Duration.Automatic);
        await Assert.That(Duration.Automatic < finite).IsFalse();
        await Assert.That(Duration.Automatic > finite).IsFalse();
        await Assert.That(Duration.Compare(Duration.Automatic, finite) < 0).IsTrue();
    }

    /// <summary>All three kinds can roundtrip through XAML-style text and instance descriptors.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task ConverterRoundtripsKindsAndPrecision()
    {
        var converter = TypeDescriptor.GetConverter(typeof(Duration));
        foreach (var value in new[] { Duration.Automatic, Duration.Forever, new Duration(TimeSpan.FromTicks(SerializationTicks)) })
        {
            var text = converter.ConvertToInvariantString(value)!;
            var parsed = (Duration)converter.ConvertFromInvariantString(text)!;
            var descriptor = (InstanceDescriptor)converter.ConvertTo(null, CultureInfo.InvariantCulture, value, typeof(InstanceDescriptor))!;
            await Assert.That(parsed).IsEqualTo(value);
            await Assert.That((Duration)descriptor.Invoke()!).IsEqualTo(value);
        }
    }

    /// <summary>Malformed frames fail before pointer access or slice construction.</summary>
    /// <returns>Completion of the assertions.</returns>
    [Test]
    public async Task FrameDescriptorRejectsOverflowAndShortRows()
    {
        var shortFrame = new MediaFrameDescriptor(1, 1, TimeSpan.Zero, null, ShortFrameWidth, ShortFrameHeight, ShortFrameStride, ShortFrameBytes);
        var hugeFrame = shortFrame with { Height = int.MaxValue, RowBytes = long.MaxValue, ByteLength = long.MaxValue };
        await Assert.That(() => shortFrame.Validate(FrameBudgetBytes)).Throws<InvalidDataException>();
        await Assert.That(() => hugeFrame.Validate(long.MaxValue)).Throws<OverflowException>();
    }
}
