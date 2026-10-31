// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using PropertyMetadata = System.Windows.PropertyMetadata;

namespace RPF.WindowsBase.Tests;

/// <summary>Checks the observable SetupOverrideMetadata and ProcessOverrideMetadata boundaries from WPF.</summary>
public sealed class DependencyPropertyMetadataValidationParityOrderingTests
{
    /// <summary>The explicitly supplied default used by override scenarios.</summary>
    private const int OverrideDefault = 2;

    /// <summary>Identifies a default validation callback in the shared trace.</summary>
    private const string ValidationMarker = "validate";

    /// <summary>Registration validates supplied global and owner defaults before invoking metadata hooks.</summary>
    /// <param name="attached">Whether metadata is global.</param>
    /// <param name="readOnly">Whether registration issues an authorization key.</param>
    /// <param name="defaultKind">Whether metadata is omitted, unspecified or explicit.</param>
    /// <param name="expected">The generation, validation and metadata hook trace from WPF.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false, "omitted", "validate")]
    [Arguments(false, false, "unspecified", "validate,merge,apply")]
    [Arguments(false, false, "explicit", "validate,validate,merge,apply")]
    [Arguments(false, true, "omitted", "validate,validate,validate,validate")]
    [Arguments(false, true, "unspecified", "validate,validate,merge,apply")]
    [Arguments(false, true, "explicit", "validate,validate,merge,apply")]
    [Arguments(true, false, "omitted", "validate")]
    [Arguments(true, false, "unspecified", "validate,apply")]
    [Arguments(true, false, "explicit", "validate,apply")]
    [Arguments(true, true, "omitted", "validate,validate")]
    [Arguments(true, true, "unspecified", "validate,apply")]
    [Arguments(true, true, "explicit", "validate,apply")]
    public async Task RegistrationValidatesBeforeHooks(bool attached, bool readOnly, string defaultKind, string expected)
    {
        var trace = new List<string>();
        var metadata = defaultKind == "omitted" ? null : new ObservedMetadata(trace);
        if (defaultKind == "explicit")
        {
            metadata!.DefaultValue = OverrideDefault;
        }

        ValidateValueCallback validate = _ =>
        {
            trace.Add(ValidationMarker);
            return true;
        };
        var name = $"{nameof(RegistrationValidatesBeforeHooks)}_{attached}_{readOnly}_{defaultKind}";
        _ = (attached, readOnly) switch
        {
            (false, false) => DependencyProperty.Register(name, typeof(int), typeof(Owner), metadata, validate),
            (false, true) => DependencyProperty.RegisterReadOnly(name, typeof(int), typeof(Owner), metadata, validate).DependencyProperty,
            (true, false) => DependencyProperty.RegisterAttached(name, typeof(int), typeof(Owner), metadata, validate),
            (true, true) => DependencyProperty.RegisterAttachedReadOnly(name, typeof(int), typeof(Owner), metadata, validate).DependencyProperty,
        };
        await Assert.That(string.Join(',', trace)).IsEqualTo(expected);
        if (metadata is null)
        {
            return;
        }

        await Assert.That(metadata.Sealed).IsTrue();
    }

    /// <summary>Ordinary registration validates the owner when its metadata must be overridden.</summary>
    /// <param name="readOnly">Whether registration always requires owner metadata for its key.</param>
    /// <param name="supplied">Whether the caller supplies metadata.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RegistrationValidatesMetadataOwnerThroughOverride(bool readOnly, bool supplied)
    {
        var name = $"{nameof(RegistrationValidatesMetadataOwnerThroughOverride)}_{readOnly}_{supplied}";
        var metadata = supplied ? new PropertyMetadata(1) : null;
        var error = Capture(() =>
        {
            _ = readOnly
                ? DependencyProperty.RegisterReadOnly(name, typeof(int), typeof(string), metadata).DependencyProperty
                : DependencyProperty.Register(name, typeof(int), typeof(string), metadata);
        });
        if (readOnly || supplied)
        {
            await Assert.That(error).IsTypeOf<ArgumentException>();
            return;
        }

        await Assert.That(error).IsNull();
    }

