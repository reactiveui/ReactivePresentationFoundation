// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks the built-in validation rule API against WPF reference metadata.</summary>
public sealed class BuiltinValidationRuleMetadataParityTests
{
    /// <summary>The overrides expose nullable-oblivious signatures without nullable attributes.</summary>
    /// <param name="notify">Whether to inspect the notify-data-error rule.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task OverrideMetadataMatchesWpf(bool notify)
    {
        var type = notify ? typeof(NotifyDataErrorValidationRule) : typeof(ExceptionValidationRule);
        var method = type.GetMethod(nameof(ValidationRule.Validate), [typeof(object), typeof(CultureInfo)])!;
        var nullability = new NullabilityInfoContext();
        var parameters = method.GetParameters();

        await Assert.That(HasNullableAttributes(type.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(method.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(method.ReturnParameter.GetCustomAttributesData())).IsFalse();
        await Assert.That(nullability.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        foreach (var parameter in parameters)
        {
            await Assert.That(HasNullableAttributes(parameter.GetCustomAttributesData())).IsFalse();
            await Assert.That(nullability.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(nullability.Create(parameter).WriteState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Both rules retain their WPF defaults and return the shared successful result.</summary>
    /// <param name="notify">Whether to exercise the notify-data-error rule.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RuleDefaultsAndNullArgumentsRemainSupported(bool notify)
    {
        ValidationRule rule = notify ? new NotifyDataErrorValidationRule() : new ExceptionValidationRule();
        var result = rule.Validate(null!, null!);
        var step = rule.ValidationStep;
        var onTarget = rule.ValidatesOnTargetUpdated;

        await Assert.That(result).IsSameReferenceAs(ValidationResult.ValidResult);
        await Assert.That(step).IsEqualTo(notify ? ValidationStep.UpdatedValue : ValidationStep.RawProposedValue);
        await Assert.That(onTarget).IsEqualTo(notify);
    }

    /// <summary>Finds compiler nullable metadata directly attached to a member.</summary>
    /// <param name="attributes">The custom attributes to inspect.</param>
    /// <returns>Whether a nullable attribute is present.</returns>
    private static bool HasNullableAttributes(IEnumerable<CustomAttributeData> attributes)
    {
        foreach (var attribute in attributes)
        {
            if (attribute.AttributeType.FullName is "System.Runtime.CompilerServices.NullableAttribute" or "System.Runtime.CompilerServices.NullableContextAttribute")
            {
                return true;
            }
        }

        return false;
    }
}
