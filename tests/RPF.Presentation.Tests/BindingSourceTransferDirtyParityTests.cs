// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
#if NATIVE_WPF
using System.Windows.Threading;
#endif

namespace RPF.Presentation.Tests;

/// <summary>Checks converter-time dirty state and nested target edits against native WPF.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityTests
{
    /// <summary>The initial source value.</summary>
    private const string InitialValue = "initial";

    /// <summary>The proposed target edit.</summary>
    private const string EditedValue = "edited";

    /// <summary>The converter-time target edit.</summary>
    private const string NestedValue = "nested";

    /// <summary>The reentrant explicit update operation.</summary>
    private const string UpdateSourceAction = "update-source";

    /// <summary>Initial ordinary TwoWay conversion replaces a converter-time current edit; OneWay retains it.</summary>
    /// <param name="box">Whether the target is a TextBox rather than a TextBlock.</param>
    /// <param name="twoWay">Whether the binding is TwoWay.</param>
    /// <param name="propertyChanged">Whether the source update trigger is PropertyChanged.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false)]
    [Arguments(false, true, false)]
    [Arguments(true, false, false)]
    [Arguments(true, true, false)]
    [Arguments(false, true, true)]
    [Arguments(true, true, true)]
    public async Task InitialConverterCurrentEditMatchesBindingMode(bool box, bool twoWay, bool propertyChanged)
    {
        var result = await OnTargetThread(() => CaptureInitialConversion(box, twoWay, propertyChanged));
        var finalValue = twoWay ? InitialValue : NestedValue;
        var expected = "before:text=:source=initial:writes=0:calls=1:binding=True | " +
            "after:text=nested:source=initial:writes=0:calls=1:binding=True | " +
            $"immediate:text={finalValue}:source=initial:writes=0:calls=1:binding=True:same=True:dirty=False | " +
            $"settled:text={finalValue}:source=initial:writes=0:calls=1:binding=True:same=True:dirty=False";
        await Assert.That(result).IsEqualTo(expected);
    }

    /// <summary>Initial UnsetValue resolves fallback for TwoWay while DoNothing preserves the current edit.</summary>
    /// <param name="twoWay">Whether the binding is TwoWay.</param>
    /// <param name="unset">Whether conversion returns UnsetValue instead of DoNothing.</param>
    /// <param name="fallback">Whether an explicit fallback is provided.</param>
    /// <param name="preset">Whether the target has a local value before binding.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, false, false, false)]
    [Arguments(false, false, false, true)]
    [Arguments(false, false, true, false)]
    [Arguments(false, false, true, true)]
    [Arguments(false, true, false, false)]
    [Arguments(false, true, false, true)]
    [Arguments(false, true, true, false)]
    [Arguments(false, true, true, true)]
    [Arguments(true, false, false, false)]
    [Arguments(true, false, false, true)]
    [Arguments(true, false, true, false)]
    [Arguments(true, false, true, true)]
    [Arguments(true, true, false, false)]
    [Arguments(true, true, false, true)]
    [Arguments(true, true, true, false)]
    [Arguments(true, true, true, true)]
    public async Task InitialConverterSentinelMatchesBindingMode(bool twoWay, bool unset, bool fallback, bool preset)
    {
        var result = await OnTargetThread(() => CaptureInitialSentinel(twoWay, unset, fallback, preset));
        var fallbackValue = fallback ? "fallback" : string.Empty;
        var finalValue = unset && twoWay ? fallbackValue : NestedValue;
        var expectedState = $"text={finalValue}:source=initial:writes=0:calls=1:backs=0:binding=True:same=True:dirty=False";
        await Assert.That(result).IsEqualTo($"immediate:{expectedState} | settled:{expectedState}");
    }

    /// <summary>Retires the pending request after conversion and replaces converter-time target edits.</summary>
    /// <param name="trigger">The synchronous source-transfer operation.</param>
    /// <param name="nested">The operation performed inside the forward converter.</param>
    /// <param name="dirty">Whether the target contains an initial pending edit.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("update-target", "none", true)]
    [Arguments("update-target", "none", false)]
    [Arguments("update-target", "update-source", true)]
    [Arguments("update-target", "update-source", false)]
    [Arguments("update-target", "edit", true)]
    [Arguments("update-target", "edit", false)]
    [Arguments("source-notify", "none", true)]
    [Arguments("source-notify", "none", false)]
    [Arguments("source-notify", "update-source", true)]
    [Arguments("source-notify", "update-source", false)]
    [Arguments("source-notify", "edit", true)]
    [Arguments("source-notify", "edit", false)]
    [Arguments("update-source", "none", true)]
    [Arguments("update-source", "none", false)]
    [Arguments("update-source", "update-source", true)]
    [Arguments("update-source", "update-source", false)]
    [Arguments("update-source", "edit", true)]
    [Arguments("update-source", "edit", false)]
    public async Task ForwardConversionRetainsDirtyUntilTransferCompletes(string trigger, string nested, bool dirty)
    {
        var result = await OnTargetThread(() => CaptureTrace(trigger, nested, dirty));
        await Assert.That(result).IsEqualTo(ExpectedTrace(trigger, nested, dirty));
    }

    /// <summary>Captures the first converter callback and the resulting installed binding state.</summary>
    /// <param name="box">Whether to bind a TextBox.</param>
    /// <param name="twoWay">Whether the binding is TwoWay.</param>
    /// <param name="propertyChanged">Whether to update the source on property changes.</param>
    /// <returns>The observed callback and final states.</returns>
    private static string CaptureInitialConversion(bool box, bool twoWay, bool propertyChanged)
    {
        var source = new Source();
        FrameworkElement target = box ? new TextBox() : new TextBlock();
        var property = box ? TextBox.TextProperty : TextBlock.TextProperty;
        var log = new List<string>();
        var calls = 0;
        string State(string phase) =>
            $"{phase}:text={target.GetValue(property)}:source={source.Value}:writes={source.Writes}:calls={calls}:" +
            $"binding={BindingOperations.GetBindingExpression(target, property) is not null}";
        var binding = new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = twoWay ? BindingMode.TwoWay : BindingMode.OneWay,
            UpdateSourceTrigger = propertyChanged ? UpdateSourceTrigger.PropertyChanged : UpdateSourceTrigger.Explicit,
            Converter = new Converter(() =>
            {
                calls++;
                log.Add(State("before"));
                target.SetCurrentValue(property, NestedValue);
                log.Add(State("after"));
            }),
        };
        var expression = BindingOperations.SetBinding(target, property, binding);
        void Snapshot(string phase) => log.Add(State(phase) + $":same={ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, property))}:dirty={expression.IsDirty}");
        Snapshot("immediate");
#if NATIVE_WPF
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(() => { }));
#endif
        Snapshot("settled");
        return string.Join(" | ", log);
    }

    /// <summary>Captures initial and settled state after a converter returns a transfer sentinel.</summary>
    /// <param name="twoWay">Whether the binding is TwoWay.</param>
    /// <param name="unset">Whether conversion returns UnsetValue.</param>
    /// <param name="fallback">Whether an explicit fallback is provided.</param>
    /// <param name="preset">Whether the target has a prior local value.</param>
    /// <returns>The immediate and settled state.</returns>
    private static string CaptureInitialSentinel(bool twoWay, bool unset, bool fallback, bool preset)
    {
        var source = new Source();
        var target = new TextBox();
        if (preset)
        {
            target.Text = "old";
        }

        var calls = 0;
        var backs = 0;
        var binding = new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = twoWay ? BindingMode.TwoWay : BindingMode.OneWay,
            UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
            Converter = new SentinelConverter(
                () =>
                {
                    calls++;
                    target.SetCurrentValue(TextBox.TextProperty, NestedValue);
                },
                () => backs++,
                unset),
        };
        if (fallback)
        {
            binding.FallbackValue = "fallback";
        }

        var expression = BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
        string State(string phase) =>
            $"{phase}:text={target.Text}:source={source.Value}:writes={source.Writes}:calls={calls}:backs={backs}:" +
            $"binding={BindingOperations.GetBindingExpression(target, TextBox.TextProperty) is not null}:" +
            $"same={ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, TextBox.TextProperty))}:dirty={expression.IsDirty}";
        var immediate = State("immediate");
