// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks validation ownership when initial OneTime conversion replaces DataContext.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityContextValidationTests
{
    /// <summary>The number of validation queries during a context transfer.</summary>
    private const int ExpectedErrorQueries = 2;

    /// <summary>The outer conversion result wins while validation belongs to the replacement context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task InitialOneTimeConverterContextReplacementUsesReplacementValidation()
    {
        var result = await OnTargetThread(static () =>
        {
            var first = new ErrorSource("first");
            var second = new ErrorSource("second");
            var target = new TextBlock { DataContext = first };
            var conversions = new List<string>();
            var converter = new ContextReplacingConverter(target, second, conversions);
            _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding(nameof(ErrorSource.Value))
            {
                Mode = BindingMode.OneTime,
                ValidatesOnNotifyDataErrors = true,
                Converter = converter,
            });
            var immediate = Observe(target, second);
#if NATIVE_WPF
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(static () => { }));
#endif
            return (Immediate: immediate, Settled: Observe(target, second), second.ErrorQueries,
                converter.ReplacementQueriesAtConversion, Conversions: string.Join(",", conversions));
        });

        const string expected = "target=first-value:replacement=True:errors=second-error";
        await Assert.That(result.Immediate).IsEqualTo(expected);
        await Assert.That(result.Settled).IsEqualTo(expected);
        await Assert.That(result.ErrorQueries).IsEqualTo(ExpectedErrorQueries);
        await Assert.That(result.ReplacementQueriesAtConversion).IsEqualTo(ExpectedErrorQueries);
        await Assert.That(result.Conversions).IsEqualTo("first-value,second-value");
    }

    /// <summary>Captures the published value, context identity and actual validation content.</summary>
    /// <param name="target">The bound text target.</param>
    /// <param name="replacement">The replacement context.</param>
    /// <returns>The public state of the target.</returns>
    private static string Observe(TextBlock target, ErrorSource replacement)
    {
        var errors = new List<object?>();
        foreach (var error in Validation.GetErrors(target))
        {
            errors.Add(error.ErrorContent);
        }

        return $"target={target.Text}:replacement={ReferenceEquals(target.DataContext, replacement)}:errors={string.Join(",", errors)}";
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

    /// <summary>Provides distinct values and validation errors for each context.</summary>
    /// <param name="name">The context identity.</param>
    private sealed class ErrorSource(string name) : INotifyDataErrorInfo
    {
        /// <inheritdoc/>
        public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged { add { } remove { } }

        /// <summary>Gets the value associated with this context.</summary>
        public string Value => $"{name}-value";

        /// <inheritdoc/>
        public bool HasErrors => true;

        /// <summary>Gets the number of error enumeration requests.</summary>
        public int ErrorQueries { get; private set; }

        /// <inheritdoc/>
        public IEnumerable GetErrors(string? propertyName)
        {
            ErrorQueries++;
            return new[] { $"{name}-error" };
        }
    }

    /// <summary>Replaces the context during conversion while retaining the captured source value.</summary>
    /// <param name="target">The bound target.</param>
    /// <param name="replacement">The replacement context.</param>
    /// <param name="conversions">The observed conversion order.</param>
    private sealed class ContextReplacingConverter(TextBlock target, ErrorSource replacement, List<string> conversions) : IValueConverter
    {
        /// <summary>Gets the number of replacement error queries before its conversion.</summary>
        public int ReplacementQueriesAtConversion { get; private set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            conversions.Add(value?.ToString() ?? string.Empty);
            if (ReferenceEquals(target.DataContext, replacement))
            {
                ReplacementQueriesAtConversion = replacement.ErrorQueries;
            }

            target.DataContext = replacement;
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
