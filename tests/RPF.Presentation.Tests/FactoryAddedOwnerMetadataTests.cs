// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies factory defaults survive registration and unrelated owner metadata merging.</summary>
public sealed class FactoryAddedOwnerMetadataTests
{
    /// <summary>Clones the global frozen prototype for each added owner and inherited override.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AddedOwnersAndOverridesRetainPerOwnerFactoryDefaults()
    {
        var property = TextElement.TextEffectsProperty;
        _ = property.AddOwner(typeof(DefaultOwner)).AddOwner(typeof(MetadataOwner), new());
        property.OverrideMetadata(typeof(DerivedOwner), new());
        property.OverrideMetadata(typeof(NullOwner), new((object?)null));
        var prototype = (TextEffectCollection)property.DefaultMetadata.DefaultValue;
        DependencyObject[] owners = [new DefaultOwner(), new DefaultOwner(), new MetadataOwner(), new DerivedOwner()];
        var defaults = new List<TextEffectCollection>();
        foreach (var owner in owners)
        {
            var value = (TextEffectCollection)owner.GetValue(property)!;
            await Assert.That(property.GetMetadata(owner.GetType()).DefaultValue).IsSameReferenceAs(prototype);
            await Assert.That(value.IsFrozen).IsFalse();
            await Assert.That(ReferenceEquals(value, prototype)).IsFalse();
            await Assert.That(owner.GetValue(property)).IsSameReferenceAs(value);
            await Assert.That(owner.ReadLocalValue(property)).IsSameReferenceAs(DependencyProperty.UnsetValue);
            foreach (var other in defaults)
            {
                await Assert.That(ReferenceEquals(value, other)).IsFalse();
            }

            defaults.Add(value);
        }

        defaults[0].Add(new());
        await Assert.That(owners[0].ReadLocalValue(property)).IsSameReferenceAs(defaults[0]);
        await Assert.That(defaults[1].Count).IsEqualTo(0);
        await Assert.That(prototype.IsFrozen).IsTrue();
        await Assert.That(prototype.Count).IsEqualTo(0);
        await Assert.That(new NullOwner().GetValue(property)).IsNull();
        await Assert.That(property.GetMetadata(typeof(NullOwner)).DefaultValue).IsNull();
    }

    /// <summary>Preserves ordinary explicit null through global registration and added owners.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OrdinaryExplicitNullRemainsNullForAddedOwners()
    {
        var property = DependencyProperty.Register(
            nameof(OrdinaryExplicitNullRemainsNullForAddedOwners),
            typeof(object),
            typeof(DefaultOwner),
            new((object?)null));
        _ = property.AddOwner(typeof(MetadataOwner), new());
        property.OverrideMetadata(typeof(DerivedOwner), new());
        await Assert.That(property.DefaultMetadata.DefaultValue).IsNull();
        await Assert.That(new DefaultOwner().GetValue(property)).IsNull();
        await Assert.That(new MetadataOwner().GetValue(property)).IsNull();
        await Assert.That(new DerivedOwner().GetValue(property)).IsNull();
    }

    /// <summary>An unrelated owner using global metadata.</summary>
    private sealed class DefaultOwner : DependencyObject;

    /// <summary>An unrelated owner supplying unspecified metadata.</summary>
    private class MetadataOwner : DependencyObject;

    /// <summary>An owner inheriting factory metadata through an override.</summary>
    private sealed class DerivedOwner : MetadataOwner;

    /// <summary>An owner explicitly replacing its inherited factory with null.</summary>
    private sealed class NullOwner : MetadataOwner;
}
