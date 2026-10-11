// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Windows;
using MS.Internal.Data;

namespace RPF.Validation;

/// <summary>Checks registered property-path indexer resolution in the Native AOT fixture.</summary>
public sealed class PropertyPathIndexedAccessorTests
{
    /// <summary>Single and overloaded indexed properties resolve to the same placeholder.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredIndexersResolveToSingleton()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(SingleIndexer));
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(OverloadedIndexer));

        var single = PropertyPathIndexedAccessor.Resolve(typeof(SingleIndexer), "Item");
        var overloaded = PropertyPathIndexedAccessor.Resolve(typeof(OverloadedIndexer), "Item");
        await Assert.That(single).IsSameReferenceAs(IndexerPropertyInfo.Instance);
        await Assert.That(overloaded).IsSameReferenceAs(single);
        await Assert.That(PropertyPathIndexedAccessor.Resolve(typeof(SingleIndexer), "item")).IsNull();
    }

    /// <summary>A nearer ordinary CLR property wins over an inherited indexer with the same name.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task RegisteredHiddenOrdinaryPropertyRemainsAProperty()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(DerivedNormalProperty));

        var property = PropertyPathIndexedAccessor.Resolve(typeof(DerivedNormalProperty), "Item");
        await Assert.That(property?.DeclaringType).IsEqualTo(typeof(DerivedNormalProperty));
        await Assert.That(property?.PropertyType).IsEqualTo(typeof(int));
        await Assert.That(property!.GetValue(new DerivedNormalProperty())).IsEqualTo((object)1);
    }

    /// <summary>The placeholder exposes WPF's identifying and access behavior.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task PlaceholderReportsItsObservableBehavior()
    {
        RuntimeTypeRegistry.RegisterPropertyLookup(typeof(SingleIndexer));
        var placeholder = PropertyPathIndexedAccessor.Resolve(typeof(SingleIndexer), "Item")!;
        var owner = new SingleIndexer();

        await Assert.That(placeholder.Name).IsEqualTo("IndexerProperty");
        await Assert.That(placeholder.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(placeholder.CanRead).IsTrue();
        await Assert.That(placeholder.CanWrite).IsFalse();
        await Assert.That(placeholder.GetGetMethod(true)).IsNull();
        await Assert.That(placeholder.GetSetMethod(true)).IsNull();
        await Assert.That(placeholder.GetIndexParameters().Length).IsEqualTo(0);
        await Assert.That(placeholder.GetValue(owner, BindingFlags.Default, null, null, null)).IsSameReferenceAs(owner);
        await Assert.That(() => placeholder.GetAccessors(false)).Throws<NotImplementedException>();
        await Assert.That(() => placeholder.SetValue(owner, null, BindingFlags.Default, null, null, null)).Throws<NotImplementedException>();
        await Assert.That(() => placeholder.GetCustomAttributes(false)).Throws<NotImplementedException>();
        await Assert.That(() => placeholder.GetCustomAttributes(typeof(ObsoleteAttribute), false)).Throws<NotImplementedException>();
        await Assert.That(() => placeholder.IsDefined(typeof(ObsoleteAttribute), false)).Throws<NotImplementedException>();
    }

    /// <summary>An unregistered owner reports the missing registration when reflection fallback is disabled.</summary>
    /// <returns>The assertions.</returns>
    [Test]
    public async Task MissingRegistrationIsNotSwallowed()
    {
        if (RuntimeTypeRegistry.ReflectionFallbackEnabled)
        {
            await Assert.That(PropertyPathIndexedAccessor.Resolve(typeof(UnregisteredIndexer), "Item")).IsSameReferenceAs(IndexerPropertyInfo.Instance);
        }
        else
        {
            var error = await Assert.That(static () => PropertyPathIndexedAccessor.Resolve(typeof(UnregisteredIndexer), "Item"))
                .Throws<RuntimeTypeRegistrationException>();
            await Assert.That(error!.Message).Contains("RuntimeTypeRegistry.RegisterPropertyLookup(typeof(T))");
        }
    }

    /// <summary>Provides a single indexer.</summary>
    public sealed class SingleIndexer
    {
        /// <summary>Gets an indexed value.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The indexed value.</returns>
        public int this[int index] => index;
    }

    /// <summary>Provides overloaded indexers.</summary>
    public sealed class OverloadedIndexer
    {
        /// <summary>Gets an indexed value.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The indexed value.</returns>
        public int this[int index] => index;

        /// <summary>Gets an indexed value.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The indexed value.</returns>
        public string this[string index] => index;
    }

    /// <summary>Provides an inherited indexer.</summary>
    public class BaseIndexer
    {
        /// <summary>Gets an indexed value.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The indexed value.</returns>
        public int this[int index] => index;
    }

    /// <summary>Hides an inherited indexer with a normal property.</summary>
    public sealed class DerivedNormalProperty : BaseIndexer
    {
        /// <summary>Gets the normal property value.</summary>
        public int Item => 1;
    }

    /// <summary>Provides an indexer intentionally omitted from the registry.</summary>
    public sealed class UnregisteredIndexer
    {
        /// <summary>Gets an indexed value.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The indexed value.</returns>
        public int this[int index] => index;
    }
}
