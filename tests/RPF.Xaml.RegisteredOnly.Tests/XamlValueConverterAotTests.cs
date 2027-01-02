// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
#nullable disable
using System.ComponentModel;
using System.Reflection;
using System.Xaml;
using System.Xaml.Schema;
using RPF;

namespace RPF.XamlValueConverterAot.Tests;

/// <summary>Checks registered-only XAML converter construction in a source-project consumer.</summary>
public sealed class XamlValueConverterAotTests
{
    /// <summary>Registered converter descriptors cache their constructed instance.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task RegisteredConverterIsCreatedAndCached()
    {
        await Assert.That(XamlValueConverterRegistry.ReflectionFallbackEnabled).IsFalse();
        XamlValueConverterRegistry.Register(typeof(ExampleConverter));
        var descriptor = new XamlValueConverter<TypeConverter>(GetExampleType(), null);
        var first = descriptor.ConverterInstance;
        await Assert.That(first).IsTypeOf<ExampleConverter>();
        await Assert.That(descriptor.ConverterInstance).IsSameReferenceAs(first);
    }

    /// <summary>Missing registration and incompatible converter types are reported separately.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MissingRegistrationAndWrongBaseAreDistinguished()
    {
        var missing = new XamlValueConverter<TypeConverter>(GetUnregisteredType(), null);
        var wrong = new XamlValueConverter<TypeConverter>(typeof(string), null);
        await Assert.That(() => missing.ConverterInstance).Throws<InvalidOperationException>();
        await Assert.That(() => wrong.ConverterInstance).Throws<XamlSchemaException>();
    }

    /// <summary>Registered activation retains reflection's missing-constructor and exception wrapping behavior.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ConstructorFailuresMatchReflection()
    {
        const int expectedAttempts = 2;
        XamlValueConverterRegistry.Register(typeof(NoPublicConstructor));
        XamlValueConverterRegistry.Register(typeof(ThrowingConverter));
        var missing = new XamlValueConverter<TypeConverter>(typeof(NoPublicConstructor), null);
        var throwing = new XamlValueConverter<TypeConverter>(typeof(ThrowingConverter), null);
        await Assert.That(() => missing.ConverterInstance).Throws<MissingMethodException>();
        await Assert.That(() => throwing.ConverterInstance).Throws<TargetInvocationException>();
        await Assert.That(() => throwing.ConverterInstance).Throws<TargetInvocationException>();
        await Assert.That(ThrowingConverter.Attempts).IsEqualTo(expectedAttempts);
    }

    /// <summary>Enum converters still use the target enum instead of registered default construction.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumConverterUsesTheTargetType()
    {
        var schema = new XamlSchemaContext();
        var descriptor = new XamlValueConverter<TypeConverter>(typeof(EnumConverter), schema.GetXamlType(typeof(DayOfWeek)));
        await Assert.That(descriptor.ConverterInstance).IsTypeOf<EnumConverter>();
        await Assert.That(descriptor.ConverterInstance.ConvertFromInvariantString("Monday")).IsEqualTo(DayOfWeek.Monday);
    }

    /// <summary>Null and enum failure cases keep their canonical ordering without registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullAndEnumFailureOrderingIsPreserved()
    {
        var empty = new XamlValueConverter<TypeConverter>(null, null, "empty");
        var noTarget = new XamlValueConverter<TypeConverter>(typeof(EnumConverter), null);
        var wrongBase = new XamlValueConverter<string>(typeof(EnumConverter), new XamlSchemaContext().GetXamlType(typeof(DayOfWeek)));
        await Assert.That(empty.ConverterInstance).IsNull();
        await Assert.That(empty.ConverterInstance).IsNull();
        await Assert.That(() => noTarget.ConverterInstance).Throws<NullReferenceException>();
        await Assert.That(() => wrongBase.ConverterInstance).Throws<InvalidCastException>();
    }

    /// <summary>Enum conversion and the public type property share reentrant lookup publication.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task EnumTargetUsesTheSharedReentrantTypeCache()
    {
        const int expectedLookups = 2;
        var target = new ReentrantType();
        var descriptor = new XamlValueConverter<TypeConverter>(typeof(EnumConverter), target);
        await Assert.That(descriptor.ConverterInstance.ConvertFromInvariantString("Monday")).IsEqualTo(DayOfWeek.Monday);
        await Assert.That(target.UnderlyingType).IsEqualTo(typeof(DayOfWeek));
        await Assert.That(target.LookupCount).IsEqualTo(expectedLookups);
    }

    /// <summary>Direct converter type arguments are registered by the consumer generator.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectConverterTypeIsRegisteredAutomatically()
    {
        var descriptor = new XamlValueConverter<TypeConverter>(typeof(GeneratedConverter), null);
        await Assert.That(descriptor.ConverterInstance).IsTypeOf<GeneratedConverter>();
    }

    /// <summary>Supplies an explicitly registered converter indirectly.</summary>
    /// <returns>The converter type.</returns>
    private static Type GetExampleType() => typeof(ExampleConverter);

    /// <summary>Supplies a converter without a discoverable constructor argument.</summary>
    /// <returns>The unregistered converter type.</returns>
    private static Type GetUnregisteredType() => typeof(UnregisteredConverter);

    /// <summary>A converter with a public default constructor.</summary>
    public sealed class ExampleConverter : TypeConverter;

    /// <summary>A converter intentionally omitted from registration.</summary>
    public sealed class UnregisteredConverter : TypeConverter;

    /// <summary>A converter discovered from the descriptor construction.</summary>
    public sealed class GeneratedConverter : TypeConverter;

    /// <summary>A converter without a public default constructor.</summary>
    public sealed class NoPublicConstructor : TypeConverter
    {
        /// <summary>Initializes a new instance of the <see cref="NoPublicConstructor"/> class.</summary>
        /// <param name="value">A required constructor argument.</param>
        public NoPublicConstructor(int value) => Value = value;

        /// <summary>Gets the supplied constructor value.</summary>
        public int Value { get; }
    }

    /// <summary>A converter whose constructor fails.</summary>
    public sealed class ThrowingConverter : TypeConverter
    {
        /// <summary>Counts construction attempts.</summary>
        private static int _attempts;

        /// <summary>Initializes a new instance of the <see cref="ThrowingConverter"/> class.</summary>
        public ThrowingConverter()
        {
            _attempts++;
            throw new InvalidOperationException("converter failure");
        }

        /// <summary>Gets the number of construction attempts.</summary>
        public static int Attempts => _attempts;
    }

    /// <summary>Publishes an inner underlying type while an outer lookup is in progress.</summary>
    private sealed class ReentrantType : XamlType
    {
        /// <summary>Initializes a new instance of the <see cref="ReentrantType"/> class.</summary>
        internal ReentrantType()
            : base("reentrant", null, new XamlSchemaContext())
        {
        }

        /// <summary>Gets the number of underlying-type lookups.</summary>
        internal int LookupCount { get; private set; }

        /// <inheritdoc/>
        protected override Type LookupUnderlyingType()
        {
            LookupCount++;
            if (LookupCount == 1)
            {
                _ = UnderlyingType;
                return typeof(ConsoleColor);
            }

            return typeof(DayOfWeek);
        }
    }
}
