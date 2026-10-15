// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Diagnostics;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;

namespace DependencyObjectEqualityFixture;

/// <summary>Exercises genuine WPF identity APIs without relying on a platform-specific hash number.</summary>
public static class EqualityCalls
{
    /// <summary>The non-default property value.</summary>
    private const int AssignedValue = 17;

    /// <summary>The positive control payload size.</summary>
    private const int PositiveControlBytes = 4096;

    /// <summary>The number of distinct reference keys.</summary>
    private const int KeyCount = 2;

    /// <summary>The finite independent thread completion limit.</summary>
    private const int WorkerTimeoutSeconds = 10;

    /// <summary>The independently writable property used during identity checks.</summary>
    private static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        "IdentityFixtureValue",
        typeof(int),
        typeof(DependencyObject),
        new(0));

    /// <summary>Prevents elimination of an observed allocation control.</summary>
    private static object? _sink;

    /// <summary>Retains actual identity hash results without boxing in the measured loop.</summary>
    private static int _hashSink;

    /// <summary>Verifies same-instance identity, distinct keys and stable identity through actual value changes.</summary>
    /// <returns>Whether ordinary identity and membership remain coherent.</returns>
    public static bool Identity()
    {
        var first = new DependencyObject();
        var second = new DependencyObject();
        var map = new Dictionary<DependencyObject, int> { [first] = 1, [second] = KeyCount };
        var hash = first.GetHashCode();
        first.SetValue(ValueProperty, AssignedValue);
        first.ClearValue(ValueProperty);
        return Same(first, first) && !Same(first, second) && !Same(first, null) &&
            first.GetHashCode() == hash && map.Count == KeyCount && map[first] == 1 && map[second] == KeyCount;
    }

    /// <summary>Checks that ordinary identity operations gain no dependency-property owner access guard.</summary>
    /// <returns>The observed existing RPF boundary on a real independent thread.</returns>
    public static bool ForeignIdentity()
    {
        var target = new DependencyObject();
        var hash = target.GetHashCode();
        var valid = false;
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                valid = Same(target, target) && !Same(target, null) && target.GetHashCode() == hash;
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        }) { IsBackground = true };
        thread.Start();
        var completed = thread.Join(TimeSpan.FromSeconds(WorkerTimeoutSeconds));
        return completed && failure is null && valid;
    }

    /// <summary>Checks the canonical declared final slots and unsealed public construction contract.</summary>
    /// <returns>Whether the actual type declarations match these bounded contracts.</returns>
    public static bool Shape()
    {
        const BindingFlags declared = BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly;
        var type = typeof(DependencyObject);
        return !type.IsSealed && !type.IsAbstract && type.GetConstructor(Type.EmptyTypes) is { IsPublic: true } &&
            type.GetMethod(nameof(object.Equals), declared, [typeof(object)]) is { IsVirtual: true, IsFinal: true } &&
            type.GetMethod(nameof(object.GetHashCode), declared) is { IsVirtual: true, IsFinal: true };
    }

    /// <summary>Measures one warmed owner-thread operation with a positive allocation control.</summary>
    /// <param name="operation">Equality, hash, construction or positive allocation control.</param>
    /// <param name="iterations">The operation count.</param>
    /// <returns>Actual allocated bytes and elapsed ticks for that operation count.</returns>
    public static long[] Measure(string operation, int iterations)
    {
        var first = new DependencyObject();
        var second = new DependencyObject();
        Run(operation, iterations, first, second);
        var before = GC.GetAllocatedBytesForCurrentThread();
        var start = Stopwatch.GetTimestamp();
        Run(operation, iterations, first, second);
        var elapsed = Stopwatch.GetTimestamp() - start;
        var bytes = GC.GetAllocatedBytesForCurrentThread() - before;
        return [bytes, elapsed, iterations, _hashSink];
    }

    /// <summary>Calls the canonical instance equality slot, including a nullable-oblivious named argument.</summary>
    /// <param name="target">The actual dependency object.</param>
    /// <param name="candidate">The other object or null.</param>
    /// <returns>The actual identity comparison.</returns>
    private static bool Same(DependencyObject target, object? candidate) => target.Equals(obj: candidate);

    /// <summary>Executes actual observable operations without timing result allocation.</summary>
    /// <param name="operation">The selected operation.</param>
    /// <param name="iterations">The operation count.</param>
    /// <param name="first">The first object.</param>
    /// <param name="second">The distinct second object.</param>
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Run(string operation, int iterations, DependencyObject first, DependencyObject second)
    {
        if (operation == "equality")
        {
            for (var index = 0; index < iterations; index++)
            {
                if (!Same(first, first) || Same(first, second))
                {
                    throw new InvalidOperationException("Object identity changed.");
                }
            }

            return;
        }

        if (operation == "hash")
        {
            for (var index = 0; index < iterations; index++)
            {
                _hashSink = first.GetHashCode();
            }

            return;
        }

        RunAllocation(operation, iterations);
    }

    /// <summary>Executes the independently observable allocation branches.</summary>
    /// <param name="operation">Construction or the positive allocation control.</param>
    /// <param name="iterations">The operation count.</param>
    private static void RunAllocation(string operation, int iterations)
    {
        if (operation == "construction")
        {
            for (var index = 0; index < iterations; index++)
            {
                _sink = new DependencyObject();
            }
        }
        else if (operation == "positive")
        {
            for (var index = 0; index < iterations; index++)
            {
                _sink = new byte[PositiveControlBytes];
            }
        }
        else
        {
            throw new ArgumentException("Unknown operation.", nameof(operation));
        }

        GC.KeepAlive(_sink);
    }
}
