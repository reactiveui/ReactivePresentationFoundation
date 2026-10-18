// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Media;

namespace RPF.Presentation.Tests;

/// <summary>Exercises complete number substitution value, attached property and metadata contracts.</summary>
[NotInParallel]
public sealed class NumberSubstitutionTests
{
    /// <summary>The last declared culture source integer in the canonical enum.</summary>
    private const int LastCultureSourceValue = 2;

    /// <summary>The first integer beyond the canonical culture source range.</summary>
    private const int FirstUndefinedCultureSourceValue = 3;

    /// <summary>The last declared substitution method integer in the canonical enum.</summary>
    private const int LastSubstitutionMethodValue = 4;

    /// <summary>The first integer beyond the canonical substitution method range.</summary>
    private const int FirstUndefinedSubstitutionMethodValue = 5;

    /// <summary>A specific culture used for value equality and override checks.</summary>
    private const string FrenchCultureName = "fr-FR";

    /// <summary>Defaults are distinct from invalid explicit enum values, which construction preserves.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConstructorsPreserveDefaultsAndExplicitValues()
    {
        var defaults = new NumberSubstitution();
        await Assert.That(defaults.CultureSource == NumberCultureSource.Text && defaults.CultureOverride is null && defaults.Substitution == NumberSubstitutionMethod.AsCulture).IsTrue();
        var culture = new CultureInfo("ar-SA");
        foreach (var value in new[]
        {
            int.MinValue, -1, 0, 1, LastCultureSourceValue, FirstUndefinedCultureSourceValue,
            LastSubstitutionMethodValue, FirstUndefinedSubstitutionMethodValue, int.MaxValue,
        })
        {
            var item = new NumberSubstitution((NumberCultureSource)value, culture, (NumberSubstitutionMethod)value);
            await Assert.That((int)item.CultureSource == value && (int)item.Substitution == value && ReferenceEquals(item.CultureOverride, culture)).IsTrue();
        }

        var nullable = new NumberSubstitution(NumberCultureSource.Override, null, NumberSubstitutionMethod.Context);
        await Assert.That(nullable.CultureOverride is null).IsTrue();
    }

    /// <summary>CLR enum setters accept every declared value and reject undefined values without changing state.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ClrSettersValidateEnumRangesAndPreserveState()
    {
        var item = new NumberSubstitution();
        foreach (var source in Enum.GetValues<NumberCultureSource>())
        {
            item.CultureSource = source;
            await Assert.That(item.CultureSource).IsEqualTo(source);
        }

        foreach (var method in Enum.GetValues<NumberSubstitutionMethod>())
        {
            item.Substitution = method;
            await Assert.That(item.Substitution).IsEqualTo(method);
        }

        foreach (var invalid in new[] { int.MinValue, -1, FirstUndefinedSubstitutionMethodValue, int.MaxValue })
        {
            var sourceError = Capture(() => item.CultureSource = (NumberCultureSource)invalid);
            var methodError = Capture(() => item.Substitution = (NumberSubstitutionMethod)invalid);
            await Assert.That(sourceError is InvalidEnumArgumentException { ParamName: "CultureSource" }).IsTrue();
            await Assert.That(methodError is InvalidEnumArgumentException { ParamName: "Substitution" }).IsTrue();
            await Assert.That(item.CultureSource == NumberCultureSource.Override && item.Substitution == NumberSubstitutionMethod.Traditional).IsTrue();
        }

        await Assert.That(Capture(() => item.CultureSource = (NumberCultureSource)FirstUndefinedCultureSourceValue) is InvalidEnumArgumentException).IsTrue();
    }

    /// <summary>Culture checks reject neutral and invariant values through all three entry points.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CultureValidationIsSharedAndFailedWritesPreserveState()
    {
        var culture = new CultureInfo(FrenchCultureName);
        var item = new NumberSubstitution { CultureOverride = culture };
        var target = new DependencyObject();
        NumberSubstitution.SetCultureOverride(target, culture);
        foreach (var invalid in new[] { new CultureInfo("fr"), CultureInfo.InvariantCulture, (CultureInfo)CultureInfo.InvariantCulture.Clone() })
        {
            var construction = Capture(() => _ = new NumberSubstitution((NumberCultureSource)(-1), invalid, (NumberSubstitutionMethod)(-1)));
            var setter = Capture(() => item.CultureOverride = invalid);
            await Assert.That(construction is ArgumentException { ParamName: null } && setter is ArgumentException { ParamName: null }).IsTrue();
            await Assert.That(setter!.Message).IsEqualTo("The CultureInfo object used for number substitution must be a specific culture, not a neutral culture or InvariantCulture.");
            await Assert.That(Capture(() => NumberSubstitution.SetCultureOverride(target, invalid)) is ArgumentException).IsTrue();
            await Assert.That(ReferenceEquals(item.CultureOverride, culture) && ReferenceEquals(NumberSubstitution.GetCultureOverride(target), culture)).IsTrue();
            await Assert.That(NumberSubstitution.CultureOverrideProperty.IsValidValue(invalid)).IsFalse();
            foreach (var source in Enum.GetValues<NumberCultureSource>())
            {
                await Assert.That(Capture(() => _ = new NumberSubstitution(source, invalid, NumberSubstitutionMethod.AsCulture)) is ArgumentException).IsTrue();
            }
        }

        item.CultureOverride = null;
        NumberSubstitution.SetCultureOverride(target, null);
        await Assert.That(item.CultureOverride is null && NumberSubstitution.GetCultureOverride(target) is null).IsTrue();
        await Assert.That(NumberSubstitution.CultureOverrideProperty.IsValidValue(culture) && NumberSubstitution.CultureOverrideProperty.IsValidValue(null)).IsTrue();
    }

