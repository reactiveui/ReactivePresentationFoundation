// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks initial data-error publication and callback reentry against native WPF.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityInitialDataErrorTests
{
    /// <summary>The transcript representation of a null value.</summary>
    private const string NullValue = "<null>";

    /// <summary>Initial errors precede the target callback; nested transfers retire them after their callback.</summary>
    /// <param name="replaceContext">Whether the target callback replaces the source.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitialOneTimeDataErrorOrderMatchesNative(bool replaceContext)
    {
        var result = await OnTargetThread(() => Capture(replaceContext));
        var expected = "converter(first-value) | first.GetErrors(Value) | validation-Added first-error | " +
            "target-callback <null>->first-value GetValue=first-value errors=first-error | ";
        if (replaceContext)
        {
            expected += "callback sets DataContext=second | converter(second-value) | " +
                "target-callback first-value->second-value GetValue=second-value errors=first-error | " +
                "second.GetErrors(Value) | validation-Removed first-error | ";
        }

        var state = replaceContext
            ? "target=second-value dc=second status=Active errors="
            : "target=first-value dc=first status=Active errors=first-error";
        expected += $"after-bind {state} | after-idle {state}";
        await Assert.That(result).IsEqualTo(expected);
    }

    /// <summary>Captures the complete synchronous trace and settled state.</summary>
    /// <param name="replaceContext">Whether to replace DataContext in the first target callback.</param>
    /// <returns>The callback and state transcript.</returns>
    private static string Capture(bool replaceContext)
    {
        var trace = new List<string>();
        var first = new ErrorSource("first", trace);
        var second = new ErrorSource("second", trace);
        var target = new ErrorTarget(trace) { DataContext = first };
        if (replaceContext)
        {
            target.Changed = () =>
            {
                target.Changed = null;
                trace.Add("callback sets DataContext=second");
                target.DataContext = second;
            };
        }

        Validation.AddErrorHandler(target, (_, args) => trace.Add($"validation-{args.Action} {args.Error.ErrorContent}"));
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

        void Observe(string phase) => trace.Add($"{phase} target={target.Value ?? NullValue} dc={((ErrorSource)target.DataContext!).Name} status={expression.Status} errors={ErrorText(target)}");
    }

    /// <summary>Returns the currently published error contents.</summary>
    /// <param name="target">The validation target.</param>
    /// <returns>The error contents in publication order.</returns>
    private static string ErrorText(DependencyObject target)
    {
        var errors = Validation.GetErrors(target);
        var contents = new List<object?>();
        foreach (var error in errors)
        {
            contents.Add(error.ErrorContent);
        }

        return string.Join(",", contents);
    }

    /// <summary>Runs native controls on an STA and propagates callback failures.</summary>
    /// <param name="action">The capture operation.</param>
    /// <returns>The captured transcript.</returns>
    private static Task<string> OnTargetThread(Func<string> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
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

    /// <summary>Provides a property error only for the first source.</summary>
    /// <param name="name">The source name.</param>
    /// <param name="trace">The callback transcript.</param>
    private sealed class ErrorSource(string name, List<string> trace) : IDataErrorInfo
    {
        /// <summary>Gets the source name.</summary>
        public string Name { get; } = name;

        /// <summary>Gets the bound source value.</summary>
        public string Value => $"{Name}-value";

        /// <inheritdoc/>
        public string Error
        {
            get
            {
                trace.Add($"{Name}.Error queried");
                return string.Empty;
            }
        }

        /// <inheritdoc/>
        public string this[string columnName]
        {
            get
            {
                trace.Add($"{Name}.GetErrors({columnName})");
                return columnName == nameof(Value) && Name == "first" ? "first-error" : string.Empty;
            }
        }
    }

    /// <summary>Observes the value and errors available inside the target callback.</summary>
    /// <param name="trace">The callback transcript.</param>
    private sealed class ErrorTarget(List<string> trace) : FrameworkElement
    {
        /// <summary>The target value property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(string), typeof(ErrorTarget), new FrameworkPropertyMetadata(null, ValueChanged));

        /// <summary>Gets or sets the bound target value.</summary>
        public string? Value { get => (string?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets the callback transcript.</summary>
        public List<string> Trace { get; } = trace;

        /// <summary>Gets or sets the optional application callback.</summary>
        public Action? Changed { get; set; }

        /// <summary>Records publication state before invoking application code.</summary>
        /// <param name="sender">The target.</param>
        /// <param name="args">The changed value.</param>
        private static void ValueChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var target = (ErrorTarget)sender;
            target.Trace.Add($"target-callback {args.OldValue ?? NullValue}->{args.NewValue ?? NullValue} GetValue={target.GetValue(ValueProperty) ?? NullValue} errors={ErrorText(target)}");
            target.Changed?.Invoke();
        }
    }

    /// <summary>Records source-to-target conversion.</summary>
    /// <param name="trace">The callback transcript.</param>
    private sealed class LoggingConverter(List<string> trace) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            trace.Add($"converter({value ?? NullValue})");
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
