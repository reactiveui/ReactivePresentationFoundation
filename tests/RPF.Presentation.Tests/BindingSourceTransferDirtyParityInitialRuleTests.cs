// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks initial OneTime target validation ordering against native WPF.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityInitialRuleTests
{
    /// <summary>The first source value.</summary>
    private const string First = "first";

    /// <summary>The replacement source value.</summary>
    private const string Second = "second";

    /// <summary>The first conversion trace.</summary>
    private const string ConvertFirst = "convert:first";

    /// <summary>The replacement conversion trace.</summary>
    private const string ConvertSecond = "convert:second";

    /// <summary>The first validation trace.</summary>
    private const string FirstRuleTrace = "rule:first:target=<null>";

    /// <summary>The context replacement trace.</summary>
    private const string ReplaceContextTrace = "rule-replace-context";

    /// <summary>The context mutation name.</summary>
    private const string ContextMutation = "context";

    /// <summary>Initial rules precede publication; reentrant context rules follow their nested publication.</summary>
    /// <param name="reenter">Whether the target callback replaces the context.</param>
    /// <param name="failure">The source value rejected by the rule, or an empty string.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, "")]
    [Arguments(false, "first")]
    [Arguments(false, "second")]
    [Arguments(true, "")]
    [Arguments(true, "first")]
    [Arguments(true, "second")]
    public async Task InitialTargetRulePublicationAndContextReentryMatchNative(bool reenter, string failure)
    {
        var trace = await OnTargetThread(() => Capture(reenter, failure));
        var expected = new List<string> { ConvertFirst, FirstRuleTrace };
        if (failure == First)
        {
            expected.Add("error:Added:first-error");
        }

        expected.Add("target:<null>->first:current=first");
        if (reenter)
        {
            expected.AddRange(["replace-context", ConvertSecond, "target:first->second:current=second", "rule:second:target=second"]);
            if (failure == First)
            {
                expected.Add("error:Removed:first-error");
            }
            else if (failure == Second)
            {
                expected.Add("error:Added:second-error");
            }
        }

        var value = reenter ? Second : First;
        var error = failure == value ? $"{value}-error" : string.Empty;
        var state = $"target={value}:errors={error}:same=True:dirty=False";
        expected.Add($"immediate:{state}");
        expected.Add($"settled:{state}");
        await Assert.That(trace).IsEqualTo(string.Join(" | ", expected));
    }

    /// <summary>Initial validation application callbacks retain native target publication authority.</summary>
    /// <param name="mutation">The operation performed inside the first validation rule.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("context")]
    [Arguments("current")]
    public async Task InitialRuleMutationMatchesNativePublication(string mutation)
    {
        var trace = await OnTargetThread(() => Capture(false, string.Empty, mutation));
        var expected = new List<string> { ConvertFirst, FirstRuleTrace };
        var value = mutation == ContextMutation ? Second : "manual";
        if (mutation == ContextMutation)
        {
            expected.AddRange([ReplaceContextTrace, ConvertSecond, "rule:second:target=<null>", "target:<null>->second:current=second"]);
        }
        else
        {
            expected.AddRange(["rule-set-current", "target:<null>->manual:current=manual", "target:<null>->manual:current=manual"]);
        }

        var state = $"target={value}:errors=:same=True:dirty=False";
        expected.Add($"immediate:{state}");
        expected.Add($"settled:{state}");
        await Assert.That(trace).IsEqualTo(string.Join(" | ", expected));
    }

    /// <summary>The outer rule decides which error remains after nested context validation.</summary>
    /// <param name="failure">The source rejected by the rule.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(First)]
    [Arguments(Second)]
    public async Task InitialRuleContextMutationRetainsOuterValidationResult(string failure)
    {
        var trace = await OnTargetThread(() => Capture(false, failure, ContextMutation));
        var expected = new List<string> { ConvertFirst, FirstRuleTrace, ReplaceContextTrace, ConvertSecond, "rule:second:target=<null>" };
        if (failure == First)
        {
            expected.Add("error:Added:first-error");
        }
        else
        {
            expected.Add("error:Added:second-error");
            expected.Add("error:Removed:second-error");
        }

        expected.Add("target:<null>->second:current=second");
        var error = failure == First ? "first-error" : string.Empty;
        var state = $"target=second:errors={error}:same=True:dirty=False";
        expected.Add($"immediate:{state}");
        expected.Add($"settled:{state}");
        await Assert.That(trace).IsEqualTo(string.Join(" | ", expected));
    }

    /// <summary>Captures rule arguments, actual target reads and validation event order.</summary>
    /// <param name="reenter">Whether to replace the context in the first target callback.</param>
    /// <param name="failure">The value rejected by the rule.</param>
    /// <param name="mutation">The optional operation inside the first rule.</param>
    /// <returns>The complete observable trace.</returns>
    private static string Capture(bool reenter, string failure, string mutation = "")
    {
        var trace = new List<string>();
        var second = new Source(Second);
        var target = new Target(trace) { DataContext = new Source(First) };
        var entered = false;
        target.Published = () =>
        {
            if (!reenter || entered)
            {
                return;
            }

            entered = true;
            trace.Add("replace-context");
            target.DataContext = second;
        };
        Validation.AddErrorHandler(target, (_, args) => trace.Add($"error:{args.Action}:{args.Error.ErrorContent}"));
        var binding = new Binding(nameof(Source.Value))
        {
            Mode = BindingMode.OneTime,
            Converter = new Converter(trace),
            NotifyOnValidationError = true,
        };
        binding.ValidationRules.Add(new Rule(trace, target, failure, mutation, second));
        var expression = (BindingExpression)BindingOperations.SetBinding(target, Target.ValueProperty, binding);
        void Snapshot(string phase)
        {
            var errors = new List<object?>();
            foreach (var item in Validation.GetErrors(target))
            {
                errors.Add(item.ErrorContent);
            }

            trace.Add($"{phase}:target={target.Value}:errors={string.Join(",", errors)}:" +
                $"same={ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, Target.ValueProperty))}:dirty={expression.IsDirty}");
        }

        Snapshot("immediate");
#if NATIVE_WPF
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));
#endif
        Snapshot("settled");
        return string.Join(" | ", trace);
    }

    /// <summary>Runs native WPF on an STA and portable RPF on the caller thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
    /// <param name="action">The operation.</param>
    /// <returns>The result task.</returns>
    private static Task<T> OnTargetThread<T>(Func<T> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { completion.SetResult(action()); }
            catch (Exception exception) { completion.SetException(exception); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }

    /// <summary>Exposes one context value.</summary>
    /// <param name="value">The context value.</param>
    private sealed class Source(string value)
    {
        /// <summary>Gets the bound value.</summary>
        public string Value { get; } = value;
    }

    /// <summary>Exposes a nullable target with an observable property callback.</summary>
    private sealed class Target : FrameworkElement
    {
        /// <summary>The bound dependency property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(string), typeof(Target), new FrameworkPropertyMetadata(null, Changed));

        /// <summary>Initializes a new instance of the <see cref="Target"/> class.</summary>
        /// <param name="trace">The observation trace.</param>
        public Target(List<string> trace) => Trace = trace;

        /// <summary>Gets the current bound value.</summary>
        public string? Value => (string?)GetValue(ValueProperty);

        /// <summary>Gets the observation trace.</summary>
        public List<string> Trace { get; }

        /// <summary>Gets or sets the callback invoked after logging publication.</summary>
        public Action? Published { get; set; }

        /// <summary>Records the actual published property value.</summary>
        /// <param name="sender">The target.</param>
        /// <param name="args">The property change.</param>
        private static void Changed(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var target = (Target)sender;
            target.Trace?.Add($"target:{args.OldValue ?? "<null>"}->{args.NewValue}:current={target.Value}");
            target.Published?.Invoke();
        }
    }

    /// <summary>Records forward conversion.</summary>
    /// <param name="trace">The observation trace.</param>
    private sealed class Converter(List<string> trace) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            trace.Add($"convert:{value}");
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Records the proposed value alongside the target value visible to a rule.</summary>
    /// <param name="trace">The observation trace.</param>
    /// <param name="target">The target being observed.</param>
    /// <param name="failure">The rejected value.</param>
    /// <param name="mutation">The initial rule callback operation.</param>
    /// <param name="second">The replacement context.</param>
    private sealed class Rule(List<string> trace, Target target, string failure, string mutation, Source second) : ValidationRule(ValidationStep.RawProposedValue, true)
    {
        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            trace.Add($"rule:{value}:target={target.Value ?? "<null>"}");
            if (Equals(value, First))
            {
                if (mutation == ContextMutation)
                {
                    trace.Add(ReplaceContextTrace);
                    target.DataContext = second;
                }
                else if (mutation == "current")
                {
                    trace.Add("rule-set-current");
                    target.SetCurrentValue(Target.ValueProperty, "manual");
                }
            }

            return Equals(value, failure) ? new ValidationResult(false, $"{value}-error") : ValidationResult.ValidResult;
        }
    }
}
