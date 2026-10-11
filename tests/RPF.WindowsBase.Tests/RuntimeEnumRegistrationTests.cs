// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the registration of an enum with a typed value table.</summary>
[NotInParallel]
public sealed class RuntimeEnumRegistrationTests
{
    /// <summary>The runtime switch that turns the reflection fallback off.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The number of lookups that read the table.</summary>
    private const int LookupCount = 2;

    /// <summary>The values of the registered enum in the order of its underlying values.</summary>
    private static readonly Tabled[] Declared = [Tabled.First, Tabled.Second];

    /// <summary>An enum registered with a table.</summary>
    private enum Tabled
    {
        /// <summary>The second declared value.</summary>
        Second = 2,

        /// <summary>The first value.</summary>
        First = 1,
    }

    /// <summary>An enum registered without a table.</summary>
    [Flags]
    private enum Plain
    {
        /// <summary>No flag.</summary>
        None = 0,

        /// <summary>The first flag.</summary>
        A = 1,

        /// <summary>The second flag.</summary>
        B = 2,
    }

    /// <summary>An enum that is never registered.</summary>
    private enum Unregistered
    {
        /// <summary>A sample value.</summary>
        Only,
    }

    /// <summary>The registered table is read when a lookup needs it, and each read returns a new array.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TableIsReadOnLookupAndCopiedEachTime()
    {
        var reads = 0;
        RuntimeEnumRegistration<Tabled>.Register(() =>
        {
            reads++;
            return Enum.GetValues<Tabled>();
        });
        await Assert.That(reads).IsEqualTo(0);
        await Assert.That(RuntimeTypeRegistry.TryGetEnumValues(typeof(Tabled), out var firstRead)).IsTrue();
        await Assert.That(RuntimeTypeRegistry.TryGetEnumValues(typeof(Tabled), out var secondRead)).IsTrue();
        var first = (Tabled[])firstRead!;
        await Assert.That(first).IsEquivalentTo(Declared);
        await Assert.That(secondRead).IsNotSameReferenceAs(first);
        await Assert.That(reads).IsEqualTo(LookupCount);
    }

    /// <summary>Registration without a table reads the values of the enum through the typed overload.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationWithoutTableUsesTheTypedValues()
    {
        RuntimeEnumRegistration<Plain>.Register();
        await Assert.That(RuntimeTypeRegistry.TryGetEnumValues(typeof(Plain), out var read)).IsTrue();
        var values = (Plain[])read!;
        await Assert.That(values).IsEquivalentTo(Enum.GetValues<Plain>());
        await Assert.That(RuntimeTypeRegistry.TryGetEnumValues(typeof(Unregistered), out _)).IsFalse();
    }

    /// <summary>A registered enum converts and has no parse method, with the reflection fallback off, as it did under the conversion registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredEnumKeepsItsConversionBehavior()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var previous);
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            RuntimeEnumRegistration<Plain>.Register();
            var converter = RuntimeTypeRegistry.GetConverter(typeof(Plain));
            await Assert.That(converter).IsTypeOf<EnumConverter>();
            await Assert.That(converter.ConvertFromString("A, B")).IsEqualTo(Plain.A | Plain.B);
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(Plain.B)).IsTypeOf<EnumConverter>();
            await Assert.That(RuntimeTypeRegistry.TryGetRegisteredParsingType(typeof(Plain), out var parsingType)).IsTrue();
            await Assert.That(parsingType!.GetMethod("Parse", [typeof(string)])).IsNull();
            await Assert.That(RuntimeTypeRegistry.GetParsingType(typeof(Plain))).IsEqualTo(parsingType);
            await Assert.That(RuntimeTypeRegistry.GetDeclaredPublicStaticMethods(typeof(Plain))).IsEmpty();
            await Assert.That(RuntimeTypeRegistry.GetPropertiesForType(typeof(Plain)).Count).IsEqualTo(0);
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, hadSwitch ? previous : RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>An enum that was not registered still has no parsing type, as before.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredEnumHasNoParsingType()
    {
        await Assert.That(RuntimeTypeRegistry.TryGetRegisteredParsingType(typeof(Unregistered), out var parsingType)).IsFalse();
        await Assert.That(parsingType).IsNull();
    }
}