#if NATIVE_WPF
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(() => { }));
#endif
        return $"{immediate} | {State("settled")}";
    }

    /// <summary>Captures actual synchronous source, target and dirty transitions.</summary>
    /// <param name="trigger">The source-transfer operation.</param>
    /// <param name="nested">The converter callback operation.</param>
    /// <param name="dirty">Whether to begin with a pending target edit.</param>
    /// <returns>The complete observable trace.</returns>
    private static string CaptureTrace(string trigger, string nested, bool dirty)
    {
        var log = new List<string>();
        var source = new Source();
        var target = new TextBox();
        BindingExpression? expression = null;
        var armed = false;
        var entered = false;
        void Snapshot(string phase) => log.Add($"{phase}:dirty={expression!.IsDirty}:source={source.Value}:target={target.Text}:writes={source.Writes}");
        var converter = new Converter(() =>
        {
            if (!armed)
            {
                return;
            }

            Snapshot("forward-enter");
            if (entered)
            {
                return;
            }

            entered = true;
            ApplyNested(nested, expression!, target);
            Snapshot("forward-after-nested");
        });
        var binding = new Binding(nameof(Source.Value))
        {
            Source = source,
            Mode = BindingMode.TwoWay,
            UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
            Converter = converter,
        };
        expression = (BindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, binding);
#if NATIVE_WPF
        Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.ContextIdle, new Action(() => { }));
