// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF's owner-qualified indexed CLR property placeholder.</summary>
public sealed class PropertyPathConverterIndexerPlaceholderTests
{
    /// <summary>Indexed properties resolve to one shared placeholder even with overloads or a custom name.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task IndexedPropertiesSharePlaceholder()
    {
        var single = Convert(typeof(SingleIndexer), "Item");
        var overloaded = Convert(typeof(OverloadedIndexer), "Item");
        var custom = Convert(typeof(CustomIndexer), "Slot");
        var inherited = Convert(typeof(DerivedIndexer), "Item");
        await Assert.That(single.Path).IsEqualTo("(0)");
        await Assert.That(single.PathParameters.Count).IsEqualTo(1);
        await Assert.That(single.PathParameters[0] is PropertyInfo).IsTrue();
        await Assert.That(overloaded.PathParameters[0]).IsSameReferenceAs(single.PathParameters[0]);
        await Assert.That(custom.PathParameters[0]).IsSameReferenceAs(single.PathParameters[0]);
        await Assert.That(inherited.PathParameters[0]).IsSameReferenceAs(single.PathParameters[0]);
    }

    /// <summary>The placeholder reads the source itself and exposes WPF's limited reflection surface.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PlaceholderReflectionAndValueContract()
    {
        var path = Convert(typeof(SingleIndexer), "Item");
        var property = (PropertyInfo)path.PathParameters[0];
        var source = new SingleIndexer();
        await Assert.That(property.Name).IsEqualTo("IndexerProperty");
        await Assert.That(property.PropertyType).IsEqualTo(typeof(object));
        await Assert.That(property.CanRead).IsTrue();
        await Assert.That(property.CanWrite).IsFalse();
        await Assert.That(property.GetGetMethod(true)).IsNull();
        await Assert.That(property.GetSetMethod(true)).IsNull();
        await Assert.That(property.GetIndexParameters().Length).IsEqualTo(0);
        await Assert.That(property.GetValue(source, null)).IsSameReferenceAs(source);
        await Assert.That(property.GetValue(null, null)).IsNull();
        await Assert.That(() => property.Attributes).Throws<NotImplementedException>();
        await Assert.That(() => property.DeclaringType).Throws<NotImplementedException>();
        await Assert.That(() => property.ReflectedType).Throws<NotImplementedException>();
        await Assert.That(() => property.GetAccessors(true)).Throws<NotImplementedException>();
        await Assert.That(() => property.GetCustomAttributes(false)).Throws<NotImplementedException>();
        await Assert.That(() => property.GetCustomAttributes(typeof(ObsoleteAttribute), false)).Throws<NotImplementedException>();
        await Assert.That(() => property.IsDefined(typeof(ObsoleteAttribute), false)).Throws<NotImplementedException>();
        await Assert.That(() => property.SetValue(source, new(), null)).Throws<NotImplementedException>();
        await Assert.That(() => new PropertyPathConverter().ConvertToString(path)).Throws<NotImplementedException>();
    }

    /// <summary>A derived normal property takes precedence over an inherited indexer.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DerivedNormalPropertyHidesInheritedIndexer()
    {
        var path = Convert(typeof(DerivedNormalProperty), "Item");
        var expected = typeof(DerivedNormalProperty).GetProperty(nameof(DerivedNormalProperty.Item), BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        await Assert.That(path.PathParameters[0]).IsEqualTo(expected);
    }

    /// <summary>A standalone converted placeholder transfers the source object through a binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task StandalonePlaceholderBindingReadsSource()
    {
        var source = new SingleIndexer();
        var target = new ContentControl();
        var expression = target.SetBinding(ContentControl.ContentProperty, new Binding { Source = source, Path = Convert(typeof(SingleIndexer), "Item") });
        var value = target.Content;
        expression.Dispose();
        await Assert.That(value).IsSameReferenceAs(source);
    }

    /// <summary>Converts an owner-qualified property name.</summary>
    /// <param name="owner">The owner type.</param>
    /// <param name="name">The indexed property name.</param>
    /// <returns>The converted property path.</returns>
    private static PropertyPath Convert(Type owner, string name) =>
        (PropertyPath)new PropertyPathConverter().ConvertFrom(new Resolver(owner), CultureInfo.InvariantCulture, $"(Owner.{name})")!;

    /// <summary>Provides a single indexer.</summary>
    public sealed class SingleIndexer
    {
        /// <summary>Gets an indexed value.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The indexed value.</returns>
        public string this[int index] => index.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Provides overloaded indexers.</summary>
    public sealed class OverloadedIndexer
    {
        /// <summary>Gets an indexed value.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The indexed value.</returns>
        public string this[int index] => index.ToString(CultureInfo.InvariantCulture);

        /// <summary>Gets an indexed value.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The indexed value.</returns>
        public string this[string index] => index;
    }

    /// <summary>Provides an indexer with a nonstandard CLR name.</summary>
    public sealed class CustomIndexer
    {
        /// <summary>Gets an indexed value.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The indexed value.</returns>
        [IndexerName("Slot")]
        public string this[int index] => index.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Provides an inherited indexer.</summary>
    public class BaseIndexer
    {
        /// <summary>Gets an indexed value.</summary>
        /// <param name="index">The index.</param>
        /// <returns>The indexed value.</returns>
        public string this[int index] => index.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>Inherits an indexer without hiding it.</summary>
    public sealed class DerivedIndexer : BaseIndexer;

    /// <summary>Hides an inherited indexer with a normal property.</summary>
    public sealed class DerivedNormalProperty : BaseIndexer
    {
        /// <summary>Gets the normal property value.</summary>
        public int Item => 1;
    }

    /// <summary>Resolves the owner type in converted paths.</summary>
    /// <param name="owner">The type to resolve.</param>
    private sealed class Resolver(Type owner) : ITypeDescriptorContext, IXamlTypeResolver
    {
        /// <inheritdoc/>
        public IContainer? Container => null;

        /// <inheritdoc/>
        public object? Instance => null;

        /// <inheritdoc/>
        public PropertyDescriptor? PropertyDescriptor => null;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IXamlTypeResolver) ? this : null;

        /// <inheritdoc/>
        public Type Resolve(string qualifiedTypeName) => qualifiedTypeName == "Owner" ? owner : null!;

        /// <inheritdoc/>
        public bool OnComponentChanging() => true;

        /// <inheritdoc/>
        public void OnComponentChanged()
        {
        }
    }
}
