// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Validation;

/// <summary>Checks registered public static method discovery for attached accessors.</summary>
public sealed class DeclaredMethodLookupTests
{
    /// <summary>Lookup selects only declared public static methods and includes overloads.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredLookupPreservesMethodShape()
    {
        const int OverloadCount = 2;
        RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(Derived));
        var methods = RuntimeTypeRegistry.GetDeclaredPublicStaticMethods(typeof(Derived));
        var count = 0;
        foreach (var method in methods)
        {
            count += method.Name == nameof(Derived.GetValue) ? 1 : 0;
        }

        await Assert.That(count).IsEqualTo(OverloadCount);
        await Assert.That(Array.Exists(methods, static method => method.Name == nameof(Base.Inherited))).IsFalse();
        await Assert.That(Array.Exists(methods, static method => method.Name == nameof(Derived.Instance))).IsFalse();
    }

    /// <summary>Missing registration is distinguishable from an empty method set and can be retried.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingRegistrationCanBeRetried()
    {
        if (!RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(static () => RuntimeTypeRegistry.GetDeclaredPublicStaticMethods(typeof(Later)))
                .Throws<RuntimeTypeRegistrationException>();
        }

        RuntimeTypeRegistry.RegisterPublicMethodLookup(typeof(Later));
        await Assert.That(RuntimeTypeRegistry.GetDeclaredPublicStaticMethods(typeof(Later)).Length).IsEqualTo(0);
    }

    /// <summary>Declares a public static member on the base type.</summary>
    public class Base
    {
        /// <summary>Gets a value.</summary>
        public int BaseValue => 0;

        /// <summary>Returns a value from the base declaration.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The unchanged input.</returns>
        public static int Inherited(int value) => value;
    }

    /// <summary>Declares overloaded methods and an instance method.</summary>
    public sealed class Derived : Base
    {
        /// <summary>Returns the input.</summary>
        /// <param name="value">An integer.</param>
        /// <returns>The input.</returns>
        public static int GetValue(int value) => value;

        /// <summary>Returns the input.</summary>
        /// <param name="value">A string.</param>
        /// <returns>The input.</returns>
        public static string GetValue(string value) => value;

        /// <summary>Returns a value from an instance declaration.</summary>
        /// <param name="value">The value.</param>
        /// <returns>The unchanged input.</returns>
        public int Instance(int value) => value;
    }

    /// <summary>A type without declared static methods.</summary>
    public sealed class Later
    {
        /// <summary>Gets a value.</summary>
        public int Value => 0;
    }
}