#endif
        if (dirty)
        {
            target.SetCurrentValue(TextBox.TextProperty, EditedValue);
        }

        Snapshot("before");
        armed = true;
        Transfer(trigger, expression, source);
        Snapshot("final");
        return string.Join(" | ", log);
    }

    /// <summary>Runs the requested synchronous transfer.</summary>
    /// <param name="trigger">The operation identity.</param>
    /// <param name="expression">The bound expression.</param>
    /// <param name="source">The bound source.</param>
    private static void Transfer(string trigger, BindingExpression expression, Source source)
    {
        if (trigger == "update-target")
        {
            expression.UpdateTarget();
        }
        else if (trigger == "source-notify")
        {
            source.Change("new-source");
        }
        else
        {
            expression.UpdateSource();
        }
    }

    /// <summary>Runs one converter-time operation.</summary>
    /// <param name="nested">The operation identity.</param>
    /// <param name="expression">The bound expression.</param>
    /// <param name="target">The bound target.</param>
    private static void ApplyNested(string nested, BindingExpression expression, TextBox target)
    {
        if (nested == UpdateSourceAction)
        {
            expression.UpdateSource();
        }
        else if (nested == "edit")
        {
            target.SetCurrentValue(TextBox.TextProperty, NestedValue);
        }
    }

    /// <summary>Builds the native WPF trace without weakening intermediate state assertions.</summary>
    /// <param name="trigger">The source-transfer operation.</param>
    /// <param name="nested">The converter callback operation.</param>
    /// <param name="dirty">Whether the target initially has a pending edit.</param>
    /// <returns>The expected complete trace.</returns>
    private static string ExpectedTrace(string trigger, string nested, bool dirty)
    {
        var initialTarget = dirty ? EditedValue : InitialValue;
        var duringSource = trigger switch { "source-notify" => "new-source", UpdateSourceAction => initialTarget, _ => InitialValue };
        var writes = trigger == UpdateSourceAction ? 1 : 0;
        var duringDirty = dirty || trigger == UpdateSourceAction;
        var afterNestedDirty = duringDirty || nested == UpdateSourceAction;
        var nestedTarget = nested == "edit" ? NestedValue : initialTarget;
        return $"before:dirty={dirty}:source=initial:target={initialTarget}:writes=0 | " +
            $"forward-enter:dirty={duringDirty}:source={duringSource}:target={initialTarget}:writes={writes} | " +
            $"forward-after-nested:dirty={afterNestedDirty}:source={duringSource}:target={nestedTarget}:writes={writes} | " +
            $"final:dirty=False:source={duringSource}:target={duringSource}:writes={writes}";
    }

    /// <summary>Runs native WPF on an STA while RPF runs on the caller thread.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The operation to execute.</param>
    /// <returns>The captured result.</returns>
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

    /// <summary>Publishes source notifications and counts actual source writes.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <summary>The current source value.</summary>
        private string _value = InitialValue;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the number of source setter calls.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets or sets the bound source value.</summary>
        public string Value
        {
            get => _value;
            set
            {
                Writes++;
                _value = value;
                PropertyChanged?.Invoke(this, new(nameof(Value)));
            }
        }

        /// <summary>Publishes a source change without calling its setter.</summary>
        /// <param name="value">The new source value.</param>
        public void Change(string value)
        {
            _value = value;
            PropertyChanged?.Invoke(this, new(nameof(Value)));
        }
    }

    /// <summary>Invokes application code during source-to-target conversion.</summary>
    /// <param name="callback">The application callback.</param>
    private sealed class Converter(Action callback) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            callback();
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => value;
    }

    /// <summary>Performs an edit before returning a selected transfer sentinel.</summary>
    /// <param name="callback">The forward-conversion callback.</param>
    /// <param name="back">The reverse-conversion callback.</param>
    /// <param name="unset">Whether to return UnsetValue instead of DoNothing.</param>
    private sealed class SentinelConverter(Action callback, Action back, bool unset) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            callback();
            return unset ? DependencyProperty.UnsetValue : Binding.DoNothing;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            back();
            return value;
        }
    }
}
