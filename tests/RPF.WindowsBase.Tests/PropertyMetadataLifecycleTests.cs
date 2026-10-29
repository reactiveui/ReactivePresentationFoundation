// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks metadata merge failures cannot publish invalid owner state.</summary>
public sealed class PropertyMetadataLifecycleTests
{
    /// <summary>The successful owner override value.</summary>
    private const int DerivedDefault = 2;

    /// <summary>The rejected duplicate override value.</summary>
    private const int DuplicateDefault = 3;

    /// <summary>Unspecified value-type defaults are generated while explicit null is rejected.</summary>
    [Test]
    public void RegistrationDistinguishesUnspecifiedAndExplicitNull()
    {
        var metadata = new PropertyMetadata();
        var property = DependencyProperty.Register("GeneratedDefault", typeof(int), typeof(Owner), metadata);
        Require(Equals(metadata.DefaultValue, 0) && Equals(new Owner().GetValue(property), 0));
        Reject<ArgumentException>(static () => DependencyProperty.Register("ExplicitNull", typeof(int), typeof(Owner), new((object?)null)));
        Reject<ArgumentException>(static () => _ = new PropertyMetadata(DependencyProperty.UnsetValue));
        Reject<InvalidOperationException>(() => metadata.DefaultValue = 1);
        Reject<InvalidOperationException>(() => metadata.PropertyChangedCallback = null);
        Reject<InvalidOperationException>(() => metadata.CoerceValueCallback = null);
        Reject<InvalidOperationException>(() => DependencyProperty.Register("Reused", typeof(int), typeof(Owner), metadata));
    }

    /// <summary>Both extension failures and invalid defaults leave the inherited lookup and owner slot intact.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedMetadataDoesNotPublishOrInvalidateCachedDefaults()
    {
        var property = DependencyProperty.Register("FailureAtomicity", typeof(int), typeof(Owner), new(1), static value => value is int number && number > 0);
        var original = property.GetMetadata(typeof(DerivedOwner));
        await Assert.That(() => property.OverrideMetadata(typeof(DerivedOwner), property.DefaultMetadata)).Throws<ArgumentException>();
        Reject<InvalidOperationException>(() => property.OverrideMetadata(typeof(DerivedOwner), new FailingMergeMetadata()));
        Require(ReferenceEquals(property.GetMetadata(typeof(DerivedOwner)), original));
        Reject<InvalidOperationException>(() => property.OverrideMetadata(typeof(DerivedOwner), new FailingMetadata()));
        Require(ReferenceEquals(property.GetMetadata(typeof(DerivedOwner)), original));
        Reject<ArgumentException>(() => property.OverrideMetadata(typeof(DerivedOwner), new("invalid")));
        Require(ReferenceEquals(property.GetMetadata(typeof(DerivedOwner)), original));
        Reject<ArgumentException>(() => property.OverrideMetadata(typeof(DerivedOwner), new(0)));
        property.OverrideMetadata(typeof(DerivedOwner), new(DerivedDefault));
        Require(Equals(new DerivedOwner().GetValue(property), DerivedDefault));
        Reject<ArgumentException>(() => property.OverrideMetadata(typeof(DerivedOwner), new(DuplicateDefault)));
        Require(Equals(property.GetMetadata(typeof(DerivedOwner)).DefaultValue, DerivedDefault));
    }

    /// <summary>Validates the final default after a derived application hook runs.</summary>
    [Test]
    public void InvalidOnApplyDefaultCannotPublish()
    {
        var property = DependencyProperty.Register("OnApplyValidation", typeof(int), typeof(Owner), new(1));
        Reject<ArgumentException>(() => property.OverrideMetadata(typeof(DerivedOwner), new InvalidDefaultMetadata()));
        property.OverrideMetadata(typeof(DerivedOwner), new(DerivedDefault));
        Require(Equals(new DerivedOwner().GetValue(property), DerivedDefault));
    }

    /// <summary>A custom merge cannot publish an unspecified sentinel as an object-typed default.</summary>
    [Test]
    public void ObjectPropertyRejectsUnmergedSentinelDefault()
    {
        var property = DependencyProperty.Register("SentinelDefault", typeof(object), typeof(Owner), new((object?)null));
        Reject<ArgumentException>(() => property.OverrideMetadata(typeof(DerivedOwner), new SkippedMergeMetadata()));
        Require(new DerivedOwner().GetValue(property) is null);
    }

    /// <summary>Requires the requested exception from a failed application.</summary>
    /// <typeparam name="TException">The expected failure.</typeparam>
    /// <param name="action">The application action.</param>
    private static void Reject<TException>(Action action)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException("The invalid metadata operation succeeded.");
    }

    /// <summary>Checks an observable requirement.</summary>
    /// <param name="condition">Whether the requirement passed.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("A metadata lifecycle requirement failed.");
    }

    /// <summary>Defines the original owner.</summary>
    private class Owner : DependencyObject;

    /// <summary>Defines the override owner.</summary>
    private sealed class DerivedOwner : Owner;

    /// <summary>Deliberately leaves the default unspecified to exercise the final publication guard.</summary>
    private sealed class SkippedMergeMetadata : PropertyMetadata
    {
        /// <inheritdoc/>
        protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
        {
        }
    }

    /// <summary>Rejects merge after inherited callbacks and defaults were prepared.</summary>
    private sealed class FailingMergeMetadata : PropertyMetadata
    {
        /// <inheritdoc/>
        protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
        {
            base.Merge(baseMetadata, dp);
            throw new InvalidOperationException("Deliberate merge failure.");
        }
    }

    /// <summary>Rejects application through the public protected extension point.</summary>
    private sealed class FailingMetadata : PropertyMetadata
    {
        /// <inheritdoc/>
        protected override void OnApply(DependencyProperty dp, Type? targetType) => throw new InvalidOperationException("Deliberate application failure.");
    }

    /// <summary>Produces a default that must be rejected before publication.</summary>
    private sealed class InvalidDefaultMetadata : PropertyMetadata
    {
        /// <inheritdoc/>
        protected override void OnApply(DependencyProperty dp, Type? targetType) => DefaultValue = "invalid";
    }
}
