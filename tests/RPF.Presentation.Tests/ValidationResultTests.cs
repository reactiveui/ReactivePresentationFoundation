// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;

namespace RPF.Presentation.Tests;

/// <summary>Checks canonical validation-result identity, hashing, null handling and subclass behavior.</summary>
public sealed class ValidationResultTests
{
    /// <summary>Construction preserves every combination of validity and nullable payload without coercion.</summary>
    [Test]
    public void ConstructorRetainsValidityAndOriginalPayload()
    {
        object payload = new();
        var valid = new ValidationResult(true, payload);
        var invalid = new ValidationResult(false, payload);
        var validNull = new ValidationResult(true, null!);
        var invalidNull = new ValidationResult(false, null!);
        Require(valid.IsValid && !invalid.IsValid, "Constructor must retain validity.");
        Require(ReferenceEquals(valid.ErrorContent, payload), "Valid results may retain error content.");
        Require(ReferenceEquals(invalid.ErrorContent, payload), "Payload must be retained by identity.");
        Require(validNull.IsValid && validNull.ErrorContent is null, "Valid null payload changed.");
        Require(!invalidNull.IsValid && invalidNull.ErrorContent is null, "Invalid null payload changed.");
    }

    /// <summary>The successful result is a stable shared instance, but ordinary construction remains independent.</summary>
    [Test]
    public void ValidResultIsStableAndEqualsConstructedSuccess()
    {
        var singleton = ValidationResult.ValidResult;
        var constructed = new ValidationResult(true, null!);
        Require(ReferenceEquals(singleton, ValidationResult.ValidResult), "Successful result must be shared.");
        Require(singleton.IsValid && singleton.ErrorContent is null, "Successful result contents changed.");
        Require(!ReferenceEquals(singleton, constructed), "Construction must not return the singleton.");
        CheckPair(singleton, constructed, true);
        CheckPair(constructed, singleton, true);
        Require(singleton.GetHashCode() == (int.MinValue ^ 1), "Successful result hash changed.");
    }

