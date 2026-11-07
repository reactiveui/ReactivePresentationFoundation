// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using RPF;

namespace DirectPropertyFactoryAot;

/// <summary>Exercises registered direct-property factories in a strict Native AOT executable.</summary>
public sealed class DirectPropertyFactoryTests
{
    /// <summary>Demonstrates missing registrations, replacement, and failed factory retry without reflection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredFactoryCanBeReplacedAndRetried()
    {
        const string propertyName = "Value";
        const int firstValue = 7;
        const int secondValue = 9;
        var missing = Capture(static () => RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(typeof(Marker), propertyName));
        RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(Marker), propertyName, static () => throw new InvalidOperationException("factory failure"));
        var failedFactory = Capture(static () => RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(typeof(Marker), propertyName));
        RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(Marker), propertyName, static () => null!);
        var invalid = Capture(static () => RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(typeof(Marker), propertyName));
        RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(Marker), propertyName, static () => new MarkerDescriptor(firstValue));
        var first = RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(typeof(Marker), propertyName);
        var wrongName = Capture(static () => RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(typeof(Marker), "value"));
        var wrongType = Capture(static () => RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(typeof(DirectPropertyFactoryTests), propertyName));
        var anotherFirst = RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(typeof(Marker), propertyName);
        RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(Marker), propertyName, static () => new MarkerDescriptor(secondValue));
        var second = RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(typeof(Marker), propertyName);

        await Assert.That(missing).IsTypeOf<RuntimeTypeRegistrationException>();
        await Assert.That(failedFactory).IsTypeOf<InvalidOperationException>();
        await Assert.That(RuntimeTypeRegistry.FixtureAvailable).IsTrue();
        await Assert.That(invalid).IsTypeOf<InvalidOperationException>();
        await Assert.That(wrongName).IsTypeOf<RuntimeTypeRegistrationException>();
        await Assert.That(wrongType).IsTypeOf<RuntimeTypeRegistrationException>();
        await Assert.That(anotherFirst).IsNotSameReferenceAs(first);
        await Assert.That(first.GetValue(null)).IsEqualTo(firstValue);
        await Assert.That(second.GetValue(null)).IsEqualTo(secondValue);
    }

    /// <summary>Factories can reenter registration and run concurrently without registry serialization.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredFactoriesSupportConcurrentReentry()
    {
        const int count = 16;
        const int expectedValue = 11;
        const string propertyName = "ConcurrentValue";
        const string nestedName = "NestedValue";
        var calls = 0;
        RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(Marker), propertyName, () =>
        {
            _ = Interlocked.Increment(ref calls);
            RuntimeTypeRegistry.RegisterDirectPropertyDescriptor(typeof(Marker), nestedName, static () => new MarkerDescriptor(expectedValue, nestedName));
            return new MarkerDescriptor(expectedValue, propertyName);
        });
        var values = new int[count];
        _ = Parallel.For(0, count, index =>
        {
            var descriptor = RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(typeof(Marker), propertyName);
            values[index] = (int)descriptor.GetValue(null)!;
        });
        var nested = RuntimeTypeRegistry.CreateRegisteredDirectPropertyDescriptor(typeof(Marker), nestedName);

        await Assert.That(calls).IsEqualTo(count);
        await Assert.That(Array.TrueForAll(values, static value => value == expectedValue)).IsTrue();
        await Assert.That(nested.GetValue(null)).IsEqualTo(expectedValue);
    }

    /// <summary>Captures an expected factory failure.</summary>
    /// <param name="action">The operation to run.</param>
    /// <returns>The failure, if any.</returns>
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

    /// <summary>Supplies an exact component type for registration.</summary>
    private static class Marker
    {
        /// <summary>Gets a marker identifying this component type.</summary>
        public static string Name => nameof(Marker);
    }

    /// <summary>A reflection-free property descriptor returned by a registered factory.</summary>
    /// <param name="descriptorValue">The value exposed by the descriptor.</param>
    /// <param name="name">The registered property name.</param>
    private sealed class MarkerDescriptor(int descriptorValue, string name = "Value") : PropertyDescriptor(name, null)
    {
        /// <inheritdoc/>
        public override Type ComponentType => typeof(Marker);

        /// <inheritdoc/>
        public override Type PropertyType => typeof(int);

        /// <inheritdoc/>
        public override bool IsReadOnly => true;

        /// <inheritdoc/>
        public override object GetValue(object? component) => descriptorValue;

        /// <inheritdoc/>
        public override void SetValue(object? component, object? value) => throw new NotSupportedException();

        /// <inheritdoc/>
        public override bool CanResetValue(object component) => false;

        /// <inheritdoc/>
        public override void ResetValue(object component) { }

        /// <inheritdoc/>
        public override bool ShouldSerializeValue(object component) => false;
    }
}
