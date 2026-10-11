// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Windows;
using System.Windows.Media.Animation;

namespace RPF.Validation;

/// <summary>Exercises the production converters and registered TypeDescriptor path in Native AOT.</summary>
[NotInParallel]
public sealed class ConverterTests
{
    /// <summary>Attribute providers added after registration remain visible to the converter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task AddedConverterAttributeIsHonored()
    {
        const double ExpectedPercent = 0.5;
        _ = RuntimeTypeRegistry.GetConverter(typeof(double));
        var provider = TypeDescriptor.AddAttributes(typeof(double), new TypeConverterAttribute(typeof(AttributeProbeConverter)));
        try
        {
            var actual = new KeyTimeConverter().ConvertFrom(null, CultureInfo.InvariantCulture, "ignored%");
            await Assert.That(((KeyTime)actual!).Percent).IsEqualTo(ExpectedPercent);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(double));
            TypeDescriptor.Refresh(typeof(double));
        }
    }

    /// <summary>Duration formatting observes type providers and registered instance lookup observes instance providers.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DurationAndInstanceConvertersUseCurrentProviders()
    {
        const int Seconds = 7;
        const string ProviderText = "provided interval";
        object boxed = TimeSpan.FromSeconds(Seconds);
        _ = RuntimeTypeRegistry.GetConverter(typeof(TimeSpan));
        var converter = new ProbeConverter(boxed, ProviderText);
        var instanceProvider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(instanceProvider, boxed);
        try
        {
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(boxed)).IsSameReferenceAs(converter);
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(TimeSpan.Zero)).IsNotSameReferenceAs(converter);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(instanceProvider, boxed);
        }

        await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(boxed)).IsNotSameReferenceAs(converter);
        var typeProvider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(typeProvider, typeof(TimeSpan));
        try
        {
            await Assert.That(new Duration(TimeSpan.FromSeconds(Seconds)).ToString()).IsEqualTo(ProviderText);
            await Assert.That(Duration.Automatic.ToString()).IsEqualTo("Automatic");
            await Assert.That(Duration.Forever.ToString()).IsEqualTo("Forever");
        }
        finally
        {
            TypeDescriptor.RemoveProvider(typeProvider, typeof(TimeSpan));
        }

        await Assert.That(new Duration(TimeSpan.FromSeconds(Seconds)).ToString()).IsEqualTo("00:00:07");
    }

    /// <summary>Unknown instance types require registration only when reflection fallback is disabled.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task UnknownInstanceRequiresRegistrationWithoutReflection()
    {
        var instance = new UnregisteredInstance(0);
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(instance)).IsNotNull();
        }
        else
        {
            var error = await Assert.That(() => RuntimeTypeRegistry.GetConverterForInstance(instance)).Throws<RuntimeTypeRegistrationException>();
            await Assert.That(error!.Message).Contains("RuntimeTypeRegistration<T>.RegisterConverter()");
        }
    }

    /// <summary>Direct TypeDescriptor registration is accepted without a separate RPF registration.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DirectTypeDescriptorRegistrationProvidesInstanceConverter()
    {
        TypeDescriptor.RegisterType<DirectlyRegisteredInstance>();
        var instance = new DirectlyRegisteredInstance();
        var expected = TypeDescriptor.GetConverterFromRegisteredType(instance);
        await Assert.That(RuntimeTypeRegistry.GetConverter(typeof(DirectlyRegisteredInstance)).GetType()).IsEqualTo(expected.GetType());
        await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(instance).GetType()).IsEqualTo(expected.GetType());

        var converter = new ProbeConverter(instance, "instance converter");
        var provider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(provider, instance);
        try
        {
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(instance)).IsSameReferenceAs(converter);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, instance);
        }

        var typeConverter = new ProbeConverter(instance, "type converter");
        var typeProvider = new ProbeProvider(typeConverter);
        TypeDescriptor.AddProvider(typeProvider, typeof(DirectlyRegisteredInstance));
        try
        {
            await Assert.That(RuntimeTypeRegistry.GetConverter(typeof(DirectlyRegisteredInstance))).IsSameReferenceAs(typeConverter);
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(instance)).IsSameReferenceAs(typeConverter);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(typeProvider, typeof(DirectlyRegisteredInstance));
            TypeDescriptor.Refresh(typeof(DirectlyRegisteredInstance));
        }
    }

    /// <summary>An instance provider can independently expose a registered converter.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredInstanceProviderDoesNotRequireTypeRegistration()
    {
        var instance = new ProviderOnlyInstance(0);
        var converter = new ProbeConverter(instance, "instance only");
        var provider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(provider, instance);
        try
        {
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(instance)).IsSameReferenceAs(converter);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, instance);
        }
    }

    /// <summary>Default converters retain culture-sensitive parsing and formatting.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task DefaultConvertersUseCulture()
    {
        const string TimeText = "00:00:03";
        const double ExpectedPercent = 0.125;
        const double ExpectedCount = 2.5;
        const int ExpectedSeconds = 3;
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var key = new KeyTimeConverter();
        var repeat = new RepeatBehaviorConverter();
        var percent = (KeyTime)key.ConvertFrom(null, culture, "12,5%")!;
        var count = (RepeatBehavior)repeat.ConvertFrom(null, culture, "2,5x")!;
        var duration = (RepeatBehavior)repeat.ConvertFrom(null, culture, TimeText)!;
        await Assert.That(percent.Percent).IsEqualTo(ExpectedPercent);
        await Assert.That(key.ConvertTo(null, culture, percent, typeof(string))).IsEqualTo("12,5%");
        await Assert.That(count.Count).IsEqualTo(ExpectedCount);
        await Assert.That(duration.Duration).IsEqualTo(TimeSpan.FromSeconds(ExpectedSeconds));
        var elapsed = (KeyTime)key.ConvertFrom(null, culture, TimeText)!;
        await Assert.That(key.ConvertTo(null, culture, elapsed, typeof(string))).IsEqualTo(TimeText);
    }

    /// <summary>Late providers and their removal remain observable for both conversion paths.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task LateProvidersReceiveCultureAndAreRemoved()
    {
        const double ProvidedNumber = 25.0;
        const double ExpectedPercent = 0.25;
        const double DefaultCount = 2.5;
        const int ProvidedSeconds = 7;
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        _ = RuntimeTypeRegistry.GetConverter(typeof(double));
        _ = RuntimeTypeRegistry.GetConverter(typeof(TimeSpan));
        var number = new ProbeConverter(ProvidedNumber, "number");
        var interval = new ProbeConverter(TimeSpan.FromSeconds(ProvidedSeconds), "interval");
        var numberProvider = new ProbeProvider(number);
        var intervalProvider = new ProbeProvider(interval);
        var context = new ProbeContext();
        TypeDescriptor.AddProvider(numberProvider, typeof(double));
        TypeDescriptor.AddProvider(intervalProvider, typeof(TimeSpan));
        try
        {
            var key = new KeyTimeConverter();
            var repeat = new RepeatBehaviorConverter();
            await Assert.That(((KeyTime)key.ConvertFrom(context, culture, "ignored%")!).Percent).IsEqualTo(ExpectedPercent);
            await Assert.That(((RepeatBehavior)repeat.ConvertFrom(context, culture, "ignoredx")!).Count).IsEqualTo(ProvidedNumber);
            await Assert.That(((KeyTime)key.ConvertFrom(context, culture, "ignored")!).TimeSpan).IsEqualTo(TimeSpan.FromSeconds(ProvidedSeconds));
            await Assert.That(((RepeatBehavior)repeat.ConvertFrom(context, culture, "ignored")!).Duration).IsEqualTo(TimeSpan.FromSeconds(ProvidedSeconds));
            await Assert.That(key.ConvertTo(context, culture, KeyTime.FromPercent(ExpectedPercent), typeof(string))).IsEqualTo("number%");
            await Assert.That(key.ConvertTo(context, culture, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(ProvidedSeconds)), typeof(string))).IsEqualTo("interval");
            await Assert.That(number.LastCulture).IsSameReferenceAs(culture);
            await Assert.That(interval.LastCulture).IsSameReferenceAs(culture);
            await Assert.That(number.LastContext).IsSameReferenceAs(context);
            await Assert.That(interval.LastContext).IsSameReferenceAs(context);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(numberProvider, typeof(double));
            TypeDescriptor.RemoveProvider(intervalProvider, typeof(TimeSpan));
        }

        await Assert.That(((RepeatBehavior)new RepeatBehaviorConverter().ConvertFrom(null, culture, "2,5x")!).Count).IsEqualTo(DefaultCount);
    }

    /// <summary>Converter supplied through a dynamically added type attribute.</summary>
    public sealed class AttributeProbeConverter : TypeConverter
    {
        /// <summary>The percentage returned by the converter.</summary>
        private const double Result = 50.0;

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value) => Result;
    }

    /// <summary>A type registered directly with TypeDescriptor.</summary>
    public sealed class DirectlyRegisteredInstance
    {
        /// <summary>Gets or sets the sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>A provider exposing an instance-specific converter.</summary>
    /// <param name="converter">The converter to expose.</param>
    private sealed class ProbeProvider(TypeConverter converter) : TypeDescriptionProvider
    {
        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.AllConstructors | DynamicallyAccessedMemberTypes.AllEvents |
                DynamicallyAccessedMemberTypes.AllFields | DynamicallyAccessedMemberTypes.AllMethods | DynamicallyAccessedMemberTypes.AllNestedTypes |
                DynamicallyAccessedMemberTypes.AllProperties | DynamicallyAccessedMemberTypes.Interfaces)] Type objectType,
            object? instance) => GetTypeDescriptorFromRegisteredType(objectType, instance);

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ProbeDescriptor(converter);

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => true;
    }

    /// <summary>Returns the supplied converter without reflection.</summary>
    /// <param name="converter">The converter to expose.</param>
    private sealed class ProbeDescriptor(TypeConverter converter) : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        [RequiresUnreferencedCode("Matches the TypeDescriptor virtual method contract.")]
        public override TypeConverter GetConverter() => converter;

        /// <inheritdoc/>
        public override TypeConverter GetConverterFromRegisteredType() => converter;
    }

    /// <summary>Records the culture and returns predetermined conversion results.</summary>
    /// <param name="result">The value returned by parsing.</param>
    /// <param name="text">The value returned by formatting.</param>
    private sealed class ProbeConverter(object result, string text) : TypeConverter
    {
        /// <summary>Gets the last supplied culture.</summary>
        public CultureInfo? LastCulture { get; private set; }

        /// <summary>Gets the last supplied descriptor context.</summary>
        public ITypeDescriptorContext? LastContext { get; private set; }

        /// <inheritdoc/>
        public override object ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            LastCulture = culture;
            LastContext = context;
            return result;
        }

        /// <inheritdoc/>
        public override object ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType)
        {
            LastCulture = culture;
            LastContext = context;
            return text;
        }
    }

    /// <summary>Provides a distinct context for forwarding checks.</summary>
    private sealed class ProbeContext : ITypeDescriptorContext
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => null;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;
    }

    /// <summary>A conversion type deliberately absent from the registry.</summary>
    /// <param name="Value">A value on the unregistered object.</param>
    private sealed record UnregisteredInstance(int Value);

    /// <summary>A type whose registered converter is supplied only for one instance.</summary>
    /// <param name="Value">A value on the instance.</param>
    private sealed record ProviderOnlyInstance(int Value);
}
