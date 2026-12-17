// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks that XAML converters are created by reflection only while the general reflection switch is on.</summary>
[NotInParallel]
public sealed class XamlValueConverterReflectionSwitchTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>With the general switch on, an unregistered converter is created.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredConverterIsCreatedWhenReflectionIsOn()
    {
        var previous = XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
        try
        {
            var descriptor = new XamlValueConverter<TypeConverter>(typeof(UnregisteredConverter), null!);

            await Assert.That(XamlValueConverterRegistry.ReflectionFallbackEnabled).IsTrue();
            await Assert.That(descriptor.ConverterInstance).IsTypeOf<UnregisteredConverter>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With the general switch off, the per-area switch is off too and an unregistered converter is refused.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredConverterIsRefusedWhenReflectionIsOff()
    {
        var previous = XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var descriptor = new XamlValueConverter<TypeConverter>(typeof(OtherUnregisteredConverter), null!);

            await Assert.That(XamlValueConverterRegistry.ReflectionFallbackEnabled).IsFalse();
            await Assert.That(() => descriptor.ConverterInstance).Throws<InvalidOperationException>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With the general switch off, a registered converter is created.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredConverterIsCreatedWhenReflectionIsOff()
    {
        var previous = XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled;
        XamlValueConverterRegistry.Register(typeof(RegisteredConverter));
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var descriptor = new XamlValueConverter<TypeConverter>(typeof(RegisteredConverter), null!);

            await Assert.That(descriptor.ConverterInstance).IsTypeOf<RegisteredConverter>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With the general switch off, a converter that the schema selects itself needs no registration.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SchemaConvertersNeedNoRegistrationWhenReflectionIsOff()
    {
        var previous = XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var descriptor = new XamlValueConverter<TypeConverter>(typeof(Int32Converter), null!);

            await Assert.That(descriptor.ConverterInstance).IsTypeOf<Int32Converter>();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A converter that the tests leave unregistered, created while reflection is on.</summary>
    public sealed class UnregisteredConverter : TypeConverter;

    /// <summary>A converter that the tests leave unregistered, refused while reflection is off.</summary>
    public sealed class OtherUnregisteredConverter : TypeConverter;

    /// <summary>A converter that the tests register.</summary>
    public sealed class RegisteredConverter : TypeConverter;
}