    /// <summary>All null operator combinations follow object equality, including either operand position.</summary>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Maintainability",
        "CA1508:Avoid dead conditional code",
        Justification = "Intentional runtime contract probes exercise canonical null equality and operator dispatch on both operand positions.")]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Style",
        "SST1149",
        Justification = "Null checks intentionally invoke the overloaded equality and inequality operators.")]
    public void OperatorsHandleNullOnEitherSide()
    {
        var result = new ValidationResult(false, null!);
        ValidationResult absent = null!;
        var nullValuesDiffer = absent != null;
        var resultEqualsAbsent = result == absent;
        var absentEqualsResult = absent == result;
        Require(absent == null && !nullValuesDiffer, "Two null values must compare equal.");
        Require(!resultEqualsAbsent && result != absent, "Non-null left operand must differ from null.");
        Require(!absentEqualsResult && absent != result, "Null left operand must differ from non-null.");
        Require(!result.Equals(null), "Instance equality with null must be false.");
        Require(!result!.Equals(false), "An unrelated object must not compare equal.");
    }

    /// <summary>Both equality components distinguish results, while repeated instance comparison always succeeds.</summary>
    [Test]
    public void EqualityUsesValidityAndPayloadIdentity()
    {
        object payload = new();
        var result = new ValidationResult(false, payload);
        CheckPair(result, result, true);
        CheckPair(result, new(false, payload), true);
        CheckPair(result, new(true, payload), false);
        CheckPair(result, new(false, new object()), false);
        CheckPair(result, new(false, null!), false);
        CheckPair(new(false, null!), new(false, null!), true);
        CheckPair(new(false, null!), new(true, null!), false);
    }

    /// <summary>Equal values in distinct reference objects do not make validation results equal.</summary>
    [Test]
    public void ValueEqualPayloadsRemainDistinct()
    {
        object first = new EqualPayload();
        object second = new EqualPayload();
        Require(first.Equals(second), "Fixture must supply value-equal payloads.");
        var left = new ValidationResult(false, first);
        var right = new ValidationResult(false, second);
        CheckPair(left, right, false);
        CheckPair(right, left, false);
        Require(left.GetHashCode() == right.GetHashCode(), "Distinct payloads may still share a hash.");
        const int TextLength = 3;
        object firstText = new string('x', TextLength);
        object secondText = new string('x', TextLength);
        Require(firstText.Equals(secondText) && !ReferenceEquals(firstText, secondText), "String fixtures must be equal and distinct.");
        CheckPair(new(true, firstText), new(true, secondText), false);
    }

    /// <summary>Boxed values, including NaN, are compared by box identity rather than numeric equality.</summary>
    [Test]
    [System.Diagnostics.CodeAnalysis.SuppressMessage(
        "Maintainability",
        "CA1508:Avoid dead conditional code",
        Justification = "Intentional runtime contract probe verifies boxed NaN value equality before testing validation-result payload identity.")]
    public void BoxedValuesAndNaNUseReferenceIdentity()
    {
        object number = 42;
        object otherNumber = 42;
        CheckPair(new(false, number), new(false, number), true);
        CheckPair(new(false, number), new(false, otherNumber), false);
        object nan = double.NaN;
        object otherNan = double.NaN;
        Require(nan.Equals(otherNan), "Boxed NaN fixture must be value-equal.");
        CheckPair(new(true, nan), new(true, nan), true);
        CheckPair(new(true, nan), new(true, otherNan), false);
    }

    /// <summary>Result equality never invokes error-content value equality.</summary>
    [Test]
    public void PayloadEqualsIsNeverInvoked()
    {
        var payload = new ThrowingPayload();
        var left = new ValidationResult(false, payload);
        CheckPair(left, new(false, payload), true);
        CheckPair(left, new(false, new ThrowingPayload()), false);
        CheckPair(left, new(true, payload), false);
        Require(ReferenceEquals(left.ErrorContent, payload), "Payload retrieval must not invoke equality.");
    }

    /// <summary>Hashing uses the exact XOR calculation and canonical null sentinel.</summary>
    [Test]
    public void HashCombinesValidityWithPayloadHash()
    {
        var payload = new EqualPayload();
        Require(new ValidationResult(false, null!).GetHashCode() == int.MinValue, "Invalid null hash must use int.MinValue.");
        Require(new ValidationResult(true, null!).GetHashCode() == (int.MinValue ^ 1), "Valid null hash must include the true hash.");
        Require(new ValidationResult(false, payload).GetHashCode() == 0x12345678, "False validity must preserve the payload hash.");
        Require(new ValidationResult(true, payload).GetHashCode() == 0x12345679, "True validity must XOR the payload hash with one.");
        Require(new ValidationResult(false, int.MinValue).GetHashCode() == int.MinValue, "Null sentinel and boxed sentinel may collide.");
    }

    /// <summary>Exceptions from a payload hash propagate unchanged.</summary>
    [Test]
    public void HashPropagatesPayloadException()
    {
        var result = new ValidationResult(true, new ThrowingPayload());
        try
        {
            _ = result.GetHashCode();
        }
        catch (NotSupportedException)
        {
            return;
        }

        throw new InvalidOperationException("Payload hash exception was swallowed.");
    }

    /// <summary>Derived results participate in base equality without an exact-runtime-type restriction.</summary>
    [Test]
    public void SubclassWithInheritedEqualityMatchesBaseResult()
    {
        ValidationResult derived = new InheritedResult();
        var baseline = new ValidationResult(true, null!);
        CheckPair(baseline, derived, true);
        CheckPair(derived, baseline, true);
        Require(baseline.GetHashCode() == derived.GetHashCode(), "Inherited equality must preserve the hash.");
    }

    /// <summary>Operators dispatch virtual equality but object equality shortcuts an identical instance.</summary>
    [Test]
    public void OperatorsHonorSubclassOverrideAndIdentityShortcut()
    {
        ValidationResult derived = new UnequalResult();
        var baseline = new ValidationResult(true, null!);
        Require(!derived.Equals(derived), "Fixture override must reject direct self comparison.");
        var derivedEqualsBaseline = derived == baseline;
        var baselineDiffersFromDerived = baseline != derived;
        Require(!derivedEqualsBaseline && derived != baseline, "Left derived operand must dispatch its override.");
        Require(baseline == derived && !baselineDiffersFromDerived, "Left base operand must accept matching derived state.");
        ValidationResult alias = derived;
        var derivedDiffersFromAlias = derived != alias;
        Require(derived == alias && !derivedDiffersFromAlias, "Operators must retain object equality's identity shortcut.");
    }

    /// <summary>Checks all equality surfaces for one ordered pair.</summary>
    /// <param name="firstResult">The first result.</param>
    /// <param name="secondResult">The second result.</param>
    /// <param name="expected">The expected equality.</param>
    private static void CheckPair(ValidationResult firstResult, ValidationResult secondResult, bool expected)
    {
        Require(firstResult.Equals(secondResult) == expected, "Instance equality differs.");
        Require((firstResult == secondResult) == expected, "Equality operator differs.");
        Require((firstResult != secondResult) != expected, "Inequality operator differs.");
    }

    /// <summary>Requires an independently specified observable result.</summary>
    /// <param name="condition">The condition to require.</param>
    /// <param name="message">The failure explanation.</param>
    private static void Require(bool condition, string message)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    /// <summary>Supplies distinct value-equal objects with a fixed hash.</summary>
    private sealed class EqualPayload
    {
        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is EqualPayload;

        /// <inheritdoc/>
        public override int GetHashCode() => 0x12345678;
    }

    /// <summary>Detects accidental payload equality and hash exception suppression.</summary>
    private sealed class ThrowingPayload
    {
        /// <inheritdoc/>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1485", Justification = "Test fixture detects forbidden payload equality calls.")]
        public override bool Equals(object? obj) => throw new NotSupportedException("Payload equality must not run.");

        /// <inheritdoc/>
        [System.Diagnostics.CodeAnalysis.SuppressMessage("Reliability", "SST1485", Justification = "Test fixture verifies canonical propagation of payload hash exceptions.")]
        public override int GetHashCode() => throw new NotSupportedException("Payload hash failed.");
    }

    /// <summary>Exercises the genuine public subclassing surface.</summary>
    private sealed class InheritedResult : ValidationResult
    {
        /// <summary>Initializes a new instance of the <see cref="InheritedResult"/> class.</summary>
        internal InheritedResult()
            : base(true, null!)
        {
        }
    }

    /// <summary>Distinguishes virtual dispatch from the static identity shortcut.</summary>
    private sealed class UnequalResult : ValidationResult
    {
        /// <summary>Initializes a new instance of the <see cref="UnequalResult"/> class.</summary>
        internal UnequalResult()
            : base(true, null!)
        {
        }

        /// <inheritdoc/>
        public override bool Equals(object? obj) => false;

        /// <inheritdoc/>
        public override int GetHashCode() => 1;
    }
}
