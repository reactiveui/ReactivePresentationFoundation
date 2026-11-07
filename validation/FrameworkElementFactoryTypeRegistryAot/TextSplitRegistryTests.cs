// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows.Documents;
using RPF;

namespace RPF.FrameworkElementFactoryTypeRegistryAot.Tests;

/// <summary>Checks source-linked text split constructor registration.</summary>
public sealed class TextSplitRegistryTests
{
    /// <summary>Counts initialization separately from the generated type.</summary>
    private static int _generatedInitializations;

    /// <summary>Generated metadata does not initialize the subtype until it is actually created.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedTypeRemainsLazy()
    {
        await Assert.That(Volatile.Read(ref _generatedInitializations)).IsEqualTo(0);
        var instance = TextElementSplitTypeRegistry.Create(typeof(GeneratedRun));
        await Assert.That(instance).IsTypeOf<GeneratedRun>();
        await Assert.That(Volatile.Read(ref _generatedInitializations)).IsEqualTo(1);
    }

    /// <summary>A directly constructed closed generic subtype receives an exact generated registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedClosedGenericTypeIsAvailable()
    {
        var original = new GeneratedGenericRun<int>();
        await Assert.That(TextElementSplitTypeRegistry.Create(original.GetType())).IsTypeOf<GeneratedGenericRun<int>>();
    }

    /// <summary>Built-in split types are available without explicit registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task BuiltInTypesAreAvailable()
    {
        await Assert.That(TextElementSplitTypeRegistry.Create(typeof(Run))).IsTypeOf<Run>();
        await Assert.That(TextElementSplitTypeRegistry.Create(typeof(Bold))).IsTypeOf<Bold>();
    }

    /// <summary>A missing custom subtype can be registered and retried with its exact type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomTypeRegistrationCanBeRetried()
    {
        await Assert.That(static () => TextElementSplitTypeRegistry.Create(typeof(CustomRun<int>))).ThrowsExactly<RuntimeTypeRegistrationException>();
        TextElementSplitTypeRegistry.Register(typeof(CustomRun<int>));
        await Assert.That(TextElementSplitTypeRegistry.Create(typeof(CustomRun<int>))).IsTypeOf<CustomRun<int>>();
    }

    /// <summary>Generated constructor registrations preserve the same failures as Activator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorFailuresRemainObservable()
    {
        await Assert.That(static () => TextElementSplitTypeRegistry.Create(typeof(ThrowingRun))).ThrowsExactly<TargetInvocationException>();
        await Assert.That(static () => TextElementSplitTypeRegistry.Create(typeof(NoDefaultRun))).ThrowsExactly<MissingMethodException>();
    }

    /// <summary>A custom run with a public parameterless constructor.</summary>
    /// <typeparam name="T">A runtime type argument not directly constructed in the fixture.</typeparam>
    public sealed class CustomRun<T> : Run
    {
        /// <summary>Gets the type argument of this run.</summary>
        public Type ArgumentType => typeof(T);
    }

    /// <summary>A generic subtype constructed directly in the fixture.</summary>
    /// <typeparam name="T">The type argument used by the run.</typeparam>
    public sealed class GeneratedGenericRun<T> : Run
    {
        /// <summary>Gets the type argument of this run.</summary>
        public Type ArgumentType => typeof(T);
    }

    /// <summary>A directly declared subtype whose registration is generated.</summary>
    public sealed class GeneratedRun : Run
    {
        /// <summary>Records actual type initialization.</summary>
        static GeneratedRun() => Interlocked.Increment(ref _generatedInitializations);
    }

    /// <summary>A run whose constructor fails.</summary>
    public sealed class ThrowingRun : Run
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingRun"/> class.</summary>
        public ThrowingRun() => throw new InvalidOperationException("split constructor failed");
    }

    /// <summary>A run without a public parameterless constructor.</summary>
    /// <param name="value">The supplied value.</param>
    public sealed class NoDefaultRun(int value) : Run
    {
        /// <summary>Gets the supplied value.</summary>
        public int Value { get; } = value;
    }
}
