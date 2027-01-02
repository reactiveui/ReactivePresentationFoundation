// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks registered exact-type CLR-wrapper lookup.</summary>
public sealed class ExactPropertyLookupTests
{
    /// <summary>Lookup retains reflection's name, type and inherited-member selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExactLookupDistinguishesHiddenPropertyTypes()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(Derived));
        var derived = RuntimeTypeRegistry.GetPublicPropertyOfType(typeof(Derived), nameof(Derived.Value), typeof(int));
        var inherited = RuntimeTypeRegistry.GetPublicPropertyOfType(typeof(Derived), nameof(Derived.Value), typeof(string));
        await Assert.That(derived?.DeclaringType).IsEqualTo(typeof(Derived));
        await Assert.That(inherited?.DeclaringType).IsEqualTo(typeof(Base));
        await Assert.That(RuntimeTypeRegistry.GetPublicPropertyOfType(typeof(Derived), nameof(Derived.Value), typeof(bool))).IsNull();
        await Assert.That(RuntimeTypeRegistry.GetPublicPropertyOfType(typeof(Derived), "value", typeof(int))).IsNull();
    }

    /// <summary>A missing registration can be supplied after an unsuccessful lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingRegistrationCanBeRetried()
    {
        if (!RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(static () => RuntimeTypeRegistry.GetPublicPropertyOfType(typeof(Later), nameof(Later.Value), typeof(int)))
                .Throws<RuntimeTypeRegistrationException>();
        }

        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(Later));
        await Assert.That(RuntimeTypeRegistry.GetPublicPropertyOfType(typeof(Later), nameof(Later.Value), typeof(int))).IsNotNull();
    }

    /// <summary>The inherited declaration.</summary>
    public class Base
    {
        /// <summary>Gets the base value.</summary>
        public string Value => string.Empty;
    }

    /// <summary>The nearer declaration with a different property type.</summary>
    public sealed class Derived : Base
    {
        /// <summary>Gets the derived value.</summary>
        public new int Value => 0;
    }

    /// <summary>The owner registered after an unsuccessful lookup.</summary>
    public sealed class Later
    {
        /// <summary>Gets the value.</summary>
        public int Value => 0;
    }
}
