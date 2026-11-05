// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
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

    /// <summary>A registered instance can be inspected without a prior type-provider lookup.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegisteredInstancePropertiesAreAvailable()
    {
        RuntimeTypeRegistration<SimpleModel>.RegisterConverter();
        var model = new SimpleModel { Name = "registered" };
        var property = RuntimeTypeRegistry.GetPropertiesForInstance(model)[nameof(SimpleModel.Name)];
        await Assert.That(property!.GetValue(model)).IsEqualTo("registered");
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

    /// <summary>A separately registered model for strict-mode lookup.</summary>
    public sealed class SimpleModel
    {
        /// <summary>Gets or sets its name.</summary>
        public string Name { get; set; } = string.Empty;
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
