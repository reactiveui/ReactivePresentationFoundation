// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using RPF;

namespace AnimationConverterAot;

/// <summary>Checks instance-property lookup through current TypeDescriptor providers.</summary>
[NotInParallel]
public sealed class PropertyDescriptorTests
{
    /// <summary>The provider-defined property name.</summary>
    private const string VirtualProperty = "Virtual";

    /// <summary>The value returned by the provider-defined property.</summary>
    private const string Provided = "provided";

    /// <summary>Custom type readers remain separate by reference and run on each request.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CustomTypePropertyReadersPreserveIdentityAndRefresh()
    {
        const int ExpectedCount = 2;
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            Skip.Test("Custom type registration is used only when reflection fallback is disabled.");
            return;
        }

        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(ClrModel));
        var property = typeof(ClrModel).GetProperty(nameof(ClrModel.Name))!;
        var wrapper = new TypeDelegator(typeof(ClrModel));
        var other = new TypeDelegator(typeof(ClrModel));
        var calls = 0;
        RuntimeTypeRegistry.RegisterCustomTypeProperties(wrapper, () =>
        {
            calls++;
            return [property];
        });

        await Assert.That(RuntimeTypeRegistry.GetCustomTypeProperties(wrapper)![0]).IsSameReferenceAs(property);
        await Assert.That(RuntimeTypeRegistry.GetCustomTypeProperties(wrapper)![0]).IsSameReferenceAs(property);
        await Assert.That(calls).IsEqualTo(ExpectedCount);
        await Assert.That(() => RuntimeTypeRegistry.GetCustomTypeProperties(other)).Throws<RuntimeTypeRegistrationException>();
        await Assert.That(RuntimeTypeRegistry.GetCustomTypeProperties(typeof(ClrModel))!.Length).IsEqualTo(ExpectedCount);
        RuntimeTypeRegistry.RegisterCustomTypeProperties(wrapper, static () => null);
        await Assert.That(RuntimeTypeRegistry.GetCustomTypeProperties(wrapper)).IsNull();
        var failure = new InvalidOperationException("Custom metadata failure.");
        RuntimeTypeRegistry.RegisterCustomTypeProperties(wrapper, () => throw failure);
        var observed = await Assert.That(() => RuntimeTypeRegistry.GetCustomTypeProperties(wrapper)).Throws<InvalidOperationException>();
        await Assert.That(observed).IsSameReferenceAs(failure);
    }

    /// <summary>Types registered directly with TypeDescriptor remain supported.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DirectlyRegisteredTypePropertiesAreAvailable()
    {
        TypeDescriptor.RegisterType<DirectModel>();
        await Assert.That(RuntimeTypeRegistry.GetPropertiesForType(typeof(DirectModel))[nameof(DirectModel.Name)]).IsNotNull();
    }

    /// <summary>Type metadata follows provider changes in registered-only publication.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredTypePropertiesFollowProviderChanges()
    {
        RuntimeTypeRegistration<Model>.RegisterConverter();
        await Assert.That(RuntimeTypeRegistry.GetPropertiesForType(typeof(Model))[nameof(Model.Name)]).IsNotNull();
        var provider = new ProbeProvider();
        TypeDescriptor.AddProvider(provider, typeof(Model));
        try
        {
            await Assert.That(RuntimeTypeRegistry.GetPropertiesForType(typeof(Model))[VirtualProperty]).IsNotNull();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(Model));
        }

        await Assert.That(RuntimeTypeRegistry.GetPropertiesForType(typeof(Model))[nameof(Model.Name)]).IsNotNull();
    }

    /// <summary>Registered CLR lookup retains public and static properties without consulting providers.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredClrPropertyLookupUsesClrMetadata()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(ClrModel));
        var property = RuntimeTypeRegistry.GetPublicProperty(typeof(ClrModel), nameof(ClrModel.Name));
        var staticProperty = RuntimeTypeRegistry.GetPublicProperty(typeof(ClrModel), nameof(ClrModel.StaticName));
        await Assert.That(property!.GetValue(new ClrModel())).IsEqualTo("instance");
        await Assert.That(staticProperty!.GetValue(null)).IsEqualTo("static");
        await Assert.That(RuntimeTypeRegistry.GetPublicProperty(typeof(ClrModel), "NoSuchProperty123")).IsNull();
        await Assert.That(RuntimeTypeRegistry.GetPublicProperty(typeof(ClrModel), "name")).IsNull();
        TypeDescriptor.RegisterType<ClrModel>();
        var provider = new ProbeProvider();
        TypeDescriptor.AddProvider(provider, typeof(ClrModel));
        try
        {
            await Assert.That(RuntimeTypeRegistry.GetPublicProperty(typeof(ClrModel), nameof(ClrModel.Name))).IsNotNull();
            await Assert.That(RuntimeTypeRegistry.GetPublicProperty(typeof(ClrModel), VirtualProperty)).IsNull();
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(ClrModel));
        }

        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(AmbiguousIndexers));
        await Assert.That(static () => RuntimeTypeRegistry.GetPublicProperty(typeof(AmbiguousIndexers), "Item")).Throws<AmbiguousMatchException>();
    }

    /// <summary>Registered-only CLR lookup reports missing metadata instead of guessing.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task UnregisteredClrPropertyReportsMissingMetadata()
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(RuntimeTypeRegistry.GetPublicProperty(typeof(UnregisteredClrModel), nameof(UnregisteredClrModel.Name))).IsNotNull();
            return;
        }

        await Assert.That(static () => RuntimeTypeRegistry.GetPublicProperty(typeof(UnregisteredClrModel), nameof(UnregisteredClrModel.Name)))
            .Throws<RuntimeTypeRegistrationException>();
    }

    /// <summary>A registered instance can be inspected without a prior type-provider lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredInstancePropertiesAreAvailable()
    {
        const string Registered = "registered";
        RuntimeTypeRegistration<SimpleModel>.RegisterConverter();
        var model = new SimpleModel { Name = Registered };
        var property = RuntimeTypeRegistry.GetPropertiesForInstance(model)[nameof(SimpleModel.Name)];
        await Assert.That(property!.GetValue(model)).IsEqualTo(Registered);
        await Assert.That(RuntimeTypeRegistry.GetPublicProperty(typeof(SimpleModel), nameof(SimpleModel.Name))!.GetValue(model)).IsEqualTo(Registered);
    }

    /// <summary>Registered reflection metadata remains usable through the current provider.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredPropertiesAndInstanceProviderAreObserved()
    {
        const string Original = "original";
        RuntimeTypeRegistration<Model>.RegisterConverter();
        var model = new Model { Name = Original };
        await Assert.That(RuntimeTypeRegistry.GetPropertiesForInstance(model)[nameof(Model.Name)]!.GetValue(model)).IsEqualTo(Original);

        var typeProvider = new ProbeProvider();
        TypeDescriptor.AddProvider(typeProvider, typeof(Model));
        try
        {
            await Assert.That(RuntimeTypeRegistry.GetPropertiesForInstance(model)[VirtualProperty]!.GetValue(model)).IsEqualTo(Provided);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(typeProvider, typeof(Model));
        }

        await Assert.That(RuntimeTypeRegistry.GetPropertiesForInstance(model)[nameof(Model.Name)]!.GetValue(model)).IsEqualTo(Original);

        var provider = new ProbeProvider();
        TypeDescriptor.AddProvider(provider, model);
        try
        {
            await Assert.That(RuntimeTypeRegistry.GetPropertiesForInstance(model)[VirtualProperty]!.GetValue(model)).IsEqualTo(Provided);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, model);
        }

        await Assert.That(RuntimeTypeRegistry.GetPropertiesForInstance(model)[nameof(Model.Name)]!.GetValue(model)).IsEqualTo(Original);
    }

    /// <summary>An ordinary registered model.</summary>
    public sealed class Model
    {
        /// <summary>Gets or sets its name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>A model registered with TypeDescriptor directly.</summary>
    public sealed class DirectModel
    {
        /// <summary>Gets or sets its name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>A separately registered model for strict-mode lookup.</summary>
    public sealed class SimpleModel
    {
        /// <summary>Gets or sets its name.</summary>
        public string Name { get; set; } = string.Empty;
    }

    /// <summary>A type registered only for CLR property lookup.</summary>
    public sealed class ClrModel
    {
        /// <summary>Gets a static property.</summary>
        public static string StaticName => "static";

        /// <summary>Gets an instance property.</summary>
        public string Name => "instance";
    }

    /// <summary>A CLR type with overloaded default properties.</summary>
    public sealed class AmbiguousIndexers
    {
        /// <summary>Gets an integer-indexed value.</summary>
        /// <param name="index">The numeric index.</param>
        /// <returns>The integer value passed to the indexer.</returns>
        public int this[int index] => index;

        /// <summary>Gets a string-indexed value.</summary>
        /// <param name="index">The text index.</param>
        /// <returns>The string value passed to the indexer.</returns>
        public string this[string index] => index;
    }

    /// <summary>A type intentionally omitted from the CLR property registry.</summary>
    public sealed class UnregisteredClrModel
    {
        /// <summary>Gets a property that must not be discovered without registration.</summary>
        public string Name => "unregistered";
    }

    /// <summary>Provides an instance-specific descriptor for either discovery mode.</summary>
    private sealed class ProbeProvider : TypeDescriptionProvider
    {
        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptor(
            [DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.AllConstructors | DynamicallyAccessedMemberTypes.AllEvents |
                DynamicallyAccessedMemberTypes.AllFields | DynamicallyAccessedMemberTypes.AllMethods | DynamicallyAccessedMemberTypes.AllNestedTypes |
                DynamicallyAccessedMemberTypes.AllProperties | DynamicallyAccessedMemberTypes.Interfaces)] Type objectType,
            object? instance) => GetTypeDescriptorFromRegisteredType(objectType, instance);

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetTypeDescriptorFromRegisteredType(Type objectType, object? instance) => new ProbeDescriptor();

        /// <inheritdoc/>
        public override bool IsRegisteredType(Type type) => true;

        /// <inheritdoc/>
        public override ICustomTypeDescriptor GetExtendedTypeDescriptorFromRegisteredType(object instance) => new ExtendedDescriptor();

        /// <summary>The model has no extended properties.</summary>
        private sealed class ExtendedDescriptor : CustomTypeDescriptor
        {
            /// <inheritdoc/>
            public override PropertyDescriptorCollection GetPropertiesFromRegisteredType() => PropertyDescriptorCollection.Empty;
        }
    }

    /// <summary>Supplies a property without reflection.</summary>
    private sealed class ProbeDescriptor : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        [RequiresUnreferencedCode("Matches the TypeDescriptor virtual method contract.")]
        public override PropertyDescriptorCollection GetProperties() => GetPropertiesFromRegisteredType();

        /// <inheritdoc/>
        public override PropertyDescriptorCollection GetPropertiesFromRegisteredType() => new([new ProbeProperty()]);
    }

    /// <summary>A property supplied by the instance provider.</summary>
    private sealed class ProbeProperty() : PropertyDescriptor(VirtualProperty, null)
    {
        /// <inheritdoc/>
        public override Type ComponentType => typeof(Model);

        /// <inheritdoc/>
        public override bool IsReadOnly => true;

        /// <inheritdoc/>
        public override Type PropertyType => typeof(string);

        /// <inheritdoc/>
        public override bool CanResetValue(object component) => false;

        /// <inheritdoc/>
        public override object GetValue(object? component) => Provided;

        /// <inheritdoc/>
        public override void ResetValue(object component) { }

        /// <inheritdoc/>
        public override void SetValue(object? component, object? value) { }

        /// <inheritdoc/>
        public override bool ShouldSerializeValue(object component) => false;
    }
}
