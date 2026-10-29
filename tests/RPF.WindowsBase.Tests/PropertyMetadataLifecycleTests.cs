// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks WPF validation before hooks, publication before merge and sealing after application.</summary>
public sealed class PropertyMetadataLifecycleTests
{
    /// <summary>The successful owner override value.</summary>
    private const int DerivedDefault = 2;

    /// <summary>A deliberately incompatible default.</summary>
    private const string InvalidDefault = "invalid";

    /// <summary>Unspecified defaults start null, inherit value-type defaults and differ from explicit null.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RegistrationDistinguishesUnspecifiedAndExplicitNull()
    {
        var metadata = new PropertyMetadata();
        var initialDefault = metadata.DefaultValue;
        var property = DependencyProperty.Register("GeneratedDefault", typeof(int), typeof(Owner), metadata);
        var value = new Owner().GetValue(property);
        await Assert.That(initialDefault).IsNull();
        await Assert.That(metadata.DefaultValue).IsEqualTo(0);
        await Assert.That(value).IsEqualTo(0);
        await Assert.That(static () => DependencyProperty.Register("ExplicitNull", typeof(int), typeof(Owner), new((object?)null))).Throws<ArgumentException>();
        await Assert.That(static () => _ = new PropertyMetadata(DependencyProperty.UnsetValue)).Throws<ArgumentException>();
        await Assert.That(() => metadata.DefaultValue = 1).Throws<InvalidOperationException>();
        await Assert.That(() => metadata.PropertyChangedCallback = null).Throws<InvalidOperationException>();
        await Assert.That(() => metadata.CoerceValueCallback = null).Throws<InvalidOperationException>();
        await Assert.That(() => DependencyProperty.Register("Reused", typeof(int), typeof(Owner), metadata)).Throws<InvalidOperationException>();
    }

    /// <summary>Validation errors leave a slot free, while hook failures retain the already inserted metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedMetadataRetainsPublishedSlotOnlyAfterValidationSucceeds()
    {
        var property = DependencyProperty.Register("FailurePublication", typeof(int), typeof(Owner), new(1), static value => value is int number && number > 0);
        _ = new DerivedOwner();
        var original = property.GetMetadata(typeof(DerivedOwner));
        await Assert.That(() => property.OverrideMetadata(typeof(DerivedOwner), property.DefaultMetadata)).Throws<ArgumentException>();
        await Assert.That(() => property.OverrideMetadata(typeof(DerivedOwner), new(InvalidDefault))).Throws<ArgumentException>();
        await Assert.That(() => property.OverrideMetadata(typeof(DerivedOwner), new(0))).Throws<ArgumentException>();
        await Assert.That(property.GetMetadata(typeof(DerivedOwner))).IsSameReferenceAs(original);
        var failed = new FailingMetadata();
        await Assert.That(() => property.OverrideMetadata(typeof(DerivedOwner), failed)).Throws<InvalidOperationException>();
        await Assert.That(property.GetMetadata(typeof(DerivedOwner))).IsSameReferenceAs(failed);
        await Assert.That(() => property.OverrideMetadata(typeof(DerivedOwner), new(DerivedDefault))).Throws<ArgumentException>();
        await Assert.That(property.GetMetadata(typeof(DerivedOwner)).DefaultValue).IsEqualTo(1);
    }

    /// <summary>WPF does not validate a default again after a derived OnApply hook mutates it.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnApplyDefaultMutationIsNotRevalidated()
    {
        var property = DependencyProperty.Register("OnApplyValidation", typeof(int), typeof(Owner), new(1));
        var metadata = new InvalidDefaultMetadata();
        property.OverrideMetadata(typeof(DerivedOwner), metadata);
        await Assert.That(property.GetMetadata(typeof(DerivedOwner))).IsSameReferenceAs(metadata);
        await Assert.That(metadata.DefaultValue).IsEqualTo(InvalidDefault);
        await Assert.That(() => metadata.DefaultValue = DerivedDefault).Throws<InvalidOperationException>();
    }

    /// <summary>A custom Merge may deliberately skip inheritance; WPF seals its initial null default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SkippedBaseMergeLeavesInitialNullDefault()
    {
        var property = DependencyProperty.Register("SkippedMerge", typeof(int), typeof(Owner), new(1));
        var metadata = new SkippedMergeMetadata();
        property.OverrideMetadata(typeof(DerivedOwner), metadata);
        await Assert.That(property.GetMetadata(typeof(DerivedOwner))).IsSameReferenceAs(metadata);
        await Assert.That(metadata.DefaultValue).IsNull();
        await Assert.That(() => metadata.DefaultValue = DerivedDefault).Throws<InvalidOperationException>();
    }

    /// <summary>A failed merge does not convert an inherited default into an explicitly modified default.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReusedFailedMergeInheritsTheNextTargetsDefault()
    {
        var validationCount = 0;
        var property = DependencyProperty.RegisterAttached(nameof(ReusedFailedMergeInheritsTheNextTargetsDefault), typeof(int), typeof(Owner), new(1), _ =>
        {
            validationCount++;
            return true;
        });
        _ = new OtherChild();
        property.OverrideMetadata(typeof(OtherOwner), new(DerivedDefault));
        var metadata = new FailingMergeMetadata();
        await Assert.That(() => property.OverrideMetadata(typeof(DerivedOwner), metadata)).Throws<InvalidOperationException>();
        await Assert.That(metadata.DefaultValue).IsEqualTo(1);
        metadata.Fail = false;
        validationCount = 0;
        property.OverrideMetadata(typeof(OtherChild), metadata);
        await Assert.That(metadata.DefaultValue).IsEqualTo(DerivedDefault);
        await Assert.That(validationCount).IsEqualTo(0);
        await Assert.That(property.GetMetadata(typeof(OtherChild))).IsSameReferenceAs(metadata);
    }

    /// <summary>Defines the original owner.</summary>
    private class Owner : DependencyObject;

    /// <summary>Defines the override owner.</summary>
    private sealed class DerivedOwner : Owner;

    /// <summary>Supplies another inherited default.</summary>
    private class OtherOwner : DependencyObject;

    /// <summary>Receives the metadata reused after a failed merge.</summary>
    private sealed class OtherChild : OtherOwner;

    /// <summary>Deliberately leaves the initial null default untouched.</summary>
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
        /// <summary>Gets or sets whether the merge should throw.</summary>
        public bool Fail { get; set; } = true;

        /// <inheritdoc/>
        protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
        {
            base.Merge(baseMetadata, dp);
            if (!Fail)
            {
                return;
            }

            throw new InvalidOperationException("Deliberate merge failure.");
        }
    }

    /// <summary>Rejects application through the public protected extension point.</summary>
    private sealed class FailingMetadata : PropertyMetadata
    {
        /// <inheritdoc/>
        protected override void OnApply(DependencyProperty dp, Type? targetType) => throw new InvalidOperationException("Deliberate application failure.");
    }

    /// <summary>Mutates the default during the protected application hook.</summary>
    private sealed class InvalidDefaultMetadata : PropertyMetadata
    {
        /// <inheritdoc/>
        protected override void OnApply(DependencyProperty dp, Type? targetType) => DefaultValue = InvalidDefault;
    }
}
