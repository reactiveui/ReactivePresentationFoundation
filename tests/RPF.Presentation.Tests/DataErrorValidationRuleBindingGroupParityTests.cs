// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks entity errors reported by a binding group's data-error rule.</summary>
public sealed class DataErrorValidationRuleBindingGroupParityTests
{
    /// <summary>The number of error-bearing items in the reverse-order fixture.</summary>
    private const int ErrorSourceCount = 3;

    /// <summary>The index of the final error-bearing item.</summary>
    private const int FinalSourceIndex = 2;

    /// <summary>The number of items in the empty-error fixture.</summary>
    private const int MixedSourceCount = 4;

    /// <summary>The first source's trace identity.</summary>
    private const string FirstName = "first";

    /// <summary>The first source's reported error.</summary>
    private const string FirstError = "first error";

    /// <summary>The group-level entity error.</summary>
    private const string EntityErrorMessage = "entity error";

    /// <summary>The last group item wins and earlier errors are not queried.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupReadsItemsInReverseAndStopsAtFirstError()
    {
        var trace = new List<string>();
        var first = new ErrorSource(FirstName, trace, FirstError);
        var second = new ErrorSource("second", trace, "second error");
        var last = new ErrorSource("last", trace, "last error");
        var group = new BindingGroup();
        var firstTarget = Attach(group, first);
        var secondTarget = Attach(group, second);
        var lastTarget = Attach(group, last);
        var items = group.Items;
        var count = items.Count;
        var firstItem = items[0];
        var secondItem = items[1];
        var lastItem = items[FinalSourceIndex];
        var result = new DataErrorValidationRule().Validate(group, CultureInfo.InvariantCulture);
        var calls = string.Join(",", trace);
        Clear(firstTarget, secondTarget, lastTarget);

        await Assert.That(count).IsEqualTo(ErrorSourceCount);
        await Assert.That(firstItem).IsSameReferenceAs(first);
        await Assert.That(secondItem).IsSameReferenceAs(second);
        await Assert.That(lastItem).IsSameReferenceAs(last);
        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.ErrorContent).IsEqualTo("last error");
        await Assert.That(calls).IsEqualTo("last");
    }

    /// <summary>Null, empty and non-IDataErrorInfo items do not produce an error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupIgnoresEmptyErrorsAndUnrelatedItems()
    {
        var trace = new List<string>();
        var first = new ErrorSource(FirstName, trace, string.Empty);
        var middle = new ErrorSource("middle", trace, null);
        var last = new ErrorSource("last", trace, string.Empty);
        var group = new BindingGroup();
        var firstTarget = Attach(group, first);
        var plainTarget = Attach(group, new PlainSource());
        var middleTarget = Attach(group, middle);
        var lastTarget = Attach(group, last);
        var count = group.Items.Count;
        var rule = new DataErrorValidationRule();
        var result = rule.Validate(group, CultureInfo.InvariantCulture);
        var calls = string.Join(",", trace);
        trace.Clear();
        first.EntityError = FirstError;
        var laterResult = rule.Validate(group, CultureInfo.InvariantCulture);
        var laterCalls = string.Join(",", trace);
        Clear(firstTarget, plainTarget, middleTarget, lastTarget);

        await Assert.That(count).IsEqualTo(MixedSourceCount);
        await Assert.That(result).IsSameReferenceAs(ValidationResult.ValidResult);
        await Assert.That(calls).IsEqualTo("last,middle,first");
        await Assert.That(laterResult.IsValid).IsFalse();
        await Assert.That(laterResult.ErrorContent).IsEqualTo(FirstError);
        await Assert.That(laterCalls).IsEqualTo("last,middle,first");
    }

    /// <summary>An entity Error getter failure is propagated without replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupErrorGetterExceptionPropagates()
    {
        var trace = new List<string>();
        var expected = new InvalidOperationException("entity error failure");
        var first = new ErrorSource(FirstName, trace, FirstError);
        var last = new ErrorSource("last", trace, null) { Failure = expected };
        var group = new BindingGroup();
        var firstTarget = Attach(group, first);
        var lastTarget = Attach(group, last);
        var failure = CaptureFailure(() => _ = new DataErrorValidationRule().Validate(group, CultureInfo.InvariantCulture));
        var calls = string.Join(",", trace);
        Clear(firstTarget, lastTarget);

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(calls).IsEqualTo("last");
    }

    /// <summary>The default updated-value rule publishes and subsequently clears a group error.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task GroupUpdateSourcesReportsAndRecoversEntityError()
    {
        var trace = new List<string>();
        var source = new ErrorSource("source", trace, EntityErrorMessage);
        var group = new BindingGroup();
        var rule = new DataErrorValidationRule();
        group.ValidationRules.Add(rule);
        var target = Attach(group, source);
        target.SetCurrentValue(TextBox.TextProperty, "edited");
        var step = rule.ValidationStep;
        var accepted = group.UpdateSources();
        var errors = group.ValidationErrors;
        var errorCount = errors?.Count;
        var error = errors?[0];
        var updatedValue = source.Value;
        source.EntityError = null;
        var recovered = group.UpdateSources();
        var remainingErrors = group.ValidationErrors;
        Clear(target);

        await Assert.That(step).IsEqualTo(ValidationStep.UpdatedValue);
        await Assert.That(accepted).IsFalse();
        await Assert.That(updatedValue).IsEqualTo("edited");
        await Assert.That(errorCount).IsEqualTo(1);
        await Assert.That(error!.RuleInError).IsSameReferenceAs(rule);
        await Assert.That(error.BindingInError).IsSameReferenceAs(group);
        await Assert.That(error.ErrorContent).IsEqualTo(EntityErrorMessage);
        await Assert.That(recovered).IsTrue();
        await Assert.That(remainingErrors).IsNull();
    }

    /// <summary>Ordinary binding expressions use their property error; unrelated values remain invalid.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task IndividualBindingAndInvalidInputsKeepTheirContracts()
    {
        var trace = new List<string>();
        var source = new ErrorSource("source", trace, EntityErrorMessage) { PropertyError = "property error" };
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, CreateBinding(source));
        var rule = new DataErrorValidationRule();
        var result = rule.Validate(expression, CultureInfo.InvariantCulture);
        var wrongInput = CaptureFailure(() => _ = rule.Validate(new(), CultureInfo.InvariantCulture));
        var nullInput = CaptureFailure(() => _ = rule.Validate(null!, CultureInfo.InvariantCulture));
        var calls = string.Join(",", trace);
        BindingOperations.ClearBinding(target, TextBox.TextProperty);

        await Assert.That(result.IsValid).IsFalse();
        await Assert.That(result.ErrorContent).IsEqualTo("property error");
        await Assert.That(calls).IsEqualTo("property:Value");
        await Assert.That(wrongInput).IsTypeOf<InvalidOperationException>();
        await Assert.That(nullInput).IsTypeOf<InvalidOperationException>();
    }

    /// <summary>Adds an explicitly source-updating expression to the group.</summary>
    /// <param name="group">The group receiving the expression.</param>
    /// <param name="source">The distinct source item.</param>
    /// <returns>The bound target.</returns>
    private static TextBox Attach(BindingGroup group, object source)
    {
        var target = new TextBox();
        var expression = target.SetBinding(TextBox.TextProperty, CreateBinding(source));
        group.BindingExpressions.Add(expression);
        return target;
    }

    /// <summary>Creates a source-updating binding with an explicit transfer boundary.</summary>
    /// <param name="source">The source item.</param>
    /// <returns>The new binding.</returns>
    private static Binding CreateBinding(object source) => new(nameof(ErrorSource.Value))
    {
        Source = source,
        Mode = BindingMode.TwoWay,
        UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
    };

    /// <summary>Detaches each test binding on its owning thread.</summary>
    /// <param name="targets">The bound targets.</param>
    private static void Clear(params TextBox[] targets)
    {
        foreach (var target in targets)
        {
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
        }
    }

    /// <summary>Captures a synchronous failure on the current thread.</summary>
    /// <param name="action">The action under test.</param>
    /// <returns>The exception, if one was thrown.</returns>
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

    /// <summary>An editable source that records entity and property error requests.</summary>
    /// <param name="name">The trace identity.</param>
    /// <param name="trace">The ordered callback trace.</param>
    /// <param name="error">The entity error.</param>
    private sealed class ErrorSource(string name, List<string> trace, string? error) : IDataErrorInfo
    {
        /// <summary>Gets or sets the bound value.</summary>
        public string Value { get; set; } = "initial";

        /// <inheritdoc/>
        public string Error
        {
            get
            {
                trace.Add(name);
                if (Failure is { } failure)
                {
                    throw failure;
                }

                return EntityError!;
            }
        }

        /// <summary>Gets or sets the current entity error.</summary>
        internal string? EntityError { get; set; } = error;

        /// <summary>Gets or sets a property-level error.</summary>
        internal string PropertyError { get; set; } = string.Empty;

        /// <summary>Gets or sets an optional entity-error failure.</summary>
        internal Exception? Failure { get; set; }

        /// <inheritdoc/>
        public string this[string columnName]
        {
            get
            {
                trace.Add($"property:{columnName}");
                return PropertyError;
            }
        }
    }

    /// <summary>A source that does not implement the data-error contract.</summary>
    private sealed class PlainSource
    {
        /// <summary>Gets or sets the bound value.</summary>
        public string Value { get; set; } = "initial";
    }
}
