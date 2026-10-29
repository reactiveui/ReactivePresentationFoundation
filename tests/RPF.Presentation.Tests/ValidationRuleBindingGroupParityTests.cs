// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF validation-rule forwarding and signature metadata.</summary>
public sealed class ValidationRuleBindingGroupParityTests
{
    /// <summary>The number of calls in the group-overload test.</summary>
    private const int GroupCallCount = 2;

    /// <summary>The number of public Validate overloads.</summary>
    private const int ValidateOverloadCount = 3;

    /// <summary>The edited target width.</summary>
    private const double EditedWidth = 2;

    /// <summary>The group overload always forwards its owner, even at early stages or when null.</summary>
    /// <param name="step">The validation stage.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ValidationStep.RawProposedValue)]
    [Arguments(ValidationStep.ConvertedProposedValue)]
    [Arguments(ValidationStep.UpdatedValue)]
    [Arguments(ValidationStep.CommittedValue)]
    public async Task GroupOverloadForwardsOwnerAndCulture(ValidationStep step)
    {
        var rule = new ProbeRule(step);
        var group = new BindingGroup();
        var value = new object();
        var culture = CultureInfo.GetCultureInfo("fr-FR");
        var result = rule.Validate(value, culture, group);
        var seenOwner = rule.Value;
        var seenCulture = rule.Culture;
        var nullResult = rule.Validate(value, culture, (BindingGroup)null!);
        var seenNull = rule.Value;

        await Assert.That(result).IsSameReferenceAs(rule.Result);
        await Assert.That(seenOwner).IsSameReferenceAs(group);
        await Assert.That(seenCulture).IsSameReferenceAs(culture);
        await Assert.That(nullResult).IsSameReferenceAs(rule.Result);
        await Assert.That(seenNull).IsNull();
        await Assert.That(rule.Calls).IsEqualTo(GroupCallCount);
    }

