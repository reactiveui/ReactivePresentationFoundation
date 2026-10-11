// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies single DataTrigger observations, literal matching and ownership.</summary>
[NotInParallel]
public sealed class DataTriggerBindingTests
{
    /// <summary>The literal retained after application conversion fails.</summary>
    private const string ReadyLiteral = "ready";

    /// <summary>The conversion count after returning to an earlier observed type.</summary>
    private const int RepeatedTypeConversionCount = 2;

    /// <summary>The inactive style width.</summary>
    private const double OrdinaryWidth = 20;

    /// <summary>The active condition width.</summary>
    private const double ActiveWidth = 40;

    /// <summary>Actual aggregate conversion follows children, context replacement and style retirement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterFollowsLiveChildrenAndActualDataContext()
    {
        var source = new Source();
        var replacement = new Source();
        var other = new Source { Flag = true };
        var binding = CreateBinding(new DelegateConverter(static values => Equals(values[0], true) && Equals(values[1], true)));
        binding.Bindings.Add(new Binding(nameof(Source.Flag)));
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = other });
        var element = new FrameworkElement { DataContext = source, Style = CreateStyle(binding, true) };
        var initial = element.Width;
        source.Flag = true;
        var active = element.Width;
        other.Flag = false;
        var restored = element.Width;
        other.Flag = true;
        element.DataContext = replacement;
        var replaced = element.Width;
        replacement.Flag = true;
        var replacementActive = element.Width;
        element.Style = null;
        source.Flag = false;
        replacement.Flag = false;
        other.Flag = false;
        await Assert.That(initial).IsEqualTo(OrdinaryWidth);
        await Assert.That(active).IsEqualTo(ActiveWidth);
        await Assert.That(restored).IsEqualTo(OrdinaryWidth);
        await Assert.That(replaced).IsEqualTo(OrdinaryWidth);
        await Assert.That(replacementActive).IsEqualTo(ActiveWidth);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(replacement.Subscribers).IsEqualTo(0);
        await Assert.That(other.Subscribers).IsEqualTo(0);
    }

    /// <summary>DoNothing retains the last aggregate rather than becoming a condition value.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DoNothingRetainsTransferredAggregate()
    {
        var source = new Source { Flag = true };
        var converter = new DelegateConverter(static values => Equals(values[0], true) ? true : Binding.DoNothing);
        var binding = CreateBinding(converter);
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = source });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        var initial = element.Width;
        source.Flag = false;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Aggregate UnsetValue uses fallback and null conversion uses TargetNullValue.</summary>
    /// <param name="unset">Whether the parent converter produces UnsetValue.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AggregateFallbackAndTargetNullAreApplied(bool unset)
    {
        var source = new Source { Flag = true };
        var converter = new DelegateConverter(values =>
        {
            if (!Equals(values[0], true))
            {
                return false;
            }

            return unset ? DependencyProperty.UnsetValue : null;
        });
        var binding = CreateBinding(converter);
        binding.FallbackValue = true;
        binding.TargetNullValue = true;
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = source });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        var initial = element.Width;
        source.Flag = false;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>A converter exception survives cleanup failures while all actual subscriptions retire.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterFailureRetainsOriginalAndReleasesAllChildren()
    {
        var first = new Source { ThrowOnRemove = true };
        var second = new Source { ThrowOnRemove = true };
        var expected = new InvalidOperationException("aggregate converter failure");
        var binding = CreateBinding(new DelegateConverter(_ => throw expected));
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = first });
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = second });
        var element = new FrameworkElement();
        var failure = Capture(() => element.Style = CreateStyle(binding, true));
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(first.Subscribers).IsEqualTo(0);
        await Assert.That(second.Subscribers).IsEqualTo(0);
    }

    /// <summary>Partial leaf installation retains the registration exception and releases every acquired leaf.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task PartialRegistrationFailureReleasesEarlierChildren()
    {
        var first = new Source { ThrowOnRemove = true };
        var second = new Source { ThrowOnAdd = true, ThrowOnRemove = true };
        var binding = CreateBinding(new DelegateConverter(static values => values[0]));
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = first });
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = second });
        var element = new FrameworkElement();
        var failure = Capture(() => element.Style = CreateStyle(binding, true));
        await Assert.That(failure).IsSameReferenceAs(second.AddFailure);
        await Assert.That(first.Subscribers).IsEqualTo(0);
        await Assert.That(second.Subscribers).IsEqualTo(0);
    }

    /// <summary>Retirement proceeds through every child and captured producer callbacks cannot republish.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task RetirementKeepsFirstFailureAndIgnoresLateCallbacks()
    {
        var first = new Source { Flag = true, ThrowOnRemove = true };
        var second = new Source { Flag = true, ThrowOnRemove = true };
        var binding = CreateBinding(new DelegateConverter(static values => values[0]));
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = first });
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = second });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        var initial = element.Width;
        var late = first.CaptureNotification();
        var failure = Capture(() => element.Style = null);
        late();
        var later = Capture(() => first.Flag = false);
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(failure).IsSameReferenceAs(first.RemoveFailure);
        await Assert.That(first.Subscribers).IsEqualTo(0);
        await Assert.That(second.Subscribers).IsEqualTo(0);
        await Assert.That(later).IsNull();
        await Assert.That(double.IsNaN(element.Width)).IsTrue();
    }

    /// <summary>A failed converter cannot restore an older style over a callback's newer selection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterFailurePreservesNewerStyleSelection()
    {
        var source = new Source { ThrowOnRemove = true };
        var replacementSource = new Source { Flag = true };
        var replacementBinding = CreateBinding(new DelegateConverter(static values => values[0]));
        replacementBinding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = replacementSource });
        var replacement = CreateStyle(replacementBinding, true);
        var element = new FrameworkElement();
        var expected = new InvalidOperationException("superseded converter failure");
        var binding = CreateBinding(new DelegateConverter(_ =>
        {
            element.Style = replacement;
            throw expected;
        }));
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = source });
        var failure = Capture(() => element.Style = CreateStyle(binding, true));
        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(element.Style).IsSameReferenceAs(replacement);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(replacementSource.Subscribers).IsEqualTo(1);
    }

    /// <summary>A producer's removal callback retains its newer style despite a subsequent release failure.</summary>
    /// <param name="clear">Whether the local style is cleared instead of assigned null.</param>
    /// <param name="throwOnRemove">Whether producer removal throws after its callback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task RetirementFailurePreservesNewerStyleSelection(bool clear, bool throwOnRemove)
    {
        var source = new Source { Flag = true, ThrowOnRemove = throwOnRemove };
        var binding = CreateBinding(new DelegateConverter(static values => values[0]));
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = source });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        var replacementSource = new Source { Flag = true };
        var replacementBinding = CreateBinding(new DelegateConverter(static values => values[0]));
        replacementBinding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = replacementSource });
        var replacement = CreateStyle(replacementBinding, true);
        source.Removed = () => element.Style = replacement;
        var late = source.CaptureNotification();
        var failure = Capture(() =>
        {
            if (clear)
            {
                element.ClearValue(FrameworkElement.StyleProperty);
            }
            else
            {
                element.Style = null;
            }
        });
        late();
        await Assert.That(failure).IsSameReferenceAs(throwOnRemove ? source.RemoveFailure : null);
        await Assert.That(element.Style).IsSameReferenceAs(replacement);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(source.Subscribers).IsEqualTo(0);
        await Assert.That(replacementSource.Subscribers).IsEqualTo(1);
    }

    /// <summary>Source changes inside aggregate conversion invalidate the obsolete pass.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterSourceReentryPublishesOnlySettledValue()
    {
        var source = new Source();
        var changed = false;
        var converter = new DelegateConverter(values =>
        {
            if (!changed)
            {
                changed = true;
                source.Flag = true;
            }

            return values[0];
        });
        var binding = CreateBinding(converter);
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = source });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>A converter can replace the style while the old aggregate is being read.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConverterStyleReplacementPreventsObsoleteSetters()
    {
        var source = new Source();
        var element = new FrameworkElement();
        var replace = false;
        var replacement = new Style(typeof(FrameworkElement));
        replacement.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        var converter = new DelegateConverter(values =>
        {
            if (replace)
            {
                replace = false;
                element.Style = replacement;
            }

            return values[0];
        });
        var binding = CreateBinding(converter);
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = source });
        element.Style = CreateStyle(binding, true);
        _ = element.Width;
        replace = true;
        source.Flag = true;
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>An invalid aggregate is rejected before the selected style's subscriptions retire.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InvalidAggregatePreservesExistingStyleAndObservation()
    {
        var source = new Source { Flag = true };
        var original = CreateStyle(new Binding(nameof(Source.Flag)) { Source = source }, true);
        var element = new FrameworkElement { Style = original };
        var initial = element.Width;
        var failure = Capture(() => element.Style = CreateStyle(new MultiBinding(), true));
        await Assert.That(failure).IsTypeOf<InvalidOperationException>();
        await Assert.That(element.Style).IsSameReferenceAs(original);
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(source.Subscribers).IsEqualTo(1);
        source.Flag = false;
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>String literals follow the current observed type and preserve null and sentinel identity.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LiteralConversionFollowsChangingTypesNullAndUnsetValue()
    {
        var source = new Source { Item = 1 };
        var element = new FrameworkElement { Style = CreateStyle(new Binding(nameof(Source.Item)) { Source = source }, "1") };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        source.Item = true;
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
        source.Item = "1";
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        source.Item = null;
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
        source.Item = DependencyProperty.UnsetValue;
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
        source.Item = 1;
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>A failed conversion compares the original string and caches that failure for the observed type.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedLiteralConversionRetainsOriginalStringAndCachesType()
    {
        LiteralConverter.Calls = 0;
        var source = new Source { Item = new LiteralValue() };
        var element = new FrameworkElement { Style = CreateStyle(new Binding(nameof(Source.Item)) { Source = source }, ReadyLiteral) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        source.Item = new LiteralValue();
        source.Item = null;
        source.Item = new LiteralValue();
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(LiteralConverter.Calls).IsEqualTo(1);
        source.Item = 1;
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
        source.Item = new LiteralValue();
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(LiteralConverter.Calls).IsEqualTo(RepeatedTypeConversionCount);
    }

    /// <summary>Setter validation callbacks replace the binding and value before the compiled snapshot is captured.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SetterSealingCallbackUpdatesCompiledBindingAndValue()
    {
        Action? validate = null;
        var property = DependencyProperty.RegisterAttached($"DataTriggerSnapshot{Guid.NewGuid():N}", typeof(double), typeof(DataTriggerBindingTests), new(0D), _ =>
        {
            validate?.Invoke();
            return true;
        });
        var source = new Source { Flag = true };
        var binding = new Binding(nameof(Source.Flag)) { Source = source };
        var trigger = new DataTrigger { Binding = new Binding("Missing"), Value = false };
        trigger.Setters.Add(new Setter(property, ActiveWidth));
        validate = () =>
        {
            validate = null;
            trigger.Binding = binding;
            trigger.Value = true;
        };
        var style = new Style(typeof(FrameworkElement));
        style.Triggers.Add(trigger);
        style.Seal();
        var element = new FrameworkElement { Style = style };
        await Assert.That(element.GetValue(property)).IsEqualTo((object)ActiveWidth);
        source.Flag = false;
        await Assert.That(element.GetValue(property)).IsEqualTo((object)0D);
    }

    /// <summary>Value freezing callbacks contribute their final binding and value to the compiled condition.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ValueFreezingCallbackUpdatesCompiledBindingAndValue()
    {
        var source = new Source { Flag = true };
        var binding = new Binding(nameof(Source.Flag)) { Source = source };
        var value = new CallbackValue();
        var trigger = new DataTrigger { Binding = new Binding("Missing"), Value = value };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
        value.OnFreeze = () =>
        {
            trigger.Binding = binding;
            trigger.Value = true;
        };
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        style.Triggers.Add(trigger);
        var element = new FrameworkElement { Style = style };
        await Assert.That(value.IsFrozen).IsTrue();
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        source.Flag = false;
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>Creates an aggregate with an actual application converter.</summary>
    /// <param name="converter">The application converter.</param>
    /// <returns>The aggregate definition.</returns>
    private static MultiBinding CreateBinding(IMultiValueConverter converter) => new() { Converter = converter };

    /// <summary>Creates an ordinary style and a single DataTrigger using a BindingBase.</summary>
    /// <param name="binding">The aggregate condition binding.</param>
    /// <param name="expected">The condition value.</param>
    /// <returns>The style definition.</returns>
    private static Style CreateStyle(BindingBase binding, object? expected)
    {
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        var trigger = new DataTrigger { Binding = binding, Value = expected };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
        style.Triggers.Add(trigger);
        return style;
    }

    /// <summary>Captures the original exception from a real operation.</summary>
    /// <param name="action">The operation.</param>
    /// <returns>The original failure or null.</returns>
    private static Exception? Capture(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }

    /// <summary>Records failed literal conversions reached through TypeDescriptor.</summary>
    public sealed class LiteralConverter : TypeConverter
    {
        /// <summary>Gets or sets the conversion call count.</summary>
        public static int Calls { get; set; }

        /// <inheritdoc/>
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string);

        /// <inheritdoc/>
        public override object? ConvertFrom(ITypeDescriptorContext? context, System.Globalization.CultureInfo? culture, object value)
        {
            Calls++;
            throw new FormatException("Keep the original trigger literal.");
        }
    }

    /// <summary>Invokes the application conversion delegate through the actual MultiBinding pipeline.</summary>
    /// <param name="convert">The application conversion.</param>
    private sealed class DelegateConverter(Func<object?[], object?> convert) : IMultiValueConverter
    {
        /// <summary>Gets or sets an optional assertion hook for the actual converter target type.</summary>
        public Action<Type>? TargetType { get; set; }

        /// <inheritdoc/>
        public object? Convert(object[] values, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            TargetType?.Invoke(targetType);
            return convert(values);
        }

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Exposes original-string equality after its converter rejects the literal.</summary>
    [TypeConverter(typeof(LiteralConverter))]
    private sealed class LiteralValue
    {
        /// <inheritdoc/>
        public override bool Equals(object? obj) => obj is string text && text == ReadyLiteral;

        /// <inheritdoc/>
        public override int GetHashCode() => StringComparer.Ordinal.GetHashCode(ReadyLiteral);
    }

    /// <summary>Runs application code while the trigger value is frozen.</summary>
    private sealed class CallbackValue : Freezable
    {
        /// <summary>Gets or sets the freeze callback.</summary>
        internal Action? OnFreeze { get; set; }

        /// <inheritdoc/>
        protected override Freezable CreateInstanceCore() => new CallbackValue();

        /// <inheritdoc/>
        protected override bool FreezeCore(bool isChecking)
        {
            if (isChecking)
            {
                return true;
            }

            OnFreeze?.Invoke();
            return true;
        }
    }

    /// <summary>Supplies actual event registrations, notification snapshots and independent producer failures.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <summary>Retains the actual producer event handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _handlers += value;
                Subscribers++;
                if (!ThrowOnAdd)
                {
                    return;
                }

                throw AddFailure;
            }
            remove
            {
                _handlers -= value;
                Subscribers--;
                Removed?.Invoke();
                if (!ThrowOnRemove)
                {
                    return;
                }

                throw RemoveFailure;
            }
        }

        /// <summary>Gets or sets a callback invoked by actual producer removal.</summary>
        public Action? Removed { get; set; }

        /// <summary>Gets the exact registration failure.</summary>
        public Exception AddFailure { get; } = new InvalidOperationException("actual aggregate leaf registration failure");

        /// <summary>Gets the exact removal failure.</summary>
        public Exception RemoveFailure { get; } = new InvalidOperationException("actual aggregate leaf removal failure");

        /// <summary>Gets or sets whether actual registration throws after acquisition.</summary>
        public bool ThrowOnAdd { get; set; }

        /// <summary>Gets or sets whether actual removal throws after release.</summary>
        public bool ThrowOnRemove { get; set; }

        /// <summary>Gets the count of actual producer subscriptions.</summary>
        public int Subscribers { get; private set; }

        /// <summary>Gets or sets the source value for child transfer tests.</summary>
        public object? Item
        {
            get => field;
            set
            {
                field = value;
                _handlers?.Invoke(this, new(nameof(Item)));
            }
        }

        /// <summary>Gets or sets the observed condition value.</summary>
        public bool Flag
        {
            get => field;
            set
            {
                field = value;
                _handlers?.Invoke(this, new(nameof(Flag)));
            }
        }

        /// <summary>Captures actual registered callbacks before retirement.</summary>
        /// <returns>A callback invoking the producer's retained notification snapshot.</returns>
        public Action CaptureNotification()
        {
            var captured = _handlers;
            return () => captured?.Invoke(this, new(nameof(Flag)));
        }
    }
}
