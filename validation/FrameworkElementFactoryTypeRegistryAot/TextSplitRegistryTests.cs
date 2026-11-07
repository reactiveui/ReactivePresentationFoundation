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
        await Assert.That(static () => TextElementSplitTypeRegistry.Create(typeof(CustomRun))).ThrowsExactly<RuntimeTypeRegistrationException>();
        TextElementSplitTypeRegistry.Register(typeof(CustomRun));
        await Assert.That(TextElementSplitTypeRegistry.Create(typeof(CustomRun))).IsTypeOf<CustomRun>();
    }

    /// <summary>Registered constructor failures use the same exceptions as Activator.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorFailuresRemainObservable()
    {
        TextElementSplitTypeRegistry.Register(typeof(ThrowingRun));
        TextElementSplitTypeRegistry.Register(typeof(NoDefaultRun));
        await Assert.That(static () => TextElementSplitTypeRegistry.Create(typeof(ThrowingRun))).ThrowsExactly<TargetInvocationException>();
        await Assert.That(static () => TextElementSplitTypeRegistry.Create(typeof(NoDefaultRun))).ThrowsExactly<MissingMethodException>();
    }

    /// <summary>A custom run with a public parameterless constructor.</summary>
    public sealed class CustomRun : Run;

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
