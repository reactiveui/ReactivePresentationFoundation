// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Reflection;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks that forward validation completes before a pending source update is cleaned.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityForwardValidationTests
{
    /// <summary>The outcome that publishes a validation error.</summary>
    private const string InvalidOutcome = "invalid";

    /// <summary>Forward rules and their error notifications observe the pending edit until validation returns.</summary>
    /// <param name="outcome">The application rule outcome.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("valid")]
    [Arguments(InvalidOutcome)]
    [Arguments("throw")]
    [Arguments("nested-update")]
    public async Task ForwardValidationRetainsDirtyUntilItReturns(string outcome)
    {
        var actual = await OnTargetThread(() => Capture(outcome));
        var errorTrace = outcome == InvalidOutcome ? " | error:dirty=True" : string.Empty;
        var finalDirty = outcome == "throw";
        await Assert.That(actual).IsEqualTo(
            $"before:dirty=True | rule:dirty=True{errorTrace} | final:dirty={finalDirty}:target=refreshed:source=refreshed:writes=0:threw={finalDirty}:error={outcome == InvalidOutcome}");
    }

    /// <summary>Captures the rule, error event and final expression states.</summary>
    /// <param name="outcome">The application rule outcome.</param>
    /// <returns>The ordered observations.</returns>
    private static string Capture(string outcome)
    {
        var trace = new List<string>();
        var source = new Source();
        var target = new TextBox();
        BindingExpression? expression = null;
        var enabled = false;
        var rule = new Rule(() =>
        {
            if (!enabled)
            {
                return ValidationResult.ValidResult;
            }

            trace.Add($"rule:dirty={ReadDirty(expression!)}");
            if (outcome == "throw")
            {
                throw new InvalidOperationException("application validation failure");
            }

            if (outcome == "nested-update")
            {
                expression!.UpdateSource();
            }

            return outcome == InvalidOutcome ? new ValidationResult(false, "rejected") : ValidationResult.ValidResult;
        });
        var binding = new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            NotifyOnValidationError = true,
        };
        binding.ValidationRules.Add(rule);
        expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
#if NATIVE_WPF
        _ = Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));
#endif
        Validation.AddErrorHandler(target, (_, _) => trace.Add($"error:dirty={ReadDirty(expression)}"));
        target.SetCurrentValue(TextBox.TextProperty, "edited");
        source.ReplaceValue("refreshed");
        enabled = true;
        trace.Add($"before:dirty={ReadDirty(expression)}");
        var threw = false;
        try
        {
            expression.UpdateTarget();
        }
        catch (InvalidOperationException exception) when (exception.Message == "application validation failure")
        {
            threw = true;
        }

        trace.Add($"final:dirty={ReadDirty(expression)}:target={target.Text}:source={source.Value}:writes={source.Writes}:threw={threw}:error={expression.HasError}");
        return string.Join(" | ", trace);
    }

    /// <summary>Reads the public RPF or internal native WPF dirty flag.</summary>
    /// <param name="expression">The observed expression.</param>
    /// <returns>Whether the expression has a pending source update.</returns>
    private static bool ReadDirty(BindingExpression expression)
    {
        for (var type = expression.GetType(); type is not null; type = type.BaseType)
        {
            var property = type.GetProperty("IsDirty", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            if (property is not null)
            {
                return (bool)property.GetValue(expression)!;
            }
        }

        throw new InvalidOperationException("BindingExpression.IsDirty was not found.");
    }

    /// <summary>Runs native binding work on an STA thread.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The observation.</param>
    /// <returns>The observation task.</returns>
    private static Task<T> OnTargetThread<T>(Func<T> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action());
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }

    /// <summary>Provides a source whose silent replacement does not trigger a transfer.</summary>
    private sealed class Source
    {
        /// <summary>The current source value.</summary>
        private string _value = "initial";

        /// <summary>Gets the number of binding source writes.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets or sets the bound value.</summary>
        public string Value
        {
            get => _value;
            set
            {
                Writes++;
                _value = value;
            }
        }

        /// <summary>Changes the source without a binding notification or setter call.</summary>
        /// <param name="value">The replacement value.</param>
        public void ReplaceValue(string value) => _value = value;
    }

    /// <summary>Invokes application validation after the target changes.</summary>
    /// <param name="validate">The application callback.</param>
    private sealed class Rule(Func<ValidationResult> validate) : ValidationRule(ValidationStep.RawProposedValue, true)
    {
        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) => validate();
    }
}
