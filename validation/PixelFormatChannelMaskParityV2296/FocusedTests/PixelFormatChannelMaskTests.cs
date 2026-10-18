// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Collections.ObjectModel;
using System.Reflection;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Checks source-derived WPF mask behavior and genuine assembly API metadata.</summary>
public sealed class PixelFormatChannelMaskTests
{
    /// <summary>Defaults preserve null and participate in equality and hash collections.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultAndEmptyAreEqualButExposeDifferentMaskValues()
    {
        PixelFormatChannelMask value = default;
        var empty = Create([]);
        await Assert.That(value.Mask is null).IsTrue();
        await Assert.That(empty.Mask is ReadOnlyCollection<byte> && empty.Mask.Count == 0).IsTrue();
        await Assert.That(PixelFormatChannelMask.Equals(value, empty)).IsTrue();
        await Assert.That(value == empty && !(value != empty)).IsTrue();
        await Assert.That(value.Equals((object)empty)).IsTrue();
        await Assert.That(value.Equals(null) || value.Equals(Array.Empty<byte>())).IsFalse();
        await Assert.That(value.GetHashCode()).IsEqualTo(0);
        await Assert.That(empty.GetHashCode()).IsEqualTo(0);
        await Assert.That(new HashSet<PixelFormatChannelMask> { value, empty }.Count).IsEqualTo(1);
    }

    /// <summary>All equality entry points distinguish content, length, and order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EqualityUsesOrderedByteContentAndLength()
    {
        var value = Create([1, 2, 3]);
        var same = Create([1, 2, 3]);
        await Assert.That(value == same && value.Equals((object)same)).IsTrue();
        await Assert.That(EqualityComparer<PixelFormatChannelMask>.Default.Equals(value, same)).IsTrue();
        await Assert.That(value != Create([3, 2, 1])).IsTrue();
        await Assert.That(value != Create([1, 2, 3, 0])).IsTrue();
        await Assert.That(Create([0]) != default(PixelFormatChannelMask)).IsTrue();
        await Assert.That(Create([1, 2]) != Create([9, 2])).IsTrue();
    }

    /// <summary>Copies share constructor storage while every getter freezes a new independent snapshot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorAndValueCopiesAliasBytesButMaskGetterClones()
    {
        byte[] bytes = [1, 2, 3, 4, 5];
        var value = Create(bytes);
        var copy = value;
        var first = value.Mask;
        var second = value.Mask;
        await Assert.That(first is ReadOnlyCollection<byte>).IsTrue();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
        await Assert.That(first.IsReadOnly && ((IList)first).IsReadOnly && ((IList)first).IsFixedSize).IsTrue();
        bytes[1] = 9;
        await Assert.That(first[1]).IsEqualTo((byte)2);
        await Assert.That(second[1]).IsEqualTo((byte)2);
        await Assert.That(value.Mask[1]).IsEqualTo((byte)9);
        await Assert.That(copy.Mask[1]).IsEqualTo((byte)9);
        await Assert.That(value.GetHashCode()).IsEqualTo(12032);
        await Assert.That(value == copy).IsTrue();
        byte[] destination = new byte[first.Count];
        first.CopyTo(destination, 0);
        destination[0] = 99;
        await Assert.That(first[0]).IsEqualTo((byte)1);
        await Assert.That(value.Mask[0]).IsEqualTo((byte)1);
        await Assert.That(Rejects(() => first[0] = 8)).IsTrue();
        await Assert.That(Rejects(() => first.Add(8))).IsTrue();
        await Assert.That(Rejects(() => first.Clear())).IsTrue();
        await Assert.That(Rejects(() => first.Insert(0, 8))).IsTrue();
        await Assert.That(Rejects(() => first.Remove(1))).IsTrue();
        await Assert.That(Rejects(() => first.RemoveAt(0))).IsTrue();
        await Assert.That(Rejects(() => ((IList)first)[0] = (byte)8)).IsTrue();
    }

    /// <summary>Hashing preserves first-byte collisions and signed Int32 accumulation overflow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HashUsesCanonicalWeightsIncludingOverflow()
    {
        await Assert.That(Create([255]).GetHashCode()).IsEqualTo(0);
        await Assert.That(Create([1, 2, 3]).GetHashCode()).IsEqualTo(2048);
        await Assert.That(Create([99, 2, 3]).GetHashCode()).IsEqualTo(2048);
        await Assert.That(Create([1, 2, 3, 4, 5]).GetHashCode()).IsEqualTo(10240);
        var overflowing = new byte[258];
        Array.Fill(overflowing, byte.MaxValue);
        await Assert.That(Create(overflowing).GetHashCode()).IsEqualTo(-2130739456);
    }

    /// <summary>The public contract avoids extra interfaces, constructors, readonly or nullable attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicContractMatchesPinnedRuntimeMetadata()
    {
        var type = typeof(PixelFormatChannelMask);
        const BindingFlags members = BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly;
        await Assert.That(type.IsValueType && type.IsPublic && type.IsLayoutSequential).IsTrue();
        await Assert.That(type.GetInterfaces().Length).IsEqualTo(0);
        await Assert.That(type.GetConstructors().Length).IsEqualTo(0);
        await Assert.That(type.GetCustomAttributesData().Count).IsEqualTo(0);
        await Assert.That(type.GetMethods(members).Length).IsEqualTo(6);
        await Assert.That(type.GetProperties(members).Length).IsEqualTo(1);
        await Assert.That(type.GetFields(members).Length).IsEqualTo(0);
        var mask = type.GetProperty(nameof(PixelFormatChannelMask.Mask))!;
        await Assert.That(mask.PropertyType == typeof(IList<byte>) && mask.SetMethod is null).IsTrue();
        await Assert.That(new NullabilityInfoContext().Create(mask).ReadState == NullabilityState.Unknown).IsTrue();
        foreach (var method in type.GetMethods(members))
        {
            await Assert.That(method.GetCustomAttributesData().Count).IsEqualTo(0);
        }

        var equality = type.GetMethod(nameof(PixelFormatChannelMask.Equals), BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly, [type, type])!;
        await Assert.That(equality.GetParameters()[0].Name).IsEqualTo("left");
        await Assert.That(equality.GetParameters()[1].Name).IsEqualTo("right");
        var objectEquality = type.GetMethod(nameof(PixelFormatChannelMask.Equals), [typeof(object)])!;
        await Assert.That(objectEquality.GetParameters()[0].Name).IsEqualTo("obj");
        await Assert.That(new NullabilityInfoContext().Create(objectEquality.GetParameters()[0]).ReadState == NullabilityState.Unknown).IsTrue();
    }

    /// <summary>Uses the canonical internal constructor without adding public surface or PixelFormat stubs.</summary>
    private static PixelFormatChannelMask Create(byte[] bytes) =>
        (PixelFormatChannelMask)typeof(PixelFormatChannelMask)
            .GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, binder: null, [typeof(byte[])], modifiers: null)!
            .Invoke([bytes]);

    /// <summary>Reports whether a collection mutation was rejected with the BCL exception.</summary>
    private static bool Rejects(Action action)
    {
        try
        {
            action();
            return false;
        }
        catch (NotSupportedException)
        {
            return true;
        }
    }
}
