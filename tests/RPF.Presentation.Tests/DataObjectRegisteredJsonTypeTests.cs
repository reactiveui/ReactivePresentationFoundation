// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Presentation.Tests;

/// <summary>Checks that JSON data is read as <see cref="object"/> through the registered type names when reflection discovery is off, as in a Native AOT application.</summary>
[NotInParallel]
public sealed class DataObjectRegisteredJsonTypeTests
{
    /// <summary>A format that an application defines.</summary>
    private const string Format = "application/x-rpf-registered-json-test";

    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The value of the first member.</summary>
    private const int FirstValue = 5;

    /// <summary>The value of the second member.</summary>
    private const int SecondValue = 6;

    /// <summary>A registered type name and registered JSON metadata read the JSON data as the stored type without reflection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredTypeIsReadWithoutReflection()
    {
        DataObjectJsonResolverRegistry.Register(RegistryTestJsonContext.Default);
        RuntimeTypeRegistry.RegisterTypeName(typeof(RegistryTestPair));
        var received = Receive(new RegistryTestPair { First = FirstValue, Second = SecondValue });
        object? read = null;
        WithoutReflection(() => read = received.GetData(Format));

        await Assert.That(read).IsTypeOf<RegistryTestPair>();
        await Assert.That(((RegistryTestPair)read!).First).IsEqualTo(FirstValue);
        await Assert.That(((RegistryTestPair)read!).Second).IsEqualTo(SecondValue);
    }

    /// <summary>A type name that is not registered cannot be bound without reflection and raises what <c>Type.GetType</c> raises.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredTypeIsNotBound()
    {
        var received = Receive(new DataObjectSerializedObjectsTests.JsonPoint(FirstValue, SecondValue));
        Exception? failure = null;
        WithoutReflection(
            () =>
            {
                try
                {
                    _ = received.GetData(Format);
                }
                catch (TypeLoadException exception)
                {
                    failure = exception;
                }
            });

        await Assert.That(failure).IsTypeOf<TypeLoadException>();
    }

    /// <summary>Sends a value stored as JSON through the bytes into a new data object.</summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value.</param>
    /// <returns>The data object.</returns>
    private static DataObject Receive<T>(T value)
    {
        DataObject source = new();
        source.SetDataAsJson(Format, value);
        _ = DataObjectSerialization.TryEncode(source, Format, out var wire);
        DataObject received = new();
        _ = DataObjectSerialization.TryDecode(Format, wire, out var payload);
        received.SetData(Format, payload!, false);
        return received;
    }

    /// <summary>Runs an action with reflection discovery off.</summary>
    /// <param name="action">The action.</param>
    private static void WithoutReflection(Action action)
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            action();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }
}
