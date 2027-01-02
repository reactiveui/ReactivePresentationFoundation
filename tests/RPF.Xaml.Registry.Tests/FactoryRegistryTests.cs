// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using RPF;

namespace RPF.FrameworkElementFactoryTypeRegistryAot.Tests;

/// <summary>Checks the source-linked constructor registry with reflection fallback disabled.</summary>
public sealed class FactoryRegistryTests
{
    /// <summary>A directly named factory type is registered by generated code.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GeneratedRegistrationIsAvailable()
    {
        var factory = new System.Windows.FrameworkElementFactory(typeof(GeneratedItem));
        await Assert.That(factory.Create()).IsTypeOf<GeneratedItem>();
    }

    /// <summary>Registration retains constructor metadata and creates distinct objects.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredConstructorIsAvailable()
    {
        await Assert.That(RuntimeTypeRegistry.ReflectionFallbackEnabled).IsFalse();
        FrameworkElementFactoryTypeRegistry.Register(typeof(Item));
        var first = FrameworkElementFactoryTypeRegistry.Create(typeof(Item));
        var second = FrameworkElementFactoryTypeRegistry.Create(typeof(Item));
        await Assert.That(first).IsTypeOf<Item>();
        await Assert.That(second).IsTypeOf<Item>();
        await Assert.That(ReferenceEquals(first, second)).IsFalse();
    }

    /// <summary>Missing registration can be repaired before retrying.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationCanBeAddedAfterFailure()
    {
        await Assert.That(static () => FrameworkElementFactoryTypeRegistry.Create(typeof(LateItem))).ThrowsExactly<InvalidOperationException>();
        FrameworkElementFactoryTypeRegistry.Register(typeof(LateItem));
        await Assert.That(FrameworkElementFactoryTypeRegistry.Create(typeof(LateItem))).IsTypeOf<LateItem>();
    }

    /// <summary>Activator failure behavior is preserved.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorFailuresArePreserved()
    {
        FrameworkElementFactoryTypeRegistry.Register(typeof(ThrowingItem));
        FrameworkElementFactoryTypeRegistry.Register(typeof(NoDefault));
        await Assert.That(static () => FrameworkElementFactoryTypeRegistry.Create(typeof(ThrowingItem))).ThrowsExactly<TargetInvocationException>();
        await Assert.That(static () => FrameworkElementFactoryTypeRegistry.Create(typeof(NoDefault))).ThrowsExactly<MissingMethodException>();
    }

    /// <summary>A constructible item.</summary>
    public sealed class Item
    {
        /// <summary>Gets a stable marker.</summary>
        public int Marker => 1;
    }

    /// <summary>An item discovered through its factory constructor.</summary>
    public sealed class GeneratedItem
    {
        /// <summary>Gets a stable marker.</summary>
        public int Marker => 1;
    }

    /// <summary>An item registered after failure.</summary>
    public sealed class LateItem
    {
        /// <summary>Gets a stable marker.</summary>
        public int Marker => 1;
    }

    /// <summary>An item whose constructor fails.</summary>
    public sealed class ThrowingItem
    {
        /// <summary>Initializes a new instance of the <see cref="ThrowingItem"/> class.</summary>
        public ThrowingItem() => throw new InvalidOperationException("constructor failure");
    }

    /// <summary>An item with no default constructor.</summary>
    /// <param name="value">The value.</param>
    public sealed class NoDefault(int value)
    {
        /// <summary>Gets the value.</summary>
        public int Value { get; } = value;
    }
}
