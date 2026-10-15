// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Windows;

namespace DependencyObjectTypesFixture;

/// <summary>Executes unchanged public calls compiled against Microsoft's reference assembly.</summary>
public static class PublicCalls
{
    private const int Count = 8192;
    private static object? _sink;
    private static readonly DependencyProperty NumberProperty = DependencyProperty.Register("Number", typeof(int), typeof(Owner), new PropertyMetadata(17));

    /// <summary>Measures ordinary object construction without consulting the new descriptor.</summary>
    public static string Construction() => Measure("construction", static () => _sink = new DependencyObject());

    /// <summary>Measures warmed property reads.</summary>
    public static string PropertyRead()
    {
        var owner = new Owner();
        return Measure("property-read", () => _sink = owner.GetValue(NumberProperty));
    }

    /// <summary>Measures the existing metadata API.</summary>
    public static string TypeMetadata() => Measure("type-metadata", static () => _sink = NumberProperty.GetMetadata(typeof(Owner)));

    /// <summary>Measures interned runtime descriptor lookup.</summary>
    public static string DescriptorLookup() => Measure("descriptor-lookup", static () => _sink = DependencyObjectType.FromSystemType(typeof(Owner)));

    /// <summary>Measures the instance descriptor getter.</summary>
    public static string DescriptorGetter()
    {
        var owner = new Owner();
        return Measure("descriptor-getter", () => _sink = owner.DependencyObjectType);
    }

    /// <summary>Measures canonical instance metadata dispatch.</summary>
    public static string InstanceMetadata()
    {
        var owner = new Owner();
        return Measure("instance-metadata", () => _sink = NumberProperty.GetMetadata(owner));
    }

    /// <summary>Measures canonical descriptor metadata dispatch.</summary>
    public static string DescriptorMetadata()
    {
        var type = DependencyObjectType.FromSystemType(typeof(Owner));
        return Measure("descriptor-metadata", () => _sink = NumberProperty.GetMetadata(type));
    }

    /// <summary>Checks actual identity, hierarchy and owner-specific metadata.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static string Contract()
    {
        var original = new Owner();
        var derived = new DerivedOwner();
        var other = new OtherOwner();
        var root = DependencyObjectType.FromSystemType(typeof(DependencyObject));
        var type = DependencyObjectType.FromSystemType(typeof(Owner));
        var subclass = derived.DependencyObjectType;
        var metadata = new PropertyMetadata(23);
        NumberProperty.OverrideMetadata(typeof(DerivedOwner), metadata);
        var otherMetadata = new PropertyMetadata(29);
        NumberProperty.AddOwner(typeof(OtherOwner), otherMetadata);
        var coherent = ReferenceEquals(type, original.DependencyObjectType) && ReferenceEquals(subclass.BaseType, type) &&
            ReferenceEquals(type.BaseType, root) && root.BaseType is null && type.SystemType == typeof(Owner) &&
            type.Name == nameof(Owner) && type.Id >= 0 && type.Id != root.Id && type.Id != subclass.Id &&
            type.IsInstanceOfType(derived) && !type.IsInstanceOfType(other) && !type.IsInstanceOfType(null!) &&
            subclass.IsSubclassOf(type) && !type.IsSubclassOf(type) && !type.IsSubclassOf(null!) &&
            ReferenceEquals(NumberProperty.GetMetadata(derived), metadata) &&
            ReferenceEquals(NumberProperty.GetMetadata(subclass), metadata) &&
            ReferenceEquals(NumberProperty.GetMetadata(other), otherMetadata) &&
            Equals(derived.GetValue(NumberProperty), 23) && Equals(other.GetValue(NumberProperty), 29);
        return JsonSerializer.Serialize(new { name = "contract", supported = true, coherent, result = coherent ? 31 : 1 });
    }

    private static string Measure(string name, Action action)
    {
        for (var index = 0; index < 512; index++) action();
        var thread = Environment.CurrentManagedThreadId;
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        for (var index = 0; index < Count; index++) action();
        var ticks = Stopwatch.GetTimestamp() - start;
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        var coherent = _sink is not null && thread == Environment.CurrentManagedThreadId;
        return JsonSerializer.Serialize(new { name, supported = true, coherent, iterations = Count, allocatedBytes = allocated, bytesPerOperation = (double)allocated / Count, elapsedTicks = ticks, stopwatchFrequency = Stopwatch.Frequency, thread });
    }

    private class Owner : DependencyObject;
    private sealed class DerivedOwner : Owner;
    private sealed class OtherOwner : DependencyObject;
}