    /// <summary>Inherited defaults are already validated; explicit defaults validate once before both hooks.</summary>
    /// <param name="explicitDefault">Whether the override supplies a value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ValidationPrecedesMergeAndApplyWithoutRevalidatingInheritedDefault(bool explicitDefault)
    {
        var trace = new List<string>();
        var property = DependencyProperty.RegisterAttached(
            $"{nameof(ValidationPrecedesMergeAndApplyWithoutRevalidatingInheritedDefault)}_{explicitDefault}",
            typeof(int),
            typeof(Owner),
            new(1),
            _ =>
            {
                trace.Add(ValidationMarker);
                return true;
            });
        trace.Clear();
        var metadata = new ObservedMetadata(trace);
        if (explicitDefault)
        {
            metadata.DefaultValue = OverrideDefault;
        }

        property.OverrideMetadata(typeof(Child), metadata);
        await Assert.That(string.Join(',', trace)).IsEqualTo(explicitDefault ? "validate,merge,apply" : "merge,apply");
        await Assert.That(metadata.Sealed).IsTrue();
        await Assert.That(metadata.MergeLookup).IsSameReferenceAs(metadata);
        await Assert.That(metadata.ApplyLookup).IsSameReferenceAs(metadata);
        await Assert.That(metadata.SealedDuringApply).IsFalse();
    }

    /// <summary>A validator runs before read-only authority and its exact exception wins over missing keys.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidatorFailurePrecedesReadOnlyAndMissingKeyChecks()
    {
        var expected = new InvalidOperationException("default validator");
        var key = DependencyProperty.RegisterReadOnly(
            nameof(ValidatorFailurePrecedesReadOnlyAndMissingKeyChecks),
            typeof(int),
            typeof(Owner),
            new(1),
            value => Equals(value, OverrideDefault) ? throw expected : true);
        var metadata = new ObservedMetadata([]) { DefaultValue = OverrideDefault };
        var plainError = Capture(() => key.DependencyProperty.OverrideMetadata(typeof(Child), metadata));
        var keyError = Capture(() => key.DependencyProperty.OverrideMetadata(typeof(Child), metadata, null!));
        await Assert.That(plainError).IsSameReferenceAs(expected);
        await Assert.That(keyError).IsSameReferenceAs(expected);
        await Assert.That(metadata.Trace.Count).IsEqualTo(0);
        await Assert.That(key.DependencyProperty.GetMetadata(typeof(Child))).IsSameReferenceAs(key.DependencyProperty.GetMetadata(typeof(Owner)));
    }

    /// <summary>Sealed metadata takes precedence over invalid owner/default/authority arguments.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SealedMetadataIsAnArgumentErrorBeforeOtherOverrideValidation()
    {
        var key = DependencyProperty.RegisterReadOnly(nameof(SealedMetadataIsAnArgumentErrorBeforeOtherOverrideValidation), typeof(int), typeof(Owner), new(1));
        var metadata = key.DependencyProperty.GetMetadata(typeof(Owner));
        var plainError = Capture(() => key.DependencyProperty.OverrideMetadata(typeof(object), metadata));
        var keyedError = Capture(() => key.DependencyProperty.OverrideMetadata(typeof(object), metadata, null!));
        await Assert.That(plainError).IsTypeOf<ArgumentException>();
        await Assert.That(keyedError).IsTypeOf<ArgumentException>();
        await Assert.That(plainError!.Message.Contains("already associated", StringComparison.Ordinal)).IsTrue();
        await Assert.That(keyedError!.Message).IsEqualTo(plainError.Message);
        await Assert.That(((ArgumentException)plainError).ParamName).IsNull();
    }

    /// <summary>Metadata type compatibility follows validation and precedes key checks, even for duplicates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DerivedMetadataTypeIsRequiredBeforeKeyOrDuplicateChecks()
    {
        var trace = new List<string>();
        var key = DependencyProperty.RegisterReadOnly(
            nameof(DerivedMetadataTypeIsRequiredBeforeKeyOrDuplicateChecks),
            typeof(int),
            typeof(Owner),
            new ObservedMetadata(trace) { DefaultValue = 1 },
            _ =>
            {
                trace.Add(ValidationMarker);
                return true;
            });
        trace.Clear();
        var error = Capture(() => key.DependencyProperty.OverrideMetadata(typeof(Child), new(OverrideDefault), null!));
        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(error!.Message).IsEqualTo("Metadata override and base metadata must be of the same type or derived type.");
        await Assert.That(string.Join(',', trace)).IsEqualTo(ValidationMarker);
        var compatible = new DerivedMetadata(trace);
        key.OverrideMetadata(typeof(Child), compatible);
        await Assert.That(key.DependencyProperty.GetMetadata(typeof(Child))).IsSameReferenceAs(compatible);
    }

