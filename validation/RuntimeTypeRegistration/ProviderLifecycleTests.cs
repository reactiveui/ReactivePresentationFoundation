// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;

namespace RPF.RuntimeRegistration.Tests;

/// <summary>Checks registered converter discovery across TypeDescriptor provider changes.</summary>
[NotInParallel]
public sealed class ProviderLifecycleTests
{
    /// <summary>The switch controlling unregistered reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>A provider installed before registration remains visible and its removal restores the underlying provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProviderInstalledBeforeRegistrationRemainsVisible()
    {
        var converter = new TypeConverter();
        var provider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(provider, typeof(EarlyProviderValue));
        try
        {
            RuntimeTypeRegistration<EarlyProviderValue>.RegisterConverter();
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverter(typeof(EarlyProviderValue)), converter)).IsTrue();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(EarlyProviderValue));
        }

        await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverter(typeof(EarlyProviderValue)), converter)).IsFalse();
        await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(new EarlyProviderValue()), converter)).IsFalse();
    }

    /// <summary>An instance provider affects only its instance and removal restores type-level discovery.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InstanceProviderOverridesOnlyItsInstance()
    {
        RuntimeTypeRegistration<InstanceProviderValue>.RegisterConverter();
        var first = new InstanceProviderValue();
        var second = new InstanceProviderValue();
        var converter = new TypeConverter();
        var provider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(provider, first);
        try
        {
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(first), converter)).IsTrue();
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(second), converter)).IsFalse();
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverter(typeof(InstanceProviderValue)), converter)).IsFalse();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, first);
        }

        await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(first), converter)).IsFalse();
    }

    /// <summary>An unregistered provider attached to one instance receives its own registration.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InstanceProviderReceivesRegistration()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        var value = new InstanceRegistrationValue();
        var provider = new ReentrantProvider();
        try
        {
            RuntimeTypeRegistration<InstanceRegistrationValue>.RegisterConverter();
            TypeDescriptor.AddProvider(provider, value);
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(value)).IsSameReferenceAs(provider.Converter);
            await Assert.That(provider.Calls).IsEqualTo(1);
            await Assert.That(RuntimeTypeRegistry.GetConverter(typeof(InstanceRegistrationValue))).IsNotSameReferenceAs(provider.Converter);
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(value)).IsSameReferenceAs(provider.Converter);
            await Assert.That(provider.Calls).IsEqualTo(1);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, value);
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Instance-provider failures propagate and a later lookup can register the same provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InstanceProviderRegistrationFailureCanBeRetried()
    {
        const int expectedCalls = 2;
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        var value = new InstanceRegistrationRetryValue();
        var provider = new ReentrantProvider { FailNext = true };
        try
        {
            RuntimeTypeRegistration<InstanceRegistrationRetryValue>.RegisterConverter();
            TypeDescriptor.AddProvider(provider, value);
            await Assert.That(() => RuntimeTypeRegistry.GetConverterForInstance(value)).Throws<InvalidOperationException>();
            await Assert.That(RuntimeTypeRegistry.GetConverterForInstance(value)).IsSameReferenceAs(provider.Converter);
            await Assert.That(provider.Calls).IsEqualTo(expectedCalls);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, value);
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Registered property lookup also initializes the instance provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InstanceProviderReceivesRegistrationForProperties()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        var value = new InstancePropertyRegistrationValue();
        var provider = new ReentrantProvider();
        try
        {
            RuntimeTypeRegistration<InstancePropertyRegistrationValue>.RegisterConverter();
            TypeDescriptor.AddProvider(provider, value);
            _ = RuntimeTypeRegistry.GetPropertiesForInstance(value);
            await Assert.That(provider.Calls).IsEqualTo(1);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, value);
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Instance lookup restores registration when removal reveals an unregistered type provider.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InstanceLookupRestoresUnderlyingTypeRegistration()
    {
        var value = new EarlyInstanceValue();
        var converter = new TypeConverter();
        var provider = new ProbeProvider(converter);
        TypeDescriptor.AddProvider(provider, typeof(EarlyInstanceValue));
        try
        {
            RuntimeTypeRegistration<EarlyInstanceValue>.RegisterConverter();
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(value), converter)).IsTrue();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(EarlyInstanceValue));
        }

        await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(value), converter)).IsFalse();
    }

    /// <summary>A provider may query its converter while handling registration without recursively registering itself.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProviderCanQueryConverterDuringRegistration()
    {
        RuntimeTypeRegistration<ReentrantValue>.RegisterConverter();
        var value = new ReentrantValue();
        var provider = new ReentrantProvider();
        TypeDescriptor.AddProvider(provider, typeof(ReentrantValue));
        try
        {
            var result = RuntimeTypeRegistry.GetConverterForInstance(value);
            await Assert.That(ReferenceEquals(result, provider.Converter)).IsTrue();
            await Assert.That(ReferenceEquals(provider.Observed, provider.Converter)).IsTrue();
            await Assert.That(provider.Calls).IsEqualTo(1);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ReentrantValue));
        }
    }

    /// <summary>A failed provider registration does not prevent a later retry on the same thread.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ProviderRegistrationFailureAllowsRetry()
    {
        const int ExpectedCalls = 2;
        RuntimeTypeRegistration<RetryValue>.RegisterConverter();
        var value = new RetryValue();
        var provider = new ReentrantProvider { FailNext = true };
        TypeDescriptor.AddProvider(provider, typeof(RetryValue));
        try
        {
            await Assert.That(() => RuntimeTypeRegistry.GetConverterForInstance(value)).Throws<InvalidOperationException>();
            await Assert.That(ReferenceEquals(RuntimeTypeRegistry.GetConverterForInstance(value), provider.Converter)).IsTrue();
            await Assert.That(provider.Calls).IsEqualTo(ExpectedCalls);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(RetryValue));
        }
    }

    /// <summary>XAML converter lookup restores a replacement provider and permits retry after registration failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XamlConverterLookupRestoresProviderAndRetries()
    {
        const int expectedRegistrations = 2;
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        ReentrantProvider? provider = null;
        try
        {
            RuntimeTypeRegistration<BridgeValue>.RegisterConverter();
            provider = new() { FailNext = true };
            var value = new BridgeValue();
            TypeDescriptor.AddProvider(provider, value.GetType());
            await Assert.That(static () => System.Xaml.XamlRegisteredConverter.GetConverter(typeof(BridgeValue), null)).Throws<InvalidOperationException>();
            await Assert.That(System.Xaml.XamlRegisteredConverter.GetConverter(typeof(BridgeValue), null)).IsSameReferenceAs(provider.Converter);
            await Assert.That(provider.Calls).IsEqualTo(expectedRegistrations);
        }
        finally
        {
            if (provider is not null)
            {
                TypeDescriptor.RemoveProvider(provider, typeof(BridgeValue));
            }

            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>WindowsBase ownership prevents a second standalone callback for the same type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task WindowsBaseAndStandaloneRegistrationsDoNotDuplicateCallbacks()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        RuntimeTypeRegistration<BridgeValue>.RegisterConverter();
        XamlValueSerializerRegistration<BridgeValue>.RegisterConverter();
        var provider = new UnregisteredProvider();
        TypeDescriptor.AddProvider(provider, typeof(BridgeValue));
        try
        {
            _ = System.Xaml.XamlRegisteredConverter.GetConverter(typeof(BridgeValue), null);
            await Assert.That(provider.Calls).IsEqualTo(1);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(BridgeValue));
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Standalone registration shares the WindowsBase guard when a provider reenters XAML lookup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MixedRegistrationReentryDoesNotDuplicateCallbacks()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        _ = new MixedValue();
        RuntimeTypeRegistration<MixedValue>.RegisterConverter();
        var provider = new MixedReentrantProvider();
        TypeDescriptor.AddProvider(provider, typeof(MixedValue));
        try
        {
            XamlValueSerializerRegistration<MixedValue>.RegisterConverter();
            await Assert.That(provider.Calls).IsEqualTo(1);
            await Assert.That(provider.Observed).IsNotNull();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(MixedValue));
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Initial WindowsBase registration guards reentry and permits retry after provider failure.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialFrameworkRegistrationGuardsReentryAndRetry()
    {
        const int expectedCalls = 2;
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        _ = new InitialReentryValue();
        var provider = new InitialReentrantProvider();
        TypeDescriptor.AddProvider(provider, typeof(InitialReentryValue));
        try
        {
            await Assert.That(static () => RuntimeTypeRegistration<InitialReentryValue>.RegisterConverter()).Throws<InvalidOperationException>();
            RuntimeTypeRegistration<InitialReentryValue>.RegisterConverter();
            await Assert.That(provider.Calls).IsEqualTo(expectedCalls);
            await Assert.That(provider.Observed).IsNotNull();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(InitialReentryValue));
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Independent framework hooks remain available without one replacing another.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XamlConverterLookupInvokesMultipleHooks()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        var firstCalls = 0;
        var secondCalls = 0;
        Action<Type> first = _ => firstCalls++;
        Action<Type> second = _ => secondCalls++;
        try
        {
            TypeDescriptor.RegisterType<BridgeValue>();
            System.Xaml.XamlRegisteredConverter.SetProviderRegistrationHook(first);
            System.Xaml.XamlRegisteredConverter.SetProviderRegistrationHook(second);
            _ = System.Xaml.XamlRegisteredConverter.GetConverter(typeof(BridgeValue), null);
            await Assert.That(firstCalls).IsEqualTo(1);
            await Assert.That(secondCalls).IsEqualTo(1);
        }
        finally
        {
            GC.KeepAlive(first);
            GC.KeepAlive(second);
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>XAML property conversion uses a descriptor's registered converter override.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task XamlPropertyConverterUsesRegisteredDescriptor()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var descriptor = new RegisteredPropertyDescriptor();
            await Assert.That(System.Xaml.XamlRegisteredConverter.GetConverter(descriptor)).IsSameReferenceAs(descriptor.RegisteredConverter);
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>WindowsBase property registration also supplies System.Xaml static-member metadata.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PropertyRegistrationSuppliesXamlStaticMetadata()
    {
        var hadSwitch = AppContext.TryGetSwitch(ReflectionSwitch, out var original);
        AppContext.SetSwitch(ReflectionSwitch, false);
        try
        {
            var owner = new StaticRegistrationValue();
            RuntimeTypeRegistry.RegisterPropertyLookup(typeof(StaticRegistrationValue));
            var property = RPF.XamlStaticMemberRegistry.GetProperty(owner.GetType(), nameof(StaticRegistrationValue.Value));
            await Assert.That(property!.GetValue(null)).IsEqualTo("registered");
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, hadSwitch ? original : System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported);
        }
    }

    /// <summary>Provides a static member for the registration bridge test.</summary>
    private sealed class StaticRegistrationValue
    {
        /// <summary>Gets a public static value.</summary>
        public static string Value => "registered";

        /// <summary>Gets or sets an instance value.</summary>
        public int Instance { get; set; }
    }

    /// <summary>Supplies an explicit registered property converter without reflective discovery.</summary>
    private sealed class RegisteredPropertyDescriptor() : PropertyDescriptor("Value", [])
    {
        /// <summary>Gets the converter returned by the registered override.</summary>
        public TypeConverter RegisteredConverter { get; } = new();

        /// <inheritdoc/>
        public override TypeConverter ConverterFromRegisteredType => RegisteredConverter;

        /// <inheritdoc/>
        public override Type ComponentType => typeof(BridgeValue);

        /// <inheritdoc/>
        public override bool IsReadOnly => false;

        /// <inheritdoc/>
        public override Type PropertyType => typeof(int);

        /// <inheritdoc/>
        public override bool CanResetValue(object component) => false;

        /// <inheritdoc/>
        public override object? GetValue(object? component) => null;

        /// <inheritdoc/>
        public override void ResetValue(object component)
        {
        }

        /// <inheritdoc/>
        public override void SetValue(object? component, object? value)
        {
        }

        /// <inheritdoc/>
        public override bool ShouldSerializeValue(object component) => false;
    }

    /// <summary>Isolates XAML provider registration from other tests.</summary>
    private sealed class BridgeValue
    {
        /// <summary>Gets or sets the fixture value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Isolates type registration from other tests.</summary>
    private sealed class EarlyProviderValue
    {
        /// <summary>Gets or sets a property retained by the default descriptor.</summary>
        public int Value { get; set; }
    }

    /// <summary>Isolates instance lookup following removal of an earlier type provider.</summary>
    private sealed class EarlyInstanceValue
    {
        /// <summary>Gets or sets a property retained by the default descriptor.</summary>
        public int Value { get; set; }
    }

    /// <summary>Isolates instance-provider behavior from other tests.</summary>
    private sealed class InstanceProviderValue
    {
        /// <summary>Gets or sets a property retained by the default descriptor.</summary>
        public int Value { get; set; }
    }

    /// <summary>Isolates instance-provider registration from other tests.</summary>
    private sealed class InstanceRegistrationValue
    {
        /// <summary>Gets or sets a retained property.</summary>
        public int Value { get; set; }
    }

    /// <summary>Isolates retry after failed instance-provider registration.</summary>
    private sealed class InstanceRegistrationRetryValue
    {
        /// <summary>Gets or sets a retained property.</summary>
        public int Value { get; set; }
    }

    /// <summary>Isolates registration during instance property lookup.</summary>
    private sealed class InstancePropertyRegistrationValue
    {
        /// <summary>Gets or sets a retained property.</summary>
        public int Value { get; set; }
    }

    /// <summary>Isolates reentrant provider registration from other tests.</summary>
    private sealed class ReentrantValue
    {
        /// <summary>Gets or sets a property retained by the default descriptor.</summary>
        public int Value { get; set; }
    }

    /// <summary>Isolates retry behavior after a failed provider registration.</summary>
    private sealed class RetryValue
    {
        /// <summary>Gets or sets a property retained by the default descriptor.</summary>
        public int Value { get; set; }
    }

    /// <summary>Looks up its own converter during registered-type setup.</summary>
    private sealed class ReentrantProvider : TypeDescriptionProvider
    {
        /// <summary>Whether the registration callback is active.</summary>
        private bool _inside;

        /// <summary>Gets the provider's converter.</summary>
        internal TypeConverter Converter { get; } = new();

        /// <summary>Gets the converter seen during registration.</summary>
        internal TypeConverter? Observed { get; private set; }

        /// <summary>Gets the number of registration calls.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets or sets whether the next registration fails.</summary>
        internal bool FailNext { get; set; }

        /// <summary>Gets or sets whether registration completed.</summary>
        private bool Registered { get; set; }

        /// <inheritdoc/>
        public override void RegisterType<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
                DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
                DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>()
        {
            Calls++;
            if (_inside)
            {
                throw new InvalidOperationException("Reentrant registration was repeated.");
            }

            _inside = true;
            try
            {
                if (FailNext)
                {
                    FailNext = false;
                    throw new InvalidOperationException("Registration failed.");
                }

                Observed = RuntimeTypeRegistry.GetConverter(typeof(T));
                Registered = true;
            }
            finally
            {
                _inside = false;
            }
        }

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ProbeDescriptor(Converter);

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => Registered;
    }

    /// <summary>Isolates initial-registration reentry from other types.</summary>
    private sealed class InitialReentryValue
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Fails its first registration, then reenters both standalone registration and XAML lookup.</summary>
    private sealed class InitialReentrantProvider : TypeDescriptionProvider
    {
        /// <summary>Whether the provider has completed registration.</summary>
        private bool _registered;

        /// <summary>Gets the number of registration callbacks.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the converter observed during registration.</summary>
        internal TypeConverter? Observed { get; private set; }

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => _registered;

        /// <inheritdoc/>
        public override void RegisterType<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
                DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
                DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>()
        {
            const int expectedCalls = 2;
            Calls++;
            if (Calls == 1)
            {
                throw new InvalidOperationException("First registration failed.");
            }

            if (Calls != expectedCalls)
            {
                throw new InvalidOperationException("Duplicate initial registration during reentry.");
            }

            XamlValueSerializerRegistration<T>.RegisterConverter();
            Observed = System.Xaml.XamlRegisteredConverter.GetConverter(typeof(T), null);
            _registered = true;
        }

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ProbeDescriptor(new TypeConverter());
    }

    /// <summary>Isolates mixed-owner reentry from other type registrations.</summary>
    private sealed class MixedValue
    {
        /// <summary>Gets or sets a sample value.</summary>
        public int Value { get; set; }
    }

    /// <summary>Reenters XAML converter discovery before its registration completes.</summary>
    private sealed class MixedReentrantProvider : TypeDescriptionProvider
    {
        /// <summary>Whether provider registration has completed.</summary>
        private bool _registered;

        /// <summary>Gets the number of registration callbacks.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the converter observed during registration.</summary>
        internal TypeConverter? Observed { get; private set; }

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => _registered;

        /// <inheritdoc/>
        public override void RegisterType<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
                DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
                DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>()
        {
            Calls++;
            if (Calls != 1)
            {
                throw new InvalidOperationException("Duplicate registration during reentry.");
            }

            Observed = System.Xaml.XamlRegisteredConverter.GetConverter(typeof(T), null);
            _registered = true;
        }

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ProbeDescriptor(new TypeConverter());
    }

    /// <summary>Counts registration without reporting the type as registered.</summary>
    private sealed class UnregisteredProvider : TypeDescriptionProvider
    {
        /// <summary>Gets the number of registration attempts.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => false;

        /// <inheritdoc/>
        public override void RegisterType<
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors | DynamicallyAccessedMemberTypes.PublicFields |
                DynamicallyAccessedMemberTypes.Interfaces | DynamicallyAccessedMemberTypes.PublicProperties |
                DynamicallyAccessedMemberTypes.PublicMethods | DynamicallyAccessedMemberTypes.PublicEvents)] T>() => Calls++;

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ProbeDescriptor(new TypeConverter());
    }

    /// <summary>Returns a supplied converter through registered and ordinary descriptor APIs.</summary>
    /// <param name="converter">The supplied converter.</param>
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

    /// <summary>Exposes a converter through both descriptor APIs.</summary>
    /// <param name="converter">The supplied converter.</param>
    private sealed class ProbeDescriptor(TypeConverter converter) : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        [RequiresUnreferencedCode("Matches the TypeDescriptor virtual method contract.")]
        public override TypeConverter GetConverter() => converter;

        /// <inheritdoc/>
        public override TypeConverter GetConverterFromRegisteredType() => converter;
    }
}