    /// <summary>Attached enum storage deliberately permits undefined values and retains the canonical registration metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage(
        "Maintainability",
        "SST1442",
        Justification = "Keeps the attached enum round-trip and complete canonical registration metadata contract together in one test.")]
    public async Task AttachedPropertiesRoundTripWithoutEnumValidation()
    {
        var target = new DependencyObject();
        await Assert.That(NumberSubstitution.GetCultureSource(target) == NumberCultureSource.Text &&
            NumberSubstitution.GetSubstitution(target) == NumberSubstitutionMethod.AsCulture && NumberSubstitution.GetCultureOverride(target) is null).IsTrue();
        foreach (var value in new[]
        {
            int.MinValue, -1, 0, 1, LastCultureSourceValue, FirstUndefinedCultureSourceValue,
            LastSubstitutionMethodValue, FirstUndefinedSubstitutionMethodValue, int.MaxValue,
        })
        {
            NumberSubstitution.SetCultureSource(target, (NumberCultureSource)value);
            NumberSubstitution.SetSubstitution(target, (NumberSubstitutionMethod)value);
            await Assert.That((int)NumberSubstitution.GetCultureSource(target) == value && (int)NumberSubstitution.GetSubstitution(target) == value).IsTrue();
        }

        target.ClearValue(NumberSubstitution.CultureSourceProperty);
        target.ClearValue(NumberSubstitution.SubstitutionProperty);
        await Assert.That(NumberSubstitution.GetCultureSource(target) == NumberCultureSource.Text && NumberSubstitution.GetSubstitution(target) == NumberSubstitutionMethod.AsCulture).IsTrue();
        await Assert.That(NumberSubstitution.CultureSourceProperty.ValidateValueCallback is null &&
            NumberSubstitution.SubstitutionProperty.ValidateValueCallback is null && NumberSubstitution.CultureOverrideProperty.ValidateValueCallback is not null).IsTrue();
        foreach (var property in new[] { NumberSubstitution.CultureSourceProperty, NumberSubstitution.CultureOverrideProperty, NumberSubstitution.SubstitutionProperty })
        {
            await Assert.That(property.OwnerType == typeof(NumberSubstitution) && !property.ReadOnly).IsTrue();
            await Assert.That(property.GetMetadata(typeof(DependencyObject)).PropertyChangedCallback is null).IsTrue();
        }

        await Assert.That(NumberSubstitution.CultureSourceProperty.Name == "CultureSource" && NumberSubstitution.CultureSourceProperty.PropertyType == typeof(NumberCultureSource)).IsTrue();
        await Assert.That(NumberSubstitution.SubstitutionProperty.Name == "Substitution" && NumberSubstitution.SubstitutionProperty.PropertyType == typeof(NumberSubstitutionMethod)).IsTrue();
        await Assert.That(NumberSubstitution.CultureOverrideProperty.Name == "CultureOverride" && NumberSubstitution.CultureOverrideProperty.PropertyType == typeof(CultureInfo)).IsTrue();
    }

    /// <summary>Every attached accessor rejects a null target with the canonical parameter name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AttachedAccessorsRejectNullTargetsFirst()
    {
        Action[] calls =
        [
            static () => NumberSubstitution.SetCultureSource(null, (NumberCultureSource)(-1)),
            static () => _ = NumberSubstitution.GetCultureSource(null),
            static () => NumberSubstitution.SetCultureOverride(null, CultureInfo.InvariantCulture),
            static () => _ = NumberSubstitution.GetCultureOverride(null),
            static () => NumberSubstitution.SetSubstitution(null, (NumberSubstitutionMethod)(-1)),
            static () => _ = NumberSubstitution.GetSubstitution(null),
        ];
        foreach (var call in calls)
        {
            await Assert.That(Capture(call) is ArgumentNullException { ParamName: "target" }).IsTrue();
        }
    }

    /// <summary>Equality compares all fields, supports derived instances, and uses CultureInfo value equality.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [SuppressMessage(
        "Maintainability",
        "CA1508",
        Justification = "Explicitly verifies that the canonical Equals override rejects null, alongside its other value equality cases.")]
    public async Task EqualityCoversAllFieldsAndSubclasses()
    {
        var empty = new NumberSubstitution();
        var french = new NumberSubstitution(NumberCultureSource.Override, new CultureInfo(FrenchCultureName), NumberSubstitutionMethod.Context);
        var same = new NumberSubstitution(NumberCultureSource.Override, new CultureInfo(FrenchCultureName), NumberSubstitutionMethod.Context);
        await Assert.That(empty.Equals(new NumberSubstitution()) && empty.Equals(new DerivedSubstitution()) && french.Equals(same) && same.Equals(french)).IsTrue();
        await Assert.That(!empty.Equals(null) && !empty.Equals(new())).IsTrue();
        await Assert.That(!empty!.Equals(new NumberSubstitution(NumberCultureSource.User, null, NumberSubstitutionMethod.AsCulture))).IsTrue();
        await Assert.That(!empty.Equals(new NumberSubstitution(NumberCultureSource.Text, null, NumberSubstitutionMethod.Context))).IsTrue();
        var withCulture = new NumberSubstitution(NumberCultureSource.Text, new CultureInfo(FrenchCultureName), NumberSubstitutionMethod.AsCulture);
        await Assert.That(!empty.Equals(withCulture) && !withCulture.Equals(empty)).IsTrue();
        await Assert.That(!french.Equals(new NumberSubstitution(NumberCultureSource.Override, new CultureInfo("en-US"), NumberSubstitutionMethod.Context))).IsTrue();
        await Assert.That(french.GetHashCode()).IsEqualTo(same.GetHashCode());
        same.Substitution = NumberSubstitutionMethod.Traditional;
        await Assert.That(french.Equals(same)).IsFalse();
    }

    /// <summary>Hashing preserves the canonical unsigned reduction and unchecked overflow.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task HashMatchesCanonicalArithmeticIncludingOverflow()
    {
        const long fieldMultiplier = 101L;
        const long finalMultiplier = 314_159_269L;
        const int finalModulus = 1_000_000_007;
        foreach (var source in new[] { int.MinValue, -1, 0, 1, LastCultureSourceValue, int.MaxValue })
        {
            foreach (var method in new[] { int.MinValue, -1, 0, 1, LastSubstitutionMethodValue, int.MaxValue })
            {
                foreach (var cultureHash in new int?[] { null, int.MinValue, -1, 0, 1, int.MaxValue })
                {
                    CultureInfo? culture = cultureHash.HasValue ? new FixedHashCulture(cultureHash.Value) : null;
                    var item = new NumberSubstitution((NumberCultureSource)source, culture, (NumberSubstitutionMethod)method);
                    var accumulated = ((fieldMultiplier * source) + method) & uint.MaxValue;
                    if (cultureHash.HasValue)
                    {
                        accumulated = ((fieldMultiplier * accumulated) + cultureHash.Value) & uint.MaxValue;
                    }

                    var expected = (int)(((finalMultiplier * accumulated) & uint.MaxValue) % finalModulus);
                    await Assert.That(item.GetHashCode()).IsEqualTo(expected);
                }
            }
        }
    }

    /// <summary>The public metadata uses oblivious references and the exact converter and browsability attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PublicMetadataPreservesCanonicalAttributesAndNullability()
    {
        var type = typeof(NumberSubstitution);
        var context = new NullabilityInfoContext();
        await Assert.That(!type.IsSealed && !type.IsAbstract && type.BaseType == typeof(object)).IsTrue();
        var cultureProperty = type.GetProperty(nameof(NumberSubstitution.CultureOverride))!;
        await Assert.That(context.Create(cultureProperty).ReadState == NullabilityState.Unknown && context.Create(cultureProperty).WriteState == NullabilityState.Unknown).IsTrue();
        await Assert.That(cultureProperty.GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName).IsEqualTo(typeof(CultureInfoIetfLanguageTagConverter).AssemblyQualifiedName);
        foreach (var name in new[] { "GetCultureSource", "GetCultureOverride", "GetSubstitution" })
        {
            var method = type.GetMethod(name)!;
            await Assert.That(method.GetCustomAttribute<AttachedPropertyBrowsableForTypeAttribute>()!.TargetType).IsEqualTo(typeof(DependencyObject));
            await Assert.That(method.GetParameters()[0].Name == "target" && context.Create(method.GetParameters()[0]).ReadState == NullabilityState.Unknown).IsTrue();
        }

        await Assert.That(type.GetMethod("GetCultureOverride")!.GetCustomAttribute<TypeConverterAttribute>()!.ConverterTypeName)
            .IsEqualTo(typeof(CultureInfoIetfLanguageTagConverter).AssemblyQualifiedName);
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
        {
            await Assert.That(field.IsInitOnly && context.Create(field).ReadState == NullabilityState.Unknown).IsTrue();
        }
    }

    /// <summary>Captures exceptions for precise type and parameter assertions.</summary>
    /// <param name="action">The operation to inspect.</param>
    /// <returns>The exception or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Exercises the public derivation contract.</summary>
    private sealed class DerivedSubstitution : NumberSubstitution;

    /// <summary>Supplies deterministic extreme culture hashes without depending on process hash randomization.</summary>
    /// <param name="hash">The desired culture hash.</param>
    private sealed class FixedHashCulture(int hash) : CultureInfo("en-US")
    {
        /// <inheritdoc/>
        public override int GetHashCode() => hash;
    }
}
