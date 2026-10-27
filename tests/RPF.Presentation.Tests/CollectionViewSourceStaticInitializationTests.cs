// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks static initialization and dependency-property registration for collection-view sources.</summary>
public sealed class CollectionViewSourceStaticInitializationTests
{
    /// <summary>The number of public collection-view source dependency properties.</summary>
    private const int DependencyPropertyCount = 12;

    /// <summary>The type retains the canonical relaxed static-initialization flag.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TypeAllowsBeforeFieldInitialization()
    {
        var attributes = typeof(CollectionViewSource).Attributes;
        await Assert.That((attributes & TypeAttributes.BeforeFieldInit) != 0).IsTrue();
    }

    /// <summary>Every public dependency-property field is readonly, registered, and owned by its declaring type.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task PublicDependencyPropertyFieldsAreInitializedAndOwned()
    {
        var fields = typeof(CollectionViewSource).GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
        var source = new CollectionViewSource();
        var count = 0;
        foreach (var field in fields)
        {
            if (field.FieldType != typeof(DependencyProperty))
            {
                continue;
            }

            count++;
            await Assert.That(field.IsInitOnly).IsTrue();
            var property = (DependencyProperty)field.GetValue(null)!;
            await Assert.That((object?)property).IsNotNull();
            await Assert.That(property.OwnerType).IsEqualTo(typeof(CollectionViewSource));
            await Assert.That(property.GetMetadata(typeof(CollectionViewSource))).IsTypeOf<FrameworkPropertyMetadata>();
            if (property.ReadOnly)
            {
                await Assert.That(() => source.SetValue(property, property.DefaultMetadata.DefaultValue)).Throws<InvalidOperationException>();
            }
        }

        await Assert.That(count).IsEqualTo(DependencyPropertyCount);
    }

    /// <summary>Readonly view and live-capability properties reject public writes while requests remain writable.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ReadOnlyPropertiesRetainTheirKeysAndLiveRequestsRemainWritable()
    {
        var source = new CollectionViewSource { Source = new ArrayList { "first", "second" } };
        var view = source.View;
        await Assert.That((object?)view).IsNotNull();
        await Assert.That(() => source.SetValue(CollectionViewSource.ViewProperty, view)).Throws<InvalidOperationException>();

        var capability = CollectionViewSource.CanChangeLiveSortingProperty;
        await Assert.That(() => source.SetValue(capability, true)).Throws<InvalidOperationException>();
        source.SetValue(CollectionViewSource.IsLiveSortingRequestedProperty, true);
        await Assert.That(source.IsLiveSortingRequested).IsTrue();
        await Assert.That(source.IsLiveSorting).IsTrue();

        var replacement = new ArrayList { "replacement" };
        source.Source = replacement;
        await Assert.That((object)source.View.SourceCollection).IsSameReferenceAs(replacement);
        await Assert.That(ReferenceEquals(source.View, view)).IsFalse();
    }
}
