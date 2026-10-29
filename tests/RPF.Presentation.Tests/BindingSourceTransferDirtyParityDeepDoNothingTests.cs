// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks target-updated rules during successive initial OneTime context changes.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityDeepDoNothingTests
{
    /// <summary>The depth of nested context changes.</summary>
    private const int ContextChangeDepth = 2;

    /// <summary>The trace representation of a null value.</summary>
    private const string NullValue = "<null>";

    /// <summary>A final DoNothing conversion preserves the prior target and validates null on unwind.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialOneTimeFinalDoNothingPreservesTargetAndValidatesNullDuringUnwind()
    {
        var result = await OnTargetThread(Capture);
        var expected = new[]
        {
            "convert:A",
            "rule:A:target=<null>",
            "target:<null>->A:current=A",
            "callback:A",
            "convert:B",
            "target:A->B:current=B",
            "callback:B",
            "convert:C",
            "rule:<null>:target=B",
            "returned:binding=True",
            "immediate:target=B:context=C:errors=",
            "settled:target=B:context=C:errors=",
        };
        await Assert.That(result).IsEqualTo(string.Join(" | ", expected));
    }

    /// <summary>Captures conversion, publication, validation and settled state in order.</summary>
    /// <returns>The ordered observations.</returns>
    private static string Capture()
    {
        var trace = new List<string>();
        var target = new Target(trace) { DataContext = new Source("A") };
        var changes = 0;
        target.Published = () =>
        {
            trace.Add($"callback:{target.Value}");
            if (changes >= ContextChangeDepth)
            {
                return;
            }

            changes++;
            target.DataContext = new Source(((char)('A' + changes)).ToString());
        };
        Validation.AddErrorHandler(target, (_, args) => trace.Add($"error:{args.Action}:{args.Error.ErrorContent}"));
        var binding = new Binding(nameof(Source.Value))
        {
            Mode = BindingMode.OneTime,
            NotifyOnValidationError = true,
            Converter = new Converter(trace),
        };
        binding.ValidationRules.Add(new Rule(trace, target));
        var expression = BindingOperations.SetBinding(target, Target.ValueProperty, binding);
        trace.Add($"returned:binding={ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, Target.ValueProperty))}");
        Observe("immediate");
#if NATIVE_WPF
        _ = Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));
#endif
        Observe("settled");
        return string.Join(" | ", trace);

        void Observe(string phase)
        {
            var errors = new List<object>();
            foreach (var error in Validation.GetErrors(target))
            {
                errors.Add(error.ErrorContent);
            }

            trace.Add($"{phase}:target={target.Value}:context={((Source)target.DataContext!).Value}:errors={string.Join(",", errors)}");
        }
    }

    /// <summary>Runs native WPF observations on an STA thread.</summary>
    /// <typeparam name="T">The result type.</typeparam>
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

    /// <summary>Exposes an immutable context value.</summary>
    /// <param name="value">The context value.</param>
    private sealed class Source(string value)
    {
        /// <summary>Gets the context value.</summary>
        public string Value { get; } = value;
    }

    /// <summary>Records target publication and invokes the next context change.</summary>
    /// <param name="trace">The shared trace.</param>
    private sealed class Target(List<string> trace) : FrameworkElement
    {
        /// <summary>The observed target property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(string),
            typeof(Target),
            new FrameworkPropertyMetadata(null, Changed));

        /// <summary>Gets the current target value.</summary>
        public string? Value => (string?)GetValue(ValueProperty);

        /// <summary>Gets or sets the publication callback.</summary>
        public Action? Published { get; set; }

        /// <summary>Gets the shared trace.</summary>
        private List<string> Trace { get; } = trace;

        /// <summary>Records the published value before invoking application code.</summary>
        /// <param name="dependencyObject">The target.</param>
        /// <param name="args">The property change.</param>
        private static void Changed(DependencyObject dependencyObject, DependencyPropertyChangedEventArgs args)
        {
            var target = (Target)dependencyObject;
            target.Trace.Add($"target:{args.OldValue ?? NullValue}->{args.NewValue}:current={target.Value}");
            target.Published?.Invoke();
        }
    }

    /// <summary>Records each forward conversion.</summary>
    /// <param name="trace">The shared trace.</param>
    private sealed class Converter(List<string> trace) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            trace.Add($"convert:{value}");
            return Equals(value, "C") ? Binding.DoNothing : value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Records target-updated validation without adding an error.</summary>
    /// <param name="trace">The shared trace.</param>
    /// <param name="target">The observed target.</param>
    private sealed class Rule(List<string> trace, Target target) : ValidationRule(ValidationStep.RawProposedValue, true)
    {
        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo)
        {
            trace.Add($"rule:{value ?? NullValue}:target={target.Value ?? NullValue}");
            return ValidationResult.ValidResult;
        }
    }
}
