// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Runs the same delay contracts against RPF and genuine Windows WPF.</summary>
public sealed class BindingDelayParityTests
{
    /// <summary>The configured source-update delay.</summary>
    private const int QuietPeriod = 100;

    /// <summary>The final target edit.</summary>
    private const string Latest = "latest";

    /// <summary>A dispatcher interval exceeding the source-update delay.</summary>
    private const int SettledPeriod = QuietPeriod * 2;

    /// <summary>A child delay longer than the parent delay.</summary>
    private const int ChildQuietPeriod = QuietPeriod * 10;

    /// <summary>The separate automatic child update and parent-commit count.</summary>
    private const int TwoUpdates = 2;

    /// <summary>Consecutive target edits coalesce into one source update.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task TargetEditsDebounceToLatestValue()
    {
        var result = await OnDispatcher(static wait =>
        {
            var source = new Source();
            var target = new TextBox();
            var expression = target.SetBinding(TextBox.TextProperty, CreateBinding(source));
            target.SetCurrentValue(TextBox.TextProperty, "first");
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            var early = source.Writes;
            var dirty = expression.IsDirty;
            wait(SettledPeriod);
            var result = (early, dirty, source.Writes, source.Value, clean: !expression.IsDirty);
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            return result;
        });
        await Assert.That(result.early).IsEqualTo(0);
        await Assert.That(result.dirty).IsTrue();
        await Assert.That(result.Writes).IsEqualTo(1);
        await Assert.That(result.Value).IsEqualTo(Latest);
        await Assert.That(result.clean).IsTrue();
    }

    /// <summary>Manual commits and focus-triggered commits bypass Delay and prevent duplicate delayed writes.</summary>
    /// <param name="trigger">The update trigger.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(UpdateSourceTrigger.PropertyChanged)]
    [Arguments(UpdateSourceTrigger.LostFocus)]
    [Arguments(UpdateSourceTrigger.Explicit)]
    [Arguments(UpdateSourceTrigger.Default)]
    public async Task ManualOrFocusCommitBypassesDelay(UpdateSourceTrigger trigger)
    {
        var result = await OnDispatcher(wait =>
        {
            var source = new Source();
            var target = new TextBox();
            var binding = CreateBinding(source);
            binding.UpdateSourceTrigger = trigger;
            var expression = target.SetBinding(TextBox.TextProperty, binding);
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            var early = source.Writes;
            if (trigger is UpdateSourceTrigger.LostFocus or UpdateSourceTrigger.Default)
            {
                target.RaiseEvent(new(UIElement.LostFocusEvent));
            }
            else
            {
                expression.UpdateSource();
            }

            var immediate = source.Writes;
            wait(SettledPeriod);
            var result = (early, immediate, source.Writes, source.Value);
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            return result;
        });
        await Assert.That(result.early).IsEqualTo(0);
        await Assert.That(result.immediate).IsEqualTo(1);
        await Assert.That(result.Writes).IsEqualTo(1);
        await Assert.That(result.Value).IsEqualTo(Latest);
    }

