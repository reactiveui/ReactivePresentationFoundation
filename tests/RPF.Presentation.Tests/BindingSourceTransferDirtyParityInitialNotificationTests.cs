// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Threading;

namespace RPF.Presentation.Tests;

/// <summary>Checks initial source getter notifications and target edits against native WPF.</summary>
[NotInParallel]
public sealed class BindingSourceTransferDirtyParityInitialNotificationTests
{
    /// <summary>The target value assigned during the source getter.</summary>
    private const string NestedValue = "nested";

    /// <summary>Raises a notification before applying the nested target edit.</summary>
    private const string NotifyThenSet = "NotifyThenSet";

    /// <summary>Applies the nested target edit without raising a notification.</summary>
    private const string SetWithoutNotify = "SetWithoutNotify";

    /// <summary>Applies the nested target edit and then raises a notification.</summary>
    private const string SetThenNotify = "SetThenNotify";

    /// <summary>Checks all supported initial getter reentry orders against native WPF results.</summary>
    /// <param name="mode">The binding direction.</param>
    /// <param name="trigger">The source-update policy.</param>
    /// <param name="variant">The ordering of notification and target edit in the getter.</param>
    /// <param name="expectedTarget">The target value published by native WPF.</param>
    /// <param name="expectedSource">The source field after initial binding.</param>
    /// <param name="expectedGets">The native source getter count.</param>
    /// <param name="expectedWrites">The native source setter count.</param>
    /// <returns>The TUnit assertion task.</returns>
    [Test]
    [Arguments(BindingMode.OneWay, UpdateSourceTrigger.PropertyChanged, NotifyThenSet, NestedValue, "source", 2, 0)]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.Explicit, NotifyThenSet, "source", "source", 2, 0)]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged, NotifyThenSet, NestedValue, NestedValue, 3, 1)]
    [Arguments(BindingMode.OneWay, UpdateSourceTrigger.PropertyChanged, SetWithoutNotify, NestedValue, "source", 1, 0)]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.Explicit, SetWithoutNotify, "source", "source", 1, 0)]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged, SetWithoutNotify, "source", "source", 1, 0)]
    [Arguments(BindingMode.OneWay, UpdateSourceTrigger.PropertyChanged, SetThenNotify, NestedValue, "source", 2, 0)]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.Explicit, SetThenNotify, "source", "source", 2, 0)]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged, SetThenNotify, "source", "source", 2, 0)]
    public async Task InitialGetterReentryMatchesNative(
        BindingMode mode,
        UpdateSourceTrigger trigger,
        string variant,
        string expectedTarget,
        string expectedSource,
        int expectedGets,
        int expectedWrites)
    {
        var result = await OnTargetThread(() => RunInitialTransfer(mode, trigger, variant));

        await Assert.That(result.Immediate.Target).IsEqualTo(expectedTarget);
        await Assert.That(result.Immediate.Source).IsEqualTo(expectedSource);
        await Assert.That(result.Immediate.Gets).IsEqualTo(expectedGets);
        await Assert.That(result.Immediate.Writes).IsEqualTo(expectedWrites);
        await Assert.That(result.Immediate.Dirty).IsFalse();
        await Assert.That(result.Immediate.BindingInstalled).IsTrue();

        await Assert.That(result.Settled.Target).IsEqualTo(expectedTarget);
        await Assert.That(result.Settled.Source).IsEqualTo(expectedSource);
        await Assert.That(result.Settled.Gets).IsEqualTo(expectedGets);
        await Assert.That(result.Settled.Writes).IsEqualTo(expectedWrites);
        await Assert.That(result.Settled.Dirty).IsFalse();
        await Assert.That(result.Settled.BindingInstalled).IsTrue();

        await Assert.That(result.InstalledExpressionPreserved).IsTrue();
        var expectedTargetAtNotification = variant switch
        {
            NotifyThenSet => string.Empty,
            SetThenNotify => NestedValue,
            _ => null,
        };
        await Assert.That(result.TargetAtNotification).IsEqualTo(expectedTargetAtNotification);
        await Assert.That(result.TargetChanges).Contains(NestedValue);
        await Assert.That(result.TargetWasNestedInsideGetter).IsTrue();
    }

    /// <summary>Checks converter call order, source values, and target values against native WPF traces.</summary>
    /// <param name="mode">The binding direction.</param>
    /// <param name="trigger">The source-update policy.</param>
    /// <param name="variant">The ordering of notification and target edit in the getter.</param>
    /// <param name="expectedConversions">The ordered converter transcript recorded by native WPF.</param>
    /// <returns>The TUnit assertion task.</returns>
    [Test]
    [Arguments(BindingMode.OneWay, UpdateSourceTrigger.PropertyChanged, NotifyThenSet, "Convert:source::source|Convert:source:nested:source")]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.Explicit, NotifyThenSet, "Convert:source::source|Convert:source:nested:source")]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged, NotifyThenSet, "Convert:source::source|ConvertBack:nested::source|Convert:nested::nested|Convert:nested:nested:nested")]
    [Arguments(BindingMode.OneWay, UpdateSourceTrigger.PropertyChanged, SetWithoutNotify, "Convert:source:nested:source")]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.Explicit, SetWithoutNotify, "Convert:source:nested:source")]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged, SetWithoutNotify, "Convert:source:nested:source")]
    [Arguments(BindingMode.OneWay, UpdateSourceTrigger.PropertyChanged, SetThenNotify, "Convert:source:nested:source|Convert:source:nested:source")]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.Explicit, SetThenNotify, "Convert:source:nested:source|Convert:source:nested:source")]
    [Arguments(BindingMode.TwoWay, UpdateSourceTrigger.PropertyChanged, SetThenNotify, "Convert:source:nested:source|Convert:source:nested:source")]
    public async Task InitialGetterConverterTimingMatchesNative(
        BindingMode mode,
        UpdateSourceTrigger trigger,
        string variant,
        string expectedConversions)
    {
        var result = await OnTargetThread(() => RunInitialTransfer(mode, trigger, variant, useConverter: true));

        await Assert.That(string.Join('|', result.Conversions)).IsEqualTo(expectedConversions);
    }

    /// <summary>Runs binding installation and captures immediate and settled states without reading the source getter.</summary>
    /// <param name="mode">The binding direction.</param>
    /// <param name="trigger">The source-update policy.</param>
    /// <param name="variant">The ordering of notification and target edit in the getter.</param>
    /// <param name="useConverter">Whether to attach the timing probe converter.</param>
    /// <returns>The immediate and settled binding observations.</returns>
    private static InitialTransferResult RunInitialTransfer(BindingMode mode, UpdateSourceTrigger trigger, string variant, bool useConverter = false)
    {
        var target = new TextBox();
        var source = new InitialNotificationSource();
        var targetChanges = new List<string>();
        var converter = useConverter ? new TimingProbeConverter(target, source) : null;
        var property = TextBox.TextProperty;
        DependencyPropertyDescriptor.FromProperty(property, target.GetType())
            .AddValueChanged(target, (_, _) => targetChanges.Add(target.Text));

        source.OnRead = () =>
        {
            if (source.CallbackInvoked)
            {
                return;
            }

            source.CallbackInvoked = true;
            if (variant == NotifyThenSet)
            {
                source.RaiseChanged();
                source.TargetAtNotification = target.Text;
                target.SetCurrentValue(property, NestedValue);
            }
            else
            {
                target.SetCurrentValue(property, NestedValue);
                if (variant == SetThenNotify)
                {
                    source.RaiseChanged();
                    source.TargetAtNotification = target.Text;
                }
            }

            source.TargetWasNestedInsideGetter = target.Text == NestedValue;
        };

        var binding = new Binding(nameof(InitialNotificationSource.Value))
        {
            Source = source,
            Mode = mode,
            UpdateSourceTrigger = trigger,
            Converter = converter,
        };
        var expression = (BindingExpression)BindingOperations.SetBinding(target, property, binding);
        var immediate = Capture(target, source, expression);
        _ = target.Dispatcher.Invoke(DispatcherPriority.ContextIdle, static () => { });
        var settled = Capture(target, source, expression);

        return new(
            immediate,
            settled,
            ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, property)),
            source.TargetAtNotification,
            targetChanges.ToArray(),
            source.TargetWasNestedInsideGetter,
            converter?.Calls.ToArray() ?? []);
    }

    /// <summary>Captures binding state while avoiding an additional application getter call.</summary>
    /// <param name="target">The bound text box.</param>
    /// <param name="source">The observed source object.</param>
    /// <param name="expression">The installed binding expression.</param>
    /// <returns>The state snapshot.</returns>
    private static TransferSnapshot Capture(TextBox target, InitialNotificationSource source, BindingExpression expression)
    {
        var isDirty = typeof(BindingExpression).GetProperty(nameof(BindingExpression.IsDirty))?.GetValue(expression) as bool? ?? false;
        return new(
            target.Text,
            source.Raw,
            source.Gets,
            source.Writes,
            isDirty,
            ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, TextBox.TextProperty)));
    }

    /// <summary>Runs target operations on an STA for native WPF and directly for RPF.</summary>
    /// <typeparam name="T">The captured result type.</typeparam>
    /// <param name="action">The target-thread action.</param>
    /// <returns>The operation result.</returns>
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

    /// <summary>Records actual getter and setter calls while exposing raw state without extra reads.</summary>
    private sealed class InitialNotificationSource : INotifyPropertyChanged
    {
        /// <summary>The backing source value.</summary>
        private string _value = "source";

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the one-shot getter callback.</summary>
        public Action? OnRead { get; set; }

        /// <summary>Gets the source state without invoking the observed getter.</summary>
        public string Raw => _value;

        /// <summary>Gets the actual number of value getter calls.</summary>
        public int Gets { get; private set; }

        /// <summary>Gets the actual number of source setter calls.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets or sets whether the getter callback already ran.</summary>
        public bool CallbackInvoked { get; set; }

        /// <summary>Gets or sets the target value observed immediately after a notification.</summary>
        public string? TargetAtNotification { get; set; }

        /// <summary>Gets or sets whether the nested value was visible before the initial getter returned.</summary>
        public bool TargetWasNestedInsideGetter { get; set; }

        /// <summary>Gets or sets the value through the real binding accessor.</summary>
        public string Value
        {
            get
            {
                Gets++;
                OnRead?.Invoke();
                return _value;
            }

            set
            {
                Writes++;
                _value = value;
                RaiseChanged();
            }
        }

        /// <summary>Raises the notification for the bound value.</summary>
        public void RaiseChanged() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
    }

    /// <summary>Records conversion timing without causing additional source getter calls.</summary>
    /// <param name="target">The bound text box observed during conversion.</param>
    /// <param name="source">The source object observed without invoking its getter.</param>
    private sealed class TimingProbeConverter(TextBox target, InitialNotificationSource source) : IValueConverter
    {
        /// <summary>The bound target observed during conversion.</summary>
        private readonly TextBox _target = target;

        /// <summary>The source raw value observed without another getter call.</summary>
        private readonly InitialNotificationSource _source = source;

        /// <summary>Gets the ordered converter call transcript.</summary>
        public List<string> Calls { get; } = [];

        /// <inheritdoc/>
        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Calls.Add($"Convert:{value}:{_target.Text}:{_source.Raw}");
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            Calls.Add($"ConvertBack:{value}:{_target.Text}:{_source.Raw}");
            return value;
        }
    }

    /// <summary>One phase of the initial source transfer.</summary>
    /// <param name="Target">The target value.</param>
    /// <param name="Source">The source value.</param>
    /// <param name="Gets">The source getter call count.</param>
    /// <param name="Writes">The source setter call count.</param>
    /// <param name="Dirty">Whether the binding is dirty.</param>
    /// <param name="BindingInstalled">Whether the original binding remains installed.</param>
    private sealed record TransferSnapshot(string Target, string Source, int Gets, int Writes, bool Dirty, bool BindingInstalled);

    /// <summary>The complete initial and settled transfer observation.</summary>
    /// <param name="Immediate">The synchronous state after binding installation.</param>
    /// <param name="Settled">The state after dispatcher work settles.</param>
    /// <param name="InstalledExpressionPreserved">Whether the original expression remains installed.</param>
    /// <param name="TargetAtNotification">The target value read after a notification, if any.</param>
    /// <param name="TargetChanges">The target values published by dependency-property notifications.</param>
    /// <param name="TargetWasNestedInsideGetter">Whether the nested target value was visible before the getter returned.</param>
    /// <param name="Conversions">The ordered converter call transcript.</param>
    private sealed record InitialTransferResult(
        TransferSnapshot Immediate,
        TransferSnapshot Settled,
        bool InstalledExpressionPreserved,
        string? TargetAtNotification,
        string[] TargetChanges,
        bool TargetWasNestedInsideGetter,
        string[] Conversions);
}