    /// <summary>Validation can publish a nested override; the outer attempt then encounters the occupied slot.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidatorReentryWinsBeforeOuterMetadataPublication()
    {
        DependencyProperty? property = null;
        var nested = new PropertyMetadata();
        var count = 0;
        property = DependencyProperty.RegisterAttached(nameof(ValidatorReentryWinsBeforeOuterMetadataPublication), typeof(int), typeof(Owner), new(1), value =>
        {
            if (!Equals(value, OverrideDefault))
            {
                return true;
            }

            count++;
            property!.OverrideMetadata(typeof(Child), nested);
            return true;
        });
        var outer = new ObservedMetadata([]) { DefaultValue = OverrideDefault };
        var error = Capture(() => property.OverrideMetadata(typeof(Child), outer));
        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(count).IsEqualTo(1);
        await Assert.That(property.GetMetadata(typeof(Child))).IsSameReferenceAs(nested);
        await Assert.That(outer.Trace.Count).IsEqualTo(0);
        await Assert.That(outer.Sealed).IsFalse();
    }

    /// <summary>Both hooks see the inserted metadata and reject nested replacement of the same slot.</summary>
    /// <param name="duringMerge">Whether reentry occurs in Merge rather than OnApply.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HooksObserveOwnPublishedSlotAndRejectReplacement(bool duringMerge)
    {
        var property = DependencyProperty.RegisterAttached($"{nameof(HooksObserveOwnPublishedSlotAndRejectReplacement)}_{duringMerge}", typeof(int), typeof(Owner), new(1));
        var metadata = new ObservedMetadata([]);
        Exception? nestedError = null;
        Action reenter = () => nestedError = Capture(() => property.OverrideMetadata(typeof(Child), new()));
        metadata.MergeAction = duringMerge ? reenter : null;
        metadata.ApplyAction = duringMerge ? null : reenter;
        property.OverrideMetadata(typeof(Child), metadata);
        await Assert.That(nestedError).IsTypeOf<ArgumentException>();
        await Assert.That(metadata.MergeLookup).IsSameReferenceAs(metadata);
        await Assert.That(metadata.ApplyLookup).IsSameReferenceAs(metadata);
        await Assert.That(metadata.Sealed).IsTrue();
    }

    /// <summary>The WPF slot remains occupied if a derived metadata hook throws.</summary>
    /// <param name="duringMerge">Whether failure occurs in Merge rather than OnApply.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task HookFailureRetainsUnsealedMetadataAndOccupiedSlot(bool duringMerge)
    {
        var property = DependencyProperty.RegisterAttached($"{nameof(HookFailureRetainsUnsealedMetadataAndOccupiedSlot)}_{duringMerge}", typeof(int), typeof(Owner), new(1));
        _ = new Grandchild();
        _ = property.GetMetadata(typeof(Grandchild));
        var expected = new InvalidOperationException("metadata hook");
        var metadata = new ObservedMetadata([]);
        Action fail = () => throw expected;
        metadata.MergeAction = duringMerge ? fail : null;
        metadata.ApplyAction = duringMerge ? null : fail;
        var error = Capture(() => property.OverrideMetadata(typeof(Child), metadata));
        await Assert.That(error).IsSameReferenceAs(expected);
        await Assert.That(property.GetMetadata(typeof(Child))).IsSameReferenceAs(metadata);
        await Assert.That(property.GetMetadata(typeof(Grandchild))).IsSameReferenceAs(metadata);
        await Assert.That(metadata.Sealed).IsFalse();
        await Assert.That(() => property.OverrideMetadata(typeof(Child), new())).Throws<ArgumentException>();
    }

    /// <summary>Freezing happens before a supplied default reaches validation and before key rejection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultFreezingAndValidationPrecedeMissingKey()
    {
        var trace = new List<string>();
        var key = DependencyProperty.RegisterReadOnly(
            nameof(DefaultFreezingAndValidationPrecedeMissingKey),
            typeof(object),
            typeof(Owner),
            new((object?)null),
            value =>
            {
                trace.Add(value is Freezable { IsFrozen: true } ? "frozen" : "other");
                return true;
            });
        trace.Clear();
        var value = new DefaultFreezable();
        var error = Capture(() => key.DependencyProperty.OverrideMetadata(typeof(Child), new(value), null!));
        var frozen = value.IsFrozen;
        await Assert.That(error).IsTypeOf<ArgumentNullException>();
        await Assert.That(frozen).IsTrue();
        await Assert.That(string.Join(',', trace)).IsEqualTo("frozen");
    }

