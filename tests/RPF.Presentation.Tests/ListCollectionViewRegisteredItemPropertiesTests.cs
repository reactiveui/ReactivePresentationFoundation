// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Windows.Data;
using RPF;

namespace RPF.Presentation.Tests;

/// <summary>Checks representative-item metadata through current registered providers.</summary>
[NotInParallel]
public sealed class ListCollectionViewRegisteredItemPropertiesTests
{
    /// <summary>The provider-defined property name.</summary>
    private const string VirtualProperty = "Virtual";

    /// <summary>Typed sources use the current type provider, even when empty, and ignore instance providers.</summary>
    /// <param name="fallback">Whether reflection fallback is enabled.</param>
    /// <param name="populated">Whether a representative item exists.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, true)]
    [Arguments(true, false)]
    [Arguments(false, true)]
    [Arguments(false, false)]
    public async Task TypedSourceTracksTypeProvider(bool fallback, bool populated)
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, fallback);
        try
        {
            RuntimeTypeRegistration<Model>.RegisterConverter();
            var item = new Model();
            var source = populated ? new List<Model> { item } : [];
            var view = new ListCollectionView(source);
            await Assert.That(view.ItemProperties![0].Name).IsEqualTo(nameof(Model.Name));
            var instanceProvider = new ProbeProvider();
            TypeDescriptor.AddProvider(instanceProvider, item);
            try
            {
                await Assert.That(view.ItemProperties![0].Name).IsEqualTo(nameof(Model.Name));
            }
            finally
            {
                TypeDescriptor.RemoveProvider(instanceProvider, item);
            }

            var typeProvider = new ProbeProvider();
            TypeDescriptor.AddProvider(typeProvider, typeof(Model));
            try
            {
                await Assert.That(view.ItemProperties![0].Name).IsEqualTo(VirtualProperty);
                await Assert.That(view.ItemProperties[0].Descriptor).IsTypeOf<ProbeProperty>();
            }
            finally
            {
                TypeDescriptor.RemoveProvider(typeProvider, typeof(Model));
            }

            await Assert.That(view.ItemProperties![0].Name).IsEqualTo(nameof(Model.Name));
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Both discovery modes observe late and instance-specific providers and restore the original metadata.</summary>
    /// <param name="fallback">Whether reflection fallback is enabled.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task RepresentativeItemTracksCurrentProvider(bool fallback)
    {
        const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        AppContext.SetSwitch(ReflectionSwitch, fallback);
        try
        {
            RuntimeTypeRegistration<Model>.RegisterConverter();
            var item = new Model();
            var view = new ListCollectionView(new ArrayList { null, item });
            await Assert.That(view.ItemProperties![0].Name).IsEqualTo(nameof(Model.Name));
            var typeProvider = new ProbeProvider();
            TypeDescriptor.AddProvider(typeProvider, typeof(Model));
            try
            {
                await Assert.That(view.ItemProperties![0].Name).IsEqualTo(VirtualProperty);
            }
            finally
            {
                TypeDescriptor.RemoveProvider(typeProvider, typeof(Model));
            }

            await Assert.That(view.ItemProperties![0].Name).IsEqualTo(nameof(Model.Name));
            var provider = new ProbeProvider();
            TypeDescriptor.AddProvider(provider, item);
            try
            {
                await Assert.That(view.ItemProperties![0].Name).IsEqualTo(VirtualProperty);
            }
            finally
            {
                TypeDescriptor.RemoveProvider(provider, item);
            }

            await Assert.That(view.ItemProperties![0].Name).IsEqualTo(nameof(Model.Name));
        }
        finally
        {
            AppContext.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>A model whose getter must not run while metadata is discovered.</summary>
    public sealed class Model
    {
        /// <summary>Gets an intentionally unreadable value.</summary>
        public string Name => throw new InvalidOperationException("Metadata discovery must not read the item.");
    }

    /// <summary>Provides metadata for the selected instance.</summary>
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

    /// <summary>Exposes a synthetic property without reading the item.</summary>
    private sealed class ProbeDescriptor : CustomTypeDescriptor
    {
        /// <inheritdoc/>
        [RequiresUnreferencedCode("Matches the TypeDescriptor virtual method contract.")]
        public override PropertyDescriptorCollection GetProperties() => GetPropertiesFromRegisteredType();

        /// <inheritdoc/>
        public override PropertyDescriptorCollection GetPropertiesFromRegisteredType() => new([new ProbeProperty()]);
    }

    /// <summary>Describes the synthetic property.</summary>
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
        public override object? GetValue(object? component) => throw new InvalidOperationException("Metadata discovery must not read the item.");

        /// <inheritdoc/>
        public override void ResetValue(object component) { }

        /// <inheritdoc/>
        public override void SetValue(object? component, object? value) { }

        /// <inheritdoc/>
        public override bool ShouldSerializeValue(object component) => false;
    }
}