    /// <summary>The binding-expression overload forwards values early and the owner at later stages.</summary>
    /// <param name="step">The validation stage.</param>
    /// <param name="expectOwner">Whether the owner replaces the proposed value.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(ValidationStep.RawProposedValue, false)]
    [Arguments(ValidationStep.ConvertedProposedValue, false)]
    [Arguments(ValidationStep.UpdatedValue, true)]
    [Arguments(ValidationStep.CommittedValue, true)]
    public async Task ExpressionOverloadSelectsValueByStage(ValidationStep step, bool expectOwner)
    {
        var target = new Border();
        var source = new Border();
        var expression = target.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(FrameworkElement.Width)) { Source = source });
        var rule = new ProbeRule(step);
        var value = new object();
        var culture = CultureInfo.GetCultureInfo("de-DE");
        var result = rule.Validate(value, culture, expression);
        var seen = rule.Value;
        var seenCulture = rule.Culture;
        BindingOperations.ClearBinding(target, FrameworkElement.WidthProperty);

        await Assert.That(result).IsSameReferenceAs(rule.Result);
        await Assert.That(seen).IsSameReferenceAs(expectOwner ? expression : value);
        await Assert.That(seenCulture).IsSameReferenceAs(culture);
        await Assert.That(rule.Calls).IsEqualTo(1);
    }

    /// <summary>The overload forwards exceptions from the application's two-argument implementation.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupOverloadPropagatesOriginalException()
    {
        var rule = new ProbeRule(ValidationStep.RawProposedValue);
        var expected = new InvalidOperationException("Validation failed.");
        rule.Failure = expected;
        var group = new BindingGroup();
        var failure = CaptureFailure(() => _ = rule.Validate(new(), CultureInfo.InvariantCulture, group));

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(rule.Value).IsSameReferenceAs(group);
        await Assert.That(rule.Calls).IsEqualTo(1);
    }

    /// <summary>A real raw-stage group validation calls the two-argument rule with the group.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupValidationInvokesForwardedRawRule()
    {
        var group = new BindingGroup();
        var rule = new ProbeRule(ValidationStep.RawProposedValue);
        group.ValidationRules.Add(rule);
        var source = new Border { Width = 1 };
        var owner = new Grid { BindingGroup = group, DataContext = source };
        var target = new Border();
        _ = owner.Children.Add(target);
        var expression = target.SetBinding(FrameworkElement.WidthProperty, new Binding(nameof(FrameworkElement.Width)) { Mode = BindingMode.TwoWay });
        target.SetCurrentValue(FrameworkElement.WidthProperty, EditedWidth);
        var member = expression.BindingGroup;
        var accepted = group.ValidateWithoutUpdate();
        var seen = rule.Value;
        var calls = rule.Calls;
        BindingOperations.ClearBinding(target, FrameworkElement.WidthProperty);

        await Assert.That(member).IsSameReferenceAs(group);
        await Assert.That(accepted).IsFalse();
        await Assert.That(seen).IsSameReferenceAs(group);
        await Assert.That(calls).IsEqualTo(1);
        await Assert.That(source.Width).IsEqualTo(1D);
    }

    /// <summary>All Validate signatures have WPF's nullable-oblivious method metadata.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValidateSignaturesHaveNoNullableAttributes()
    {
        var type = typeof(ValidationRule);
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);
        var count = 0;
        await Assert.That(HasNullableAttributes(type.GetCustomAttributesData())).IsFalse();
        foreach (var method in methods)
        {
            if (method.Name != nameof(ValidationRule.Validate))
            {
                continue;
            }

            count++;
            await CheckMethod(method);
        }

        await Assert.That(count).IsEqualTo(ValidateOverloadCount);
    }

    /// <summary>Checks nullable metadata on a Validate declaration and its parameters.</summary>
    /// <param name="method">The method to inspect.</param>
    /// <returns>The asynchronous assertions.</returns>
    private static async Task CheckMethod(MethodInfo method)
    {
        var context = new NullabilityInfoContext();
        await Assert.That(HasNullableAttributes(method.GetCustomAttributesData())).IsFalse();
        await Assert.That(HasNullableAttributes(method.ReturnParameter.GetCustomAttributesData())).IsFalse();
        await Assert.That(context.Create(method.ReturnParameter).ReadState).IsEqualTo(NullabilityState.Unknown);
        foreach (var parameter in method.GetParameters())
        {
            await Assert.That(HasNullableAttributes(parameter.GetCustomAttributesData())).IsFalse();
            await Assert.That(context.Create(parameter).ReadState).IsEqualTo(NullabilityState.Unknown);
            await Assert.That(context.Create(parameter).WriteState).IsEqualTo(NullabilityState.Unknown);
        }
    }

    /// <summary>Checks for compiler nullable metadata directly applied to an entity.</summary>
    /// <param name="attributes">The direct custom attributes.</param>
    /// <returns>Whether nullable metadata exists.</returns>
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

    /// <summary>Captures an exception from the application rule.</summary>
    /// <param name="action">The synchronous call.</param>
    /// <returns>The failure, if any.</returns>
    private static Exception? CaptureFailure(Action action)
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

    /// <summary>Records the two-argument rule invocation and returns a unique result.</summary>
    /// <param name="step">The step to configure.</param>
    private sealed class ProbeRule(ValidationStep step) : ValidationRule(step, false)
    {
        /// <summary>Gets the captured value.</summary>
        internal object? Value { get; private set; }

        /// <summary>Gets the captured culture.</summary>
        internal CultureInfo? Culture { get; private set; }

        /// <summary>Gets the number of invocations.</summary>
        internal int Calls { get; private set; }

        /// <summary>Gets the unique invalid result.</summary>
        internal ValidationResult Result { get; } = new(false, "Rejected.");

        /// <summary>Gets or sets the failure thrown after recording a call.</summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            Value = value;
            Culture = cultureInfo;
            Calls++;
            if (Failure is { } failure)
            {
                throw failure;
            }

            return Result;
        }
    }
}
