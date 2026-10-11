// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks initial data-error indexer reentry against native WPF.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityInitialDataErrorReentryTests
{
    /// <summary>The transcript representation of a null value.</summary>
    private const string NullValue = "<null>";

    /// <summary>Nested context validation publishes its error before the outer error replaces it.</summary>
    /// <param name="secondHasError">Whether the replacement source reports an error.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task InitialDataErrorIndexerContextReentryMatchesNative(bool secondHasError)
    {
        var actual = await OnTargetThread(() => Capture(secondHasError));
        var expected = new List<string>
        {
            "first.Value GetValue=<null>",
            "converter-in=first-value",
            "first[Value] begin GetValue=<null> dc=first",
            "second.Value GetValue=<null>",
            "converter-in=second-value",
            "second[Value] begin GetValue=<null> dc=second",
            $"second[Value] return={(secondHasError ? "second-error" : NullValue)} GetValue=<null>",
        };
        if (secondHasError)
        {
            expected.Add("validation-error action=Added content=second-error");
        }

        expected.AddRange(["first-set-DataContext-return", "first[Value] return=first-error GetValue=<null>", "validation-error action=Added content=first-error"]);
        if (secondHasError)
        {
            expected.Add("validation-error action=Removed content=second-error");
        }

        expected.Add("target-callback old=<null> new=second-value GetValue=second-value");
        const string State = "GetValue=second-value target=second-value dc=second errors=first-error status=Active same=True dirty=False hasError=True count=1";
        expected.Add($"after-bind {State}");
        expected.Add($"after-idle {State}");
        await Assert.That(actual).IsEqualTo(string.Join(" | ", expected));
    }

    /// <summary>Captures synchronous callbacks and immediate and settled binding state.</summary>
    /// <param name="secondHasError">Whether the replacement source reports an error.</param>
    /// <returns>The complete transcript.</returns>
    private static string Capture(bool secondHasError)
    {
        var trace = new List<string>();
        var target = new ErrorTarget(trace);
        var second = new ErrorSource("second", target, trace, secondHasError ? "second-error" : null);
        target.DataContext = new ErrorSource("first", target, trace, "first-error") { Replacement = second };
        Validation.AddErrorHandler(target, (_, args) => trace.Add($"validation-error action={args.Action} content={args.Error.ErrorContent}"));
        var expression = BindingOperations.SetBinding(target, ErrorTarget.ValueProperty, new Binding(nameof(ErrorSource.Value))
        {
            Mode = BindingMode.OneTime,
            Converter = new LoggingConverter(trace),
            ValidatesOnDataErrors = true,
            NotifyOnValidationError = true,
        });
        Observe("after-bind");
#if NATIVE_WPF
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));
#endif
        Observe("after-idle");
        return string.Join(" | ", trace);

        void Observe(string phase)
        {
            var errors = Validation.GetErrors(target);
            var contents = new List<object?>();
            foreach (var error in errors)
            {
                contents.Add(error.ErrorContent);
            }

            trace.Add($"{phase} GetValue={target.GetValue(ErrorTarget.ValueProperty) ?? NullValue} target={target.Value ?? NullValue} " +
                $"dc={((ErrorSource)target.DataContext!).Name} errors={string.Join(",", contents)} status={expression.Status} " +
                $"same={ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, ErrorTarget.ValueProperty))} " +
                $"dirty={expression.IsDirty} hasError={Validation.GetHasError(target)} count={errors.Count}");
        }
    }

    /// <summary>Runs native controls on an STA and propagates failures.</summary>
    /// <param name="action">The capture operation.</param>
    /// <returns>The captured transcript.</returns>
    private static Task<string> OnTargetThread(Func<string> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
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

    /// <summary>Replaces the context from inside its data-error indexer.</summary>
    /// <param name="name">The source name.</param>
    /// <param name="target">The binding target.</param>
    /// <param name="trace">The transcript.</param>
    /// <param name="error">The property error.</param>
    private sealed class ErrorSource(string name, ErrorTarget target, List<string> trace, string? error) : IDataErrorInfo
    {
        /// <summary>Gets the source name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets or sets the replacement context.</summary>
        public ErrorSource? Replacement { get; set; }

        /// <summary>Gets the bound source value.</summary>
        public string Value
        {
            get
            {
                trace.Add($"{Name}.Value GetValue={target.GetValue(ErrorTarget.ValueProperty) ?? NullValue}");
                return $"{Name}-value";
            }
        }

        /// <inheritdoc/>
        public string Error
        {
            get
            {
                trace.Add($"{Name}.Error GetValue={target.GetValue(ErrorTarget.ValueProperty) ?? NullValue}");
                return string.Empty;
            }
        }

        /// <inheritdoc/>
        public string this[string columnName]
        {
            get
            {
                trace.Add($"{Name}[{columnName}] begin GetValue={target.GetValue(ErrorTarget.ValueProperty) ?? NullValue} dc={((ErrorSource)target.DataContext!).Name}");
                if (Replacement is not null)
                {
                    target.DataContext = Replacement;
                    trace.Add("first-set-DataContext-return");
                }

                trace.Add($"{Name}[{columnName}] return={error ?? NullValue} GetValue={target.GetValue(ErrorTarget.ValueProperty) ?? NullValue}");
                return error ?? string.Empty;
            }
        }
    }

    /// <summary>Records target property publication.</summary>
    /// <param name="trace">The transcript.</param>
    private sealed class ErrorTarget(List<string> trace) : FrameworkElement
    {
        /// <summary>The bound target property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(string), typeof(ErrorTarget), new FrameworkPropertyMetadata(null, ValueChanged));

        /// <summary>Gets or sets the target value.</summary>
        public string? Value { get => (string?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets the transcript.</summary>
        public List<string> Trace { get; } = trace;

        /// <summary>Records the callback and effective value.</summary>
        /// <param name="sender">The target.</param>
        /// <param name="args">The property change.</param>
        private static void ValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var target = (ErrorTarget)sender;
            target.Trace.Add($"target-callback old={args.OldValue ?? NullValue} new={args.NewValue ?? NullValue} GetValue={target.GetValue(ValueProperty) ?? NullValue}");
        }
    }

    /// <summary>Records source conversion.</summary>
    /// <param name="trace">The transcript.</param>
    private sealed class LoggingConverter(List<string> trace) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            trace.Add($"converter-in={value ?? NullValue}");
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