    /// <summary>Clearing a binding retires its pending target proposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearBindingCancelsDelayedSourceUpdate()
    {
        var result = await OnDispatcher(static wait =>
        {
            var source = new Source();
            var target = new TextBox();
            var expression = target.SetBinding(TextBox.TextProperty, CreateBinding(source));
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            wait(SettledPeriod);
            return (source.Writes, expression.Status);
        });
        await Assert.That(result.Writes).IsEqualTo(0);
        await Assert.That(result.Status).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>MultiBinding delay belongs to its parent rather than an individual child.</summary>
    /// <param name="delayParent">Whether the aggregate delays updates.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MultiBindingHonorsParentDelayAndIgnoresChildDelay(bool delayParent)
    {
        var result = await OnDispatcher(wait =>
        {
            var source = new Source();
            var binding = new MultiBinding
            {
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                Delay = delayParent ? QuietPeriod : 0,
                Converter = new Converter(),
            };
            var child = CreateBinding(source);
            child.Delay = ChildQuietPeriod;
            child.UpdateSourceTrigger = UpdateSourceTrigger.Default;
            binding.Bindings.Add(child);
            var target = new TextBox();
            _ = target.SetBinding(TextBox.TextProperty, binding);
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            var early = source.Writes;
            wait(SettledPeriod);
            var result = (early, source.Writes, source.Value);
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            return result;
        });
        await Assert.That(result.early).IsEqualTo(delayParent ? 0 : 1);
        await Assert.That(result.Writes).IsEqualTo(1);
        await Assert.That(result.Value).IsEqualTo(Latest);
    }

    /// <summary>An explicitly automatic child updates during preparation and again during the parent commit.</summary>
    /// <param name="delayParent">Whether the parent defers its complete preparation and commit.</param>
    /// <param name="normalize">Whether the source setter normalizes the first proposal.</param>
    /// <param name="childMode">The child's effective source-writing direction.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, BindingMode.TwoWay)]
    [Arguments(true, false, BindingMode.TwoWay)]
    [Arguments(false, true, BindingMode.TwoWay)]
    [Arguments(true, true, BindingMode.TwoWay)]
    [Arguments(false, false, BindingMode.OneWayToSource)]
    [Arguments(true, false, BindingMode.OneWayToSource)]
    public async Task ExplicitChildPropertyChangedUpdatesDuringPreparationAndCommit(bool delayParent, bool normalize, BindingMode childMode)
    {
        var result = await OnDispatcher(wait =>
        {
            var source = new Source { Normalize = normalize };
            var childConverter = new CountingChildConverter();
            var child = CreateBinding(source);
            child.Mode = childMode;
            child.Converter = childConverter;
            child.Delay = ChildQuietPeriod;
            var binding = new MultiBinding
            {
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                Delay = delayParent ? QuietPeriod : 0,
                Converter = new Converter(),
            };
            binding.Bindings.Add(child);
            var target = new TextBox();
            _ = target.SetBinding(TextBox.TextProperty, binding);
            var initialWrites = source.Writes;
            var initialReverseCalls = childConverter.ReverseCalls;
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            var early = source.Writes - initialWrites;
            wait(SettledPeriod);
            var result = (
                early,
                Writes: source.Writes - initialWrites,
                source.Value,
                ReverseCalls: childConverter.ReverseCalls - initialReverseCalls,
                childConverter.LastReverseInput);
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            return result;
        });
        await Assert.That(result.early).IsEqualTo(delayParent ? 0 : TwoUpdates);
        await Assert.That(result.Writes).IsEqualTo(TwoUpdates);
        await Assert.That(result.ReverseCalls).IsEqualTo(TwoUpdates);
        await Assert.That(result.Value).IsEqualTo(normalize ? Latest.ToUpperInvariant() : Latest);
        await Assert.That(result.LastReverseInput).IsEqualTo(normalize ? Latest.ToUpperInvariant() : Latest);
    }

    /// <summary>A sentinel from the automatic child conversion does not cancel the separate parent conversion.</summary>
    /// <param name="unavailable">Whether the first conversion returns UnsetValue rather than DoNothing.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChildAutomaticConversionSentinelLeavesParentCommitIndependent(bool unavailable)
    {
        var result = await OnDispatcher(wait =>
        {
            var source = new Source();
            var converter = new CountingChildConverter { FirstResult = unavailable ? DependencyProperty.UnsetValue : Binding.DoNothing };
            var child = CreateBinding(source);
            child.Converter = converter;
            var binding = new MultiBinding
            {
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                Delay = QuietPeriod,
                Converter = new Converter(),
            };
            binding.Bindings.Add(child);
            var target = new TextBox();
            _ = target.SetBinding(TextBox.TextProperty, binding);
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            wait(SettledPeriod);
            var result = (source.Writes, source.Value, converter.ReverseCalls);
            BindingOperations.ClearBinding(target, TextBox.TextProperty);
            return result;
        });
        await Assert.That(result.Writes).IsEqualTo(1);
        await Assert.That(result.ReverseCalls).IsEqualTo(TwoUpdates);
        await Assert.That(result.Value).IsEqualTo(Latest);
    }

#if NATIVE_WPF
    /// <summary>Verifies this oracle executes the installed WPF framework rather than the replacement assembly.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task GenuineWpfRuntimeIsLoaded() =>
        await Assert.That(typeof(Binding).Assembly.Location).Contains("Microsoft.WindowsDesktop.App");
#endif

    /// <summary>Creates the shared source-update definition.</summary>
    /// <param name="source">The bound source.</param>
    /// <returns>The unsealed binding.</returns>
    private static Binding CreateBinding(Source source) => new(nameof(Source.Value))
    {
        Source = source,
        Mode = BindingMode.TwoWay,
        UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        Delay = QuietPeriod,
    };

    /// <summary>Runs native WPF on an STA and RPF with deterministic dispatcher time.</summary>
    /// <typeparam name="T">The observation type.</typeparam>
    /// <param name="action">The scenario supplied with a dispatcher wait function.</param>
    /// <returns>The observed result.</returns>
    private static Task<T> OnDispatcher<T>(Func<Action<int>, T> action)
    {
#if NATIVE_WPF
        var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(action(WaitForNativeDispatcher));
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }
            finally
            {
                Dispatcher.CurrentDispatcher.InvokeShutdown();
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
#else
        var result = default(T)!;
        ManualDispatcher.Run((time, dispatcher) => result = action(milliseconds => ManualDispatcher.Advance(time, dispatcher, milliseconds)));
        return Task.FromResult(result);
#endif
    }

#if NATIVE_WPF
    /// <summary>Drains actual WPF timers without blocking the dispatcher thread.</summary>
    /// <param name="milliseconds">The dispatcher interval to wait.</param>
    private static void WaitForNativeDispatcher(int milliseconds)
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(milliseconds) };
        timer.Tick += (_, _) =>
        {
            timer.Stop();
            frame.Continue = false;
        };
        timer.Start();
        Dispatcher.PushFrame(frame);
    }
#endif

    /// <summary>Counts real source writes.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the source write count.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets or sets a value indicating whether the setter normalizes its input.</summary>
        public bool Normalize { get; set; }

        /// <summary>Gets or sets the source value.</summary>
        public string Value
        {
            get;
            set
            {
                field = Normalize ? value.ToUpperInvariant() : value;
                Writes++;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        } = "initial";
    }

    /// <summary>Copies the aggregate target proposal to its single source.</summary>
    private sealed class Converter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture) => values[0];

        /// <inheritdoc/>
        public object?[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) => [value];
    }

    /// <summary>Counts the child's separate automatic and parent-requested conversions.</summary>
    private sealed class CountingChildConverter : IValueConverter
    {
        /// <summary>Gets the reverse-conversion count.</summary>
        public int ReverseCalls { get; private set; }

        /// <summary>Gets the most recent raw proposal received by reverse conversion.</summary>
        public object? LastReverseInput { get; private set; }

        /// <summary>Gets or sets the optional sentinel returned by the first reverse conversion.</summary>
        public object? FirstResult { get; set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value;

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            ReverseCalls++;
            LastReverseInput = value;
            return ReverseCalls == 1 && FirstResult is not null ? FirstResult : value;
        }
    }
}
