// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Documents;

namespace RPF.Presentation.Tests;

/// <summary>Verifies dispatcher-based WPF source-update delay with deterministic virtual time.</summary>
public sealed class BindingDelayTests
{
    /// <summary>The source-update quiet period in milliseconds.</summary>
    private const int QuietPeriod = 100;

    /// <summary>The initial source value.</summary>
    private const string Initial = "initial";

    /// <summary>The most recent target proposal.</summary>
    private const string Latest = "latest";

    /// <summary>The first target proposal.</summary>
    private const string First = "first";

    /// <summary>A time interval well beyond one pending source update.</summary>
    private const int SettledPeriod = QuietPeriod * 2;

    /// <summary>A time interval spanning multiple timer ticks.</summary>
    private const int SeveralPeriods = QuietPeriod * 3;

    /// <summary>A child delay longer than the parent delay.</summary>
    private const int ChildQuietPeriod = QuietPeriod * 10;

    /// <summary>A time interval exceeding even the child delay.</summary>
    private const int BeyondChildDelay = QuietPeriod * 20;

    /// <summary>The write count after two explicit source updates.</summary>
    private const int TwoWrites = 2;

    /// <summary>Visual and content targets restart their delay and write the latest proposal only once.</summary>
    /// <param name="mode">The source-writing direction.</param>
    /// <param name="contentTarget">Whether to exercise a raw content dependency property.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(BindingMode.TwoWay, false)]
    [Arguments(BindingMode.TwoWay, true)]
    [Arguments(BindingMode.OneWayToSource, false)]
    [Arguments(BindingMode.OneWayToSource, true)]
    public async Task RepeatedEditsRestartQuietPeriod(BindingMode mode, bool contentTarget)
    {
        var writesBeforeDue = -1;
        var finalWrites = -1;
        var dirtyBeforeDue = false;
        var dirtyAfterDue = true;
        string? finalValue = null;
        var wroteOnOwner = false;
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var source = new Source();
            var target = contentTarget ? (DependencyObject)new Run() : new TextBox();
            var property = contentTarget ? Run.TextProperty : TextBox.TextProperty;
            using var expression = BindingOperations.SetBinding(target, property, CreateBinding(source, mode));
            var baseline = source.Writes;
            target.SetCurrentValue(property, First);
            ManualDispatcher.Advance(time, dispatcher, QuietPeriod - 1);
            target.SetCurrentValue(property, Latest);
            ManualDispatcher.Advance(time, dispatcher, QuietPeriod - 1);
            writesBeforeDue = source.Writes - baseline;
            dirtyBeforeDue = expression.IsDirty;
            ManualDispatcher.Advance(time, dispatcher, 1);
            dirtyAfterDue = expression.IsDirty;
            finalValue = source.Value;
            wroteOnOwner = source.WriterThread == dispatcher.Thread.ManagedThreadId;
            ManualDispatcher.Advance(time, dispatcher, SeveralPeriods);
            finalWrites = source.Writes - baseline;
        });
        await Assert.That(writesBeforeDue).IsEqualTo(0);
        await Assert.That(dirtyBeforeDue).IsTrue();
        await Assert.That(dirtyAfterDue).IsFalse();
        await Assert.That(finalValue).IsEqualTo(Latest);
        await Assert.That(finalWrites).IsEqualTo(1);
        await Assert.That(wroteOnOwner).IsTrue();
    }

    /// <summary>A target edit arriving ahead of an already queued timer tick cancels the old tick.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task QueuedTickIsCanceledByNewerTargetEdit()
    {
        var earlyWrites = -1;
        var finalWrites = -1;
        string? finalValue = null;
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var source = new Source();
            var target = new TextBox();
            using var expression = target.SetBinding(TextBox.TextProperty, CreateBinding(source));
            target.SetCurrentValue(TextBox.TextProperty, First);
            time.Advance(TimeSpan.FromMilliseconds(QuietPeriod));
            _ = dispatcher.BeginInvoke(() => target.SetCurrentValue(TextBox.TextProperty, Latest), DispatcherPriority.Normal);
            dispatcher.Pump();
            earlyWrites = source.Writes;
            ManualDispatcher.Advance(time, dispatcher, QuietPeriod);
            finalWrites = source.Writes;
            finalValue = source.Value;
        });
        await Assert.That(earlyWrites).IsEqualTo(0);
        await Assert.That(finalWrites).IsEqualTo(1);
        await Assert.That(finalValue).IsEqualTo(Latest);
    }

    /// <summary>Explicit source updates bypass the quiet period and cancel its pending callback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ExplicitUpdateBypassesAndCancelsPendingDelay()
    {
        var immediateWrites = -1;
        var finalWrites = -1;
        var clean = false;
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var source = new Source();
            var target = new TextBox();
            using var expression = target.SetBinding(TextBox.TextProperty, CreateBinding(source));
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            expression.UpdateSource();
            immediateWrites = source.Writes;
            clean = !expression.IsDirty;
            ManualDispatcher.Advance(time, dispatcher, SettledPeriod);
            finalWrites = source.Writes;
        });
        await Assert.That(immediateWrites).IsEqualTo(1);
        await Assert.That(finalWrites).IsEqualTo(1);
        await Assert.That(clean).IsTrue();
    }

    /// <summary>LostFocus, default TextBox timing, and Explicit retain their trigger semantics despite Delay.</summary>
    /// <param name="trigger">The source-update trigger.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(UpdateSourceTrigger.Default)]
    [Arguments(UpdateSourceTrigger.LostFocus)]
    [Arguments(UpdateSourceTrigger.Explicit)]
    public async Task DelayDoesNotChangeOtherUpdateTriggers(UpdateSourceTrigger trigger)
    {
        var writesAfterTime = -1;
        var writesAfterFocus = -1;
        var writesAfterExplicit = -1;
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var source = new Source();
            var target = new TextBox();
            var binding = CreateBinding(source);
            binding.UpdateSourceTrigger = trigger;
            using var expression = target.SetBinding(TextBox.TextProperty, binding);
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            ManualDispatcher.Advance(time, dispatcher, SettledPeriod);
            writesAfterTime = source.Writes;
            target.RaiseEvent(new(UIElement.LostFocusEvent));
            writesAfterFocus = source.Writes;
            expression.UpdateSource();
            writesAfterExplicit = source.Writes;
        });
        await Assert.That(writesAfterTime).IsEqualTo(0);
        await Assert.That(writesAfterFocus).IsEqualTo(trigger == UpdateSourceTrigger.Explicit ? 0 : 1);
        await Assert.That(writesAfterExplicit).IsEqualTo(trigger == UpdateSourceTrigger.Explicit ? 1 : TwoWrites);
    }

    /// <summary>Retiring an expression cancels pending writes even when a tick has already been queued.</summary>
    /// <param name="retirement">The public lifetime operation.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("dispose")]
    [Arguments("clear")]
    [Arguments("replace")]
    public async Task RetiringExpressionCancelsPendingDelay(string retirement)
    {
        var writes = -1;
        var detached = false;
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var source = new Source();
            var target = new TextBox();
            using var expression = target.SetBinding(TextBox.TextProperty, CreateBinding(source));
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            time.Advance(TimeSpan.FromMilliseconds(QuietPeriod));
            _ = dispatcher.BeginInvoke(
                () =>
                {
                    if (retirement == "dispose")
                    {
                        expression.Dispose();
                    }
                    else if (retirement == "clear")
                    {
                        BindingOperations.ClearBinding(target, TextBox.TextProperty);
                    }
                    else
                    {
                        _ = target.SetBinding(TextBox.TextProperty, new Binding(nameof(Source.Value)) { Source = new Source() });
                    }
                },
                DispatcherPriority.Normal);
            dispatcher.Pump();
            ManualDispatcher.Advance(time, dispatcher, SettledPeriod);
            writes = source.Writes;
            detached = expression.Status == BindingStatus.Detached;
        });
        await Assert.That(writes).IsEqualTo(0);
        await Assert.That(detached).IsTrue();
    }

    /// <summary>A source-to-target refresh clears the proposal and prevents a delayed duplicate source write.</summary>
    /// <param name="notify">Whether the refresh comes from source notification.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SourceRefreshSupersedesDelayedProposal(bool notify)
    {
        var writesAfterRefresh = -1;
        var writesAfterDue = -1;
        string? targetValue = null;
        var clean = false;
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var source = new Source();
            var target = new TextBox();
            using var expression = target.SetBinding(TextBox.TextProperty, CreateBinding(source));
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            if (notify)
            {
                source.Value = "source change";
            }
            else
            {
                expression.UpdateTarget();
            }

            writesAfterRefresh = source.Writes;
            clean = !expression.IsDirty;
            ManualDispatcher.Advance(time, dispatcher, SettledPeriod);
            writesAfterDue = source.Writes;
            targetValue = target.Text;
        });
        await Assert.That(writesAfterDue).IsEqualTo(writesAfterRefresh);
        await Assert.That(targetValue).IsEqualTo(notify ? "source change" : Initial);
        await Assert.That(clean).IsTrue();
    }

    /// <summary>Validation runs at the delayed update; a later valid edit starts another quiet period.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ValidationWaitsForDelayAndCanRecover()
    {
        var earlyError = true;
        var rejectedError = false;
        var rejectedDirty = false;
        var rejectedWrites = -1;
        var finalError = true;
        var finalWrites = -1;
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var source = new Source();
            var rule = new RejectRule();
            var binding = CreateBinding(source);
            binding.ValidationRules.Add(rule);
            var target = new TextBox();
            using var expression = target.SetBinding(TextBox.TextProperty, binding);
            target.SetCurrentValue(TextBox.TextProperty, "rejected");
            earlyError = expression.HasError;
            ManualDispatcher.Advance(time, dispatcher, QuietPeriod);
            rejectedError = expression.HasError;
            rejectedDirty = expression.IsDirty;
            rejectedWrites = source.Writes;
            rule.Reject = false;
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            ManualDispatcher.Advance(time, dispatcher, QuietPeriod);
            finalError = expression.HasError;
            finalWrites = source.Writes;
        });
        await Assert.That(earlyError).IsFalse();
        await Assert.That(rejectedError).IsTrue();
        await Assert.That(rejectedDirty).IsTrue();
        await Assert.That(rejectedWrites).IsEqualTo(0);
        await Assert.That(finalError).IsFalse();
        await Assert.That(finalWrites).IsEqualTo(1);
    }

    /// <summary>Zero delay retains synchronous source updates.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ZeroDelayUpdatesSynchronously()
    {
        var writes = -1;
        ManualDispatcher.Run((_, _) =>
        {
            var source = new Source();
            var binding = CreateBinding(source);
            binding.Delay = 0;
            var target = new TextBox();
            using var expression = target.SetBinding(TextBox.TextProperty, binding);
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            writes = source.Writes;
        });
        await Assert.That(writes).IsEqualTo(1);
    }

    /// <summary>Aggregate Delay controls source updates; individual child delays are ignored.</summary>
    /// <param name="force">Whether to force the aggregate update before its deadline.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task MultiBindingUsesParentDelay(bool force)
    {
        var earlyWrites = -1;
        var finalWrites = -1;
        var childWrites = -1;
        string? finalValue = null;
        var clean = false;
        ManualDispatcher.Run((time, dispatcher) =>
        {
            var source = new Source();
            var other = new Source();
            var binding = new MultiBinding
            {
                Mode = BindingMode.TwoWay,
                UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                Delay = QuietPeriod,
                Converter = new AggregateConverter(),
            };
            var child = CreateBinding(source);
            child.Delay = ChildQuietPeriod;
            child.UpdateSourceTrigger = UpdateSourceTrigger.Default;
            binding.Bindings.Add(child);
            var otherChild = CreateBinding(other);
            otherChild.UpdateSourceTrigger = UpdateSourceTrigger.Default;
            binding.Bindings.Add(otherChild);
            var target = new TextBox();
            using var expression = target.SetBinding(TextBox.TextProperty, binding);
            target.SetCurrentValue(TextBox.TextProperty, First);
            ManualDispatcher.Advance(time, dispatcher, QuietPeriod - 1);
            target.SetCurrentValue(TextBox.TextProperty, Latest);
            ManualDispatcher.Advance(time, dispatcher, QuietPeriod - 1);
            earlyWrites = source.Writes;
            if (force)
            {
                expression.UpdateSource();
            }

            ManualDispatcher.Advance(time, dispatcher, 1);
            clean = !expression.IsDirty;
            ManualDispatcher.Advance(time, dispatcher, BeyondChildDelay);
            finalWrites = source.Writes;
            childWrites = other.Writes;
            finalValue = source.Value;
        });
        await Assert.That(earlyWrites).IsEqualTo(0);
        await Assert.That(finalWrites).IsEqualTo(1);
        await Assert.That(childWrites).IsEqualTo(1);
        await Assert.That(finalValue).IsEqualTo(Latest);
        await Assert.That(clean).IsTrue();
    }

    /// <summary>Creates a delayed property-change definition.</summary>
    /// <param name="source">The observed source.</param>
    /// <param name="mode">The source-writing direction.</param>
    /// <returns>The unsealed definition.</returns>
    private static Binding CreateBinding(Source source, BindingMode mode = BindingMode.TwoWay) => new(nameof(Source.Value))
    {
        Source = source,
        Mode = mode,
        UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
        Delay = QuietPeriod,
    };

    /// <summary>Records genuine source setter invocations and notifications.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets the setter invocation count.</summary>
        public int Writes { get; private set; }

        /// <summary>Gets the last setter's managed thread identity.</summary>
        public int WriterThread { get; private set; }

        /// <summary>Gets or sets the bound source value.</summary>
        public string Value
        {
            get;
            set
            {
                field = value;
                Writes++;
                WriterThread = Environment.CurrentManagedThreadId;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
            }
        } = Initial;
    }

    /// <summary>Rejects proposed values until explicitly allowed.</summary>
    private sealed class RejectRule : ValidationRule
    {
        /// <summary>Gets or sets a value indicating whether to reject updates.</summary>
        public bool Reject { get; set; } = true;

        /// <inheritdoc/>
        public override ValidationResult Validate(object? value, CultureInfo cultureInfo) =>
            Reject ? new ValidationResult(false, "rejected") : ValidationResult.ValidResult;
    }

    /// <summary>Copies the proposed aggregate value to both child sources.</summary>
    private sealed class AggregateConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object?[] values, Type targetType, object? parameter, CultureInfo culture) => values[0];

        /// <inheritdoc/>
        public object?[] ConvertBack(object? value, Type[] targetTypes, object? parameter, CultureInfo culture) => [value, value];
    }
}
