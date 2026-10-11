// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks ordinary binding fallbacks use the target property's invariant type converter.</summary>
public sealed class BindingFallbackValueParityTests
{
    /// <summary>The numeric textual fallback.</summary>
    private const string NumericFallback = "25.5";

    /// <summary>The expected converted fallback.</summary>
    private const double NumericValue = 25.5;

    /// <summary>The conversion count after an explicit refresh.</summary>
    private const int TwoConversions = 2;

    /// <summary>A source path that is not present.</summary>
    private const string MissingPath = "Missing";

    /// <summary>Text fallback conversion is invariant and does not invoke the application binding converter.</summary>
    /// <param name="converterFailure">Whether a converter rather than a missing path requests the fallback.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NumericTextFallbackConvertsForTargetProperty(bool converterFailure)
    {
        var result = await OnTargetThread(() =>
        {
            var target = new ProgressBar();
            var converter = new UnavailableConverter();
            var binding = new Binding(converterFailure ? nameof(Source.Value) : MissingPath)
            {
                Source = new Source(),
                Mode = BindingMode.OneWay,
                FallbackValue = NumericFallback,
                Converter = converter,
                ConverterCulture = CultureInfo.GetCultureInfo("fr-FR"),
            };
            var expression = target.SetBinding(ProgressBar.ValueProperty, binding);
            var initial = target.Value;
            var initialCalls = converter.Calls;
            expression.UpdateTarget();
            var result = (initial, target.Value, initialCalls, converter.Calls);
            BindingOperations.ClearBinding(target, ProgressBar.ValueProperty);
            return result;
        });
        await Assert.That(result.initial).IsEqualTo(NumericValue);
        await Assert.That(result.Value).IsEqualTo(NumericValue);
        await Assert.That(result.initialCalls).IsEqualTo(converterFailure ? 1 : 0);
        await Assert.That(result.Calls).IsEqualTo(converterFailure ? TwoConversions : 0);
    }

    /// <summary>Fallback values unsupported by the target converter use metadata defaults without publication errors.</summary>
    /// <param name="fallback">The invalid or unsupported fallback.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("not a number")]
    [Arguments(25)]
    public async Task InvalidFallbackUsesTargetMetadataDefault(object fallback)
    {
        var value = await OnTargetThread(() =>
        {
            var target = new ProgressBar();
            _ = target.SetBinding(ProgressBar.ValueProperty, new Binding(MissingPath)
            {
                Source = new Source(),
                Mode = BindingMode.OneWay,
                FallbackValue = fallback,
            });
            var result = target.Value;
            BindingOperations.ClearBinding(target, ProgressBar.ValueProperty);
            return result;
        });
        await Assert.That(value).IsEqualTo(0D);
    }

    /// <summary>Matches WPF's non-nullable target behavior for an explicit null fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullFallbackForNonNullableTargetThrows()
    {
        await Assert.That(static async () => await OnTargetThread(static () =>
        {
            var target = new ProgressBar();
            _ = target.SetBinding(ProgressBar.ValueProperty, new Binding(MissingPath)
            {
                Source = new Source(),
                Mode = BindingMode.OneWay,
                FallbackValue = null,
            });
            return target.Value;
        })).Throws<NullReferenceException>();
    }

    /// <summary>Runs actual native WPF binding operations on an STA.</summary>
    /// <typeparam name="T">The observed value type.</typeparam>
    /// <param name="action">The binding operation.</param>
    /// <returns>The operation's observations.</returns>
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
            finally
            {
                System.Windows.Threading.Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        return Task.FromResult(action());
#endif
    }

    /// <summary>A source with a valid member for converter-triggered fallback.</summary>
    private sealed class Source
    {
        /// <summary>Gets the resolved value passed to the application converter.</summary>
        public string Value => "source";
    }

    /// <summary>Requests fallback while counting application converter calls.</summary>
    private sealed class UnavailableConverter : IValueConverter
    {
        /// <summary>Gets the source-to-target conversion count.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            Calls++;
            return DependencyProperty.UnsetValue;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => Binding.DoNothing;
    }
}