    /// <summary>A freeze callback may change the metadata, while validation retains the original argument.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FreezingReentryDoesNotReplaceTheDefaultPassedToValidation()
    {
        object? validated = null;
        var property = DependencyProperty.RegisterAttached(
            nameof(FreezingReentryDoesNotReplaceTheDefaultPassedToValidation),
            typeof(object),
            typeof(Owner),
            new((object?)null),
            value =>
            {
                validated = value;
                return true;
            });
        var value = new DefaultFreezable();
        var metadata = new PropertyMetadata(value);
        value.FreezeAction = () => metadata.DefaultValue = "changed while freezing";
        property.OverrideMetadata(typeof(Child), metadata);
        await Assert.That(validated).IsSameReferenceAs(value);
        await Assert.That(metadata.DefaultValue).IsEqualTo("changed while freezing");
    }

    /// <summary>Thread-affine and expression defaults fail before user validation and key checks.</summary>
    /// <param name="expression">Whether to reject an expression rather than an ordinary dispatcher object.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidSharedDefaultsDoNotReachValidator(bool expression)
    {
        var count = 0;
        var key = DependencyProperty.RegisterReadOnly(
            $"{nameof(InvalidSharedDefaultsDoNotReachValidator)}_{expression}",
            typeof(object),
            typeof(Owner),
            new((object?)null),
            _ =>
            {
                count++;
                return true;
            });
        count = 0;
        object value = expression ? new Expression() : new DependencyObject();
        var error = Capture(() => key.DependencyProperty.OverrideMetadata(typeof(Child), new(value), null!));
        await Assert.That(error).IsTypeOf<ArgumentException>();
        await Assert.That(count).IsEqualTo(0);
    }

    /// <summary>Captures exceptions without replacing the callback exception instance.</summary>
    /// <param name="action">The metadata operation.</param>
    /// <returns>The original failure, if any.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception error)
        {
            return error;
        }
    }

    /// <summary>Provides a registration owner.</summary>
    private class Owner : DependencyObject;

    /// <summary>Receives an override.</summary>
    private class Child : Owner;

    /// <summary>Exercises invalidation of cached inherited lookups.</summary>
    private sealed class Grandchild : Child;

    /// <summary>Exposes actual merge, application and sealing boundaries.</summary>
    /// <param name="trace">The callback trace.</param>
    private class ObservedMetadata(List<string> trace) : PropertyMetadata
    {
        /// <summary>Gets the callback trace.</summary>
        public List<string> Trace { get; } = trace;

        /// <summary>Gets whether application completed sealing.</summary>
        public bool Sealed => IsSealed;

        /// <summary>Gets whether sealing preceded OnApply.</summary>
        public bool SealedDuringApply { get; private set; }

        /// <summary>Gets the lookup from the merge hook.</summary>
        public PropertyMetadata? MergeLookup { get; private set; }

        /// <summary>Gets the lookup from the application hook.</summary>
        public PropertyMetadata? ApplyLookup { get; private set; }

        /// <summary>Gets or sets the merge callback.</summary>
        public Action? MergeAction { get; set; }

        /// <summary>Gets or sets the application callback.</summary>
        public Action? ApplyAction { get; set; }

        /// <inheritdoc/>
        protected override void Merge(PropertyMetadata baseMetadata, DependencyProperty dp)
        {
            Trace.Add("merge");
            MergeLookup = dp.GetMetadata(typeof(Child));
            base.Merge(baseMetadata, dp);
            MergeAction?.Invoke();
        }

        /// <inheritdoc/>
        protected override void OnApply(DependencyProperty dp, Type? targetType)
        {
            Trace.Add("apply");
            SealedDuringApply = IsSealed;
            ApplyLookup = dp.GetMetadata(targetType ?? typeof(Child));
            ApplyAction?.Invoke();
        }
    }

    /// <summary>Provides compatible metadata derived from the owner's custom metadata.</summary>
    /// <param name="trace">The callback trace.</param>
    private sealed class DerivedMetadata(List<string> trace) : ObservedMetadata(trace);

    /// <summary>Provides a freezable shared default without other property state.</summary>
    private sealed class DefaultFreezable : Freezable
    {
        /// <summary>Gets or sets the callback during the actual freeze operation.</summary>
        public Action? FreezeAction { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new DefaultFreezable();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (!isChecking)
            {
                FreezeAction?.Invoke();
            }

            return base.FreezeCore(isChecking);
        }
    }
}
