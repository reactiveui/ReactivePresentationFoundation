// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows;
using MS.Internal.ComponentModel;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks native extended-view converter filtering, type guards and associations.</summary>
[NotInParallel]
public sealed class ExtendedDescriptorTests
{
    /// <summary>A top-level public converter is forwarded unchanged with one parent call.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicConverterPreservesIdentity()
    {
        var converter = new TypeConverter();
        var parent = new ConverterDescriptor(converter);
        var descriptor = new APCustomTypeDescriptor(parent, new DependencyObject());
        await Assert.That(descriptor.GetConverter()).IsSameReferenceAs(converter);
        await Assert.That(parent.Calls).IsEqualTo(1);
    }

    /// <summary>Native visibility uses IsPublic, so even publicly nested converters are filtered out.</summary>
    /// <param name="nested">Whether the converter is publicly nested rather than private.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NonTopLevelConvertersAreFiltered(bool nested)
    {
        TypeConverter converter = nested ? new NestedConverter() : new HiddenConverter();
        var parent = new ConverterDescriptor(converter);
        var descriptor = new APCustomTypeDescriptor(parent, new DependencyObject());
        await Assert.That(descriptor.GetConverter()).IsNull();
        await Assert.That(parent.Calls).IsEqualTo(1);
    }

    /// <summary>A null parent converter preserves the native dereference failure.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullConverterRetainsNativeFailure()
    {
        var parent = new ConverterDescriptor(null);
        var descriptor = new APCustomTypeDescriptor(parent, new DependencyObject());
        await Assert.That(() => descriptor.GetConverter()).Throws<NullReferenceException>();
        await Assert.That(parent.Calls).IsEqualTo(1);
    }

    /// <summary>Parent exceptions propagate without wrapping or extra calls.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterExceptionPreservesIdentity()
    {
        var failure = new InvalidOperationException("converter failure");
        var parent = new ConverterDescriptor(null, failure);
        var descriptor = new APCustomTypeDescriptor(parent, new DependencyObject());
        Exception? observed = null;
        try
        {
            _ = descriptor.GetConverter();
        }
        catch (InvalidOperationException error)
        {
            observed = error;
        }

        await Assert.That(observed).IsSameReferenceAs(failure);
        await Assert.That(parent.Calls).IsEqualTo(1);
    }

    /// <summary>Type instances retain the preceding provider descriptor and null fails in the preceding provider.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task TypeAndNullInstancesUseNativeProviderRoute()
    {
        var provider = new DependencyObjectProvider();
        var descriptor = provider.GetExtendedTypeDescriptor(typeof(DependencyObject));
        await Assert.That(descriptor is APCustomTypeDescriptor).IsFalse();
        await Assert.That(() => provider.GetExtendedTypeDescriptor(null!)).Throws<ArgumentNullException>();
    }

    /// <summary>Foreign instances require a real component association rather than a weakened type guard.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssociatedProxyUsesDependencyObjectStorage()
    {
        _ = ProbeOwner.ValueProperty;
        var provider = new DependencyObjectProvider();
        var proxy = new object();
        await Assert.That(() => provider.GetExtendedTypeDescriptor(proxy)).Throws<InvalidCastException>();
        var owner = new DependencyObject();
        TypeDescriptor.CreateAssociation(proxy, owner);
        try
        {
            var descriptor = provider.GetExtendedTypeDescriptor(proxy);
            await Assert.That(descriptor.GetProperties()["ProbeOwner.Value"]).IsNotNull();
        }
        finally
        {
            TypeDescriptor.RemoveAssociation(proxy, owner);
        }
    }

    /// <summary>An attached property visible on the associated dependency object.</summary>
    public static class ProbeOwner
    {
        /// <summary>The discoverable registration.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.RegisterAttached("Value", typeof(int), typeof(ProbeOwner));

        /// <summary>Gets the attached value.</summary>
        /// <param name="owner">The associated target.</param>
        /// <returns>The stored value.</returns>
        [AttachedPropertyBrowsableForType(typeof(DependencyObject))]
        public static int GetValue(DependencyObject owner) => (int)owner.GetValue(ValueProperty);
    }

    /// <summary>A publicly nested converter still does not satisfy Type.IsPublic.</summary>
    public sealed class NestedConverter : TypeConverter;

    /// <summary>An inaccessible converter filtered by the extended descriptor.</summary>
    private sealed class HiddenConverter : TypeConverter;

    /// <summary>Supplies an observable parent converter result.</summary>
    /// <param name="converter">The converter result, including null.</param>
    /// <param name="failure">An optional original exception.</param>
    private sealed class ConverterDescriptor(TypeConverter? converter, Exception? failure = null) : CustomTypeDescriptor
    {
        /// <summary>Gets the number of parent converter calls.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public override TypeConverter? GetConverter()
        {
            Calls++;
            if (failure is not null)
            {
                throw failure;
            }

            return converter;
        }
    }
}
