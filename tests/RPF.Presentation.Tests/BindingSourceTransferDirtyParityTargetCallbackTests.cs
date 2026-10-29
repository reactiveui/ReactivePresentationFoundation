// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks initial OneTime target callbacks that synchronously replace DataContext.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityTargetCallbackTests
{
    /// <summary>Native WPF queries each context twice during its initial transfer.</summary>
    private const int ExpectedQueries = 2;

    /// <summary>A target callback transfers the replacement context before the outer callback returns.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialOneTimeTargetCallbackContextReplacementTransfersSynchronously()
    {
        var result = await OnTargetThread(static () =>
        {
            var trace = new List<string>();
            var third = new ErrorSource("third", trace);
            var fourth = new ErrorSource("fourth", trace);
            var target = new CallbackTarget { DataContext = third };
            var callbacks = 0;
            target.Changed = () =>
            {
                callbacks++;
                trace.Add("target-property-callback");
                target.DataContext = fourth;
                trace.Add("callback-set-DataContext-return");
                target.Changed = null;
            };
            _ = BindingOperations.SetBinding(target, CallbackTarget.ValueProperty, new Binding(nameof(ErrorSource.Value))
            {
                Mode = BindingMode.OneTime,
                ValidatesOnNotifyDataErrors = true,
            });
            var immediate = Observe(target, fourth);
            var synchronousTrace = string.Join(" | ", trace);
#if NATIVE_WPF
            _ = Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));
#endif
            return (Immediate: immediate, Settled: Observe(target, fourth), Callbacks: callbacks,
                ThirdQueries: third.ErrorQueries, FourthQueries: fourth.ErrorQueries,
                ThirdHasErrors: third.HasErrorsQueries, FourthHasErrors: fourth.HasErrorsQueries,
                Trace: synchronousTrace, SettledTrace: string.Join(" | ", trace));
        });

        const string expectedState = "value=fourth-value:replacement=True:errors=1:content=fourth-error";
        const string expectedTrace = "third.HasErrors | third.GetErrors(Value) | third.HasErrors | third.GetErrors(Value) | " +
            "target-property-callback | fourth.HasErrors | fourth.GetErrors(Value) | fourth.HasErrors | fourth.GetErrors(Value) | " +
            "target-property-callback | callback-set-DataContext-return | callback-set-DataContext-return";
        await Assert.That(result.Immediate).IsEqualTo(expectedState);
        await Assert.That(result.Settled).IsEqualTo(expectedState);
        await Assert.That(result.Callbacks).IsEqualTo(ExpectedQueries);
        await Assert.That(result.ThirdQueries).IsEqualTo(ExpectedQueries);
        await Assert.That(result.FourthQueries).IsEqualTo(ExpectedQueries);
        await Assert.That(result.ThirdHasErrors).IsEqualTo(ExpectedQueries);
        await Assert.That(result.FourthHasErrors).IsEqualTo(ExpectedQueries);
        await Assert.That(result.Trace).IsEqualTo(expectedTrace);
        await Assert.That(result.SettledTrace).IsEqualTo(expectedTrace);
    }

    /// <summary>Captures public target and validation state without querying the source.</summary>
    /// <param name="target">The bound target.</param>
    /// <param name="replacement">The replacement context.</param>
    /// <returns>The visible state.</returns>
    private static string Observe(CallbackTarget target, ErrorSource replacement)
    {
        var errors = Validation.GetErrors(target);
        var content = new List<object?>();
        foreach (var error in errors)
        {
            content.Add(error.ErrorContent);
        }

        return $"value={target.Value}:replacement={ReferenceEquals(target.DataContext, replacement)}:errors={errors.Count}:content={string.Join(",", content)}";
    }

    /// <summary>Runs native WPF on an STA and portable RPF on the caller thread.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The operation to capture.</param>
    /// <returns>The captured result task.</returns>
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

    /// <summary>Publishes a dependency property with an application callback.</summary>
    private sealed class CallbackTarget : FrameworkElement
    {
        /// <summary>The observed target property.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(string),
            typeof(CallbackTarget),
            new FrameworkPropertyMetadata(null, OnValueChanged));

        /// <summary>Gets or sets the published target value.</summary>
        public string? Value { get => (string?)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }

        /// <summary>Gets or sets the application callback.</summary>
        public Action? Changed { get; set; }

        /// <summary>Invokes application code synchronously during publication.</summary>
        /// <param name="target">The changed target.</param>
        /// <param name="args">The property change.</param>
        private static void OnValueChanged(DependencyObject target, DependencyPropertyChangedEventArgs args) => ((CallbackTarget)target).Changed?.Invoke();
    }

    /// <summary>Provides distinct context values and records validation queries.</summary>
    /// <param name="name">The source identity.</param>
    /// <param name="trace">The synchronous query trace.</param>
    private sealed class ErrorSource(string name, List<string> trace) : INotifyDataErrorInfo
    {
        /// <inheritdoc/>
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged { add { } remove { } }

        /// <summary>Gets the source value.</summary>
        public string Value => $"{name}-value";

        /// <summary>Gets the error enumeration count.</summary>
        public int ErrorQueries { get; private set; }

        /// <summary>Gets the error presence query count.</summary>
        public int HasErrorsQueries { get; private set; }

        /// <inheritdoc/>
        public bool HasErrors
        {
            get
            {
                HasErrorsQueries++;
                trace.Add($"{name}.HasErrors");
                return true;
            }
        }

        /// <inheritdoc/>
        public IEnumerable GetErrors(string? propertyName)
        {
            ErrorQueries++;
            trace.Add($"{name}.GetErrors({propertyName ?? "null"})");
            return new[] { $"{name}-error" };
        }
    }
}
