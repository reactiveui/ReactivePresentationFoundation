// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Checks source authority while application converters publish newer notifications.</summary>
public sealed class BindingTransferReentryTests
{
    /// <summary>The initial source value.</summary>
    private const double InitialValue = 17;

    /// <summary>The first changed value.</summary>
    private const double ChangedValue = 23;

    /// <summary>The newer source value.</summary>
    private const double CurrentValue = 41;

    /// <summary>The replacement binding's subsequent value.</summary>
    private const double ReplacementValue = 53;

    /// <summary>The target's local value after disposal.</summary>
    private const double LocalValue = 67;

    /// <summary>The deterministic nonsettling source transfer bound.</summary>
    private const int TransferLimit = 32;

    /// <summary>Checks an ordinary property notification received during conversion supersedes the captured value.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ConverterSourceNotificationPublishesLatestValue()
    {
        var source = new Source { Number = InitialValue };
        var converter = new Converter();
        var target = new Border();
        using var expression = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(Source.Number)) { Source = source, Converter = converter });
        converter.Callback = () =>
        {
            converter.Callback = null;
            source.Number = CurrentValue;
        };
        source.Number = ChangedValue;
        await Assert.That(target.Height).IsEqualTo(CurrentValue);
    }

    /// <summary>Checks a one-time binding accepts a new context during conversion and still ignores later same-context notifications.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task OneTimeConverterContextReplacementSettlesOnlyTheNewRoot()
    {
        var first = new Source { Number = InitialValue };
        var second = new Source { Number = CurrentValue };
        var converter = new Converter();
        var target = new Border { DataContext = first };
        using var expression = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(Source.Number)) { Mode = BindingMode.OneTime, Converter = converter });
        converter.Callback = () =>
        {
            converter.Callback = null;
            target.DataContext = second;
        };
        expression.UpdateTarget();
        var replaced = target.Height;
        second.Number = ReplacementValue;
        await Assert.That(replaced).IsEqualTo(CurrentValue);
        await Assert.That(target.Height).IsEqualTo(CurrentValue);
    }

    /// <summary>Checks TwoWay writes retransfer converted values while OneWayToSource writes do not.</summary>
    /// <param name="mode">The source-writing binding mode.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(BindingMode.TwoWay)]
    [Arguments(BindingMode.OneWayToSource)]
    public async Task ConvertBackNotificationsRespectModeSpecificRetransfer(BindingMode mode)
    {
        var source = new Source { Number = InitialValue };
        var converter = new Converter { IncrementBack = true };
        var target = new Border { Height = InitialValue };
        using var expression = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(Source.Number))
        {
            Source = source, Converter = converter, Mode = mode, UpdateSourceTrigger = UpdateSourceTrigger.Explicit,
        });
        var forwards = converter.Forwards;
        target.Height = ChangedValue;
        expression.UpdateSource();
        var actualSource = source.Number;
        var actualTarget = target.Height;
        var forwardsAfter = converter.Forwards;
        var expectedTarget = mode == BindingMode.TwoWay ? ChangedValue + 1 : ChangedValue;
        var expectedForwards = mode == BindingMode.TwoWay ? forwards + 1 : forwards;
        await Assert.That(actualSource).IsEqualTo(ChangedValue + 1);
        await Assert.That(actualTarget).IsEqualTo(expectedTarget);
        await Assert.That(forwardsAfter).IsEqualTo(expectedForwards);
    }

    /// <summary>Checks an original converter failure wins over pending work and the expression can subsequently recover.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task ThrowingConverterPreservesOriginalFailureAndClearsPendingTransfer()
    {
        var source = new Source { Number = InitialValue };
        var converter = new Converter();
        var target = new Border();
        using var expression = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(Source.Number)) { Source = source, Converter = converter });
        var failure = new InvalidOperationException("original converter failure");
        var forwards = converter.Forwards;
        converter.Callback = () =>
        {
            converter.Callback = null;
            source.Number = CurrentValue;
            throw failure;
        };
        var actualFailure = Capture(() => source.Number = ChangedValue);
        var forwardsAfterFailure = converter.Forwards;
        var retained = target.Height;
        expression.UpdateTarget();
        await Assert.That(actualFailure).IsSameReferenceAs(failure);
        await Assert.That(forwardsAfterFailure).IsEqualTo(forwards + 1);
        await Assert.That(retained).IsEqualTo(InitialValue);
        await Assert.That(target.Height).IsEqualTo(CurrentValue);
    }

    /// <summary>Checks disposing or replacing an expression during conversion cannot overwrite the newer target authority.</summary>
    /// <param name="replace">Whether to attach a new expression instead of retaining a local target value.</param>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConverterDisposalOrReplacementPreservesNewAuthority(bool replace)
    {
        var source = new Source { Number = InitialValue };
        var replacement = new Source { Number = CurrentValue };
        var converter = new Converter();
        var target = new Border();
        using var original = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(Source.Number)) { Source = source, Converter = converter });
        converter.Callback = () =>
        {
            converter.Callback = null;
            source.Number = ReplacementValue;
            BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
            if (replace)
            {
                _ = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(Source.Number)) { Source = replacement });
            }
            else
            {
                target.Height = LocalValue;
            }
        };
        source.Number = ChangedValue;
        var initial = target.Height;
        replacement.Number = ReplacementValue;
        var current = target.Height;
        BindingOperations.ClearBinding(target, FrameworkElement.HeightProperty);
        await Assert.That(initial).IsEqualTo(replace ? CurrentValue : LocalValue);
        await Assert.That(current).IsEqualTo(replace ? ReplacementValue : LocalValue);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
    }

    /// <summary>Checks nonsettling conversion stops deterministically and leaves the expression recoverable.</summary>
    /// <returns>The asynchronous assertion task.</returns>
    [Test]
    public async Task NonsettlingConverterHasBoundedPassesAndCanRecover()
    {
        var source = new Source { Number = InitialValue };
        var converter = new Converter();
        var target = new Border();
        using var expression = target.SetBinding(FrameworkElement.HeightProperty, new Binding(nameof(Source.Number)) { Source = source, Converter = converter });
        var forwards = converter.Forwards;
        converter.Callback = () => source.Number++;
        var failure = Capture(() => source.Number = ChangedValue);
        var passes = converter.Forwards - forwards;
        converter.Callback = null;
        expression.UpdateTarget();
        await Assert.That(failure is InvalidOperationException).IsTrue();
        await Assert.That(passes).IsEqualTo(TransferLimit);
        await Assert.That(target.Height).IsEqualTo(source.Number);
    }

    /// <summary>Retains the exact public operation's failure for identity assertions.</summary>
    /// <param name="operation">The application operation.</param>
    /// <returns>The original failure, or null.</returns>
    private static Exception? Capture(Action operation)
    {
        try
        {
            operation();
            return null;
        }
        catch (Exception failure)
        {
            return failure;
        }
    }

    /// <summary>Publishes real notifications and exposes retained handler ownership.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the number of genuinely attached source observers.</summary>
        public int Subscribers => PropertyChanged?.GetInvocationList().Length ?? 0;

        /// <summary>Gets or sets the source value.</summary>
        public double Number
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Number)));
            }
        }
    }

    /// <summary>Invokes application code during conversion and counts actual transfers.</summary>
    private sealed class Converter : IValueConverter
    {
        /// <summary>Gets or sets the conversion callback.</summary>
        internal Action? Callback { get; set; }

        /// <summary>Gets or sets whether source-writing conversion changes the requested value.</summary>
        internal bool IncrementBack { get; set; }

        /// <summary>Gets the number of target conversions.</summary>
        internal int Forwards { get; private set; }

        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        {
            Forwards++;
            Callback?.Invoke();
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => IncrementBack ? (double)value! + 1 : value;
    }
}
