// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies real aggregate observations used by MultiDataTrigger conditions.</summary>
[NotInParallel]
public sealed class MultiBindingConditionTests
{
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

    /// <summary>ElementName and RelativeSource Self use the actual condition owner's name scope and properties.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ElementNameAndRelativeSourceRetainRealTargetContext()
    {
        var source = new Border { Height = ActiveWidth };
        var element = new FrameworkElement { Height = ActiveWidth };
        var scope = new NameScope();
        NameScope.SetNameScope(element, scope);
        scope.RegisterName(nameof(source), source);
        var binding = CreateBinding(new DelegateConverter(static values => Equals(values[0], values[1])));
        binding.Bindings.Add(new Binding(nameof(FrameworkElement.Height)) { ElementName = nameof(source) });
        binding.Bindings.Add(new Binding(nameof(FrameworkElement.Height)) { RelativeSource = RelativeSource.Self });
        element.Style = CreateStyle(binding, true);
        var initial = element.Width;
        source.Height = OrdinaryWidth;
        var restored = element.Width;
        element.Height = OrdinaryWidth;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(restored).IsEqualTo(OrdinaryWidth);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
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

    /// <summary>Child fallback and TargetNullValue are transferred before the real parent converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildTransferPoliciesFeedAggregateConverter()
    {
        var binding = CreateBinding(new DelegateConverter(static values => Equals(values[0], true) && Equals(values[1], true)));
        binding.Bindings.Add(new Binding("Unavailable") { Source = new Source(), FallbackValue = true });
        binding.Bindings.Add(new Binding(nameof(Source.Item)) { Source = new Source(), TargetNullValue = true });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>A condition converter may combine an empty canonical child collection.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task EmptyChildCollectionReachesConverter()
    {
        var binding = CreateBinding(new DelegateConverter(static values => values.Length == 0));
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>An unavailable child preserves UnsetValue for its aggregate converter.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task MissingChildWithoutFallbackPreservesUnsetValue()
    {
        var binding = CreateBinding(new DelegateConverter(static values => ReferenceEquals(values[0], DependencyProperty.UnsetValue)));
        binding.Bindings.Add(new Binding("Unavailable") { Source = new Source() });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>A child's converter failure preserves UnsetValue without applying TargetNullValue.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ChildConverterUnsetValueRemainsDistinctFromNull()
    {
        var source = new Source { Flag = true };
        var binding = CreateBinding(new DelegateConverter(static values => ReferenceEquals(values[0], DependencyProperty.UnsetValue)));
        binding.Bindings.Add(new Binding(nameof(Source.Flag))
        {
            Source = source,
            Converter = new DelegateValueConverter(static value => Equals(value, true) ? DependencyProperty.UnsetValue : false),
            TargetNullValue = true,
        });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        var initial = element.Width;
        source.Flag = false;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>A child's initial DoNothing retains the collection-member fallback or UnsetValue.</summary>
    /// <param name="fallback">Whether the child declares a fallback.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InitialChildDoNothingPreservesFallback(bool fallback)
    {
        var binding = CreateBinding(new DelegateConverter(values => fallback ? Equals(values[0], true) : ReferenceEquals(values[0], DependencyProperty.UnsetValue)));
        binding.Bindings.Add(new Binding(nameof(Source.Flag))
        {
            Source = new Source(),
            Converter = new DelegateValueConverter(static _ => Binding.DoNothing),
            FallbackValue = fallback ? true : DependencyProperty.UnsetValue,
        });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>An initial aggregate DoNothing exposes the untargeted binding fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task InitialAggregateDoNothingPreservesFallback()
    {
        var binding = CreateBinding(new DelegateConverter(static _ => Binding.DoNothing));
        binding.FallbackValue = true;
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Database and SQL null values use the parent's TargetNullValue during live transfer.</summary>
    /// <param name="sql">Whether conversion produces a SQL null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task AggregateDatabaseNullUsesTargetNullValue(bool sql)
    {
        object nullValue = sql ? System.Data.SqlTypes.SqlString.Null : DBNull.Value;
        var source = new Source { Flag = true };
        var binding = CreateBinding(new DelegateConverter(values => Equals(values[0], true) ? nullValue : false));
        binding.TargetNullValue = true;
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = source });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        var initial = element.Width;
        source.Flag = false;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>Database and SQL child values apply TargetNullValue before aggregate conversion.</summary>
    /// <param name="sql">Whether the child converter produces a SQL null.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ChildDatabaseNullUsesTargetNullValue(bool sql)
    {
        object nullValue = sql ? System.Data.SqlTypes.SqlString.Null : DBNull.Value;
        var source = new Source { Flag = true };
        var binding = CreateBinding(new DelegateConverter(static values => Equals(values[0], true)));
        binding.Bindings.Add(new Binding(nameof(Source.Flag))
        {
            Source = source,
            Converter = new DelegateValueConverter(value => Equals(value, true) ? nullValue : false),
            TargetNullValue = true,
        });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        var initial = element.Width;
        source.Flag = false;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>Condition bindings have an object target, so declared StringFormat does not alter values.</summary>
    /// <param name="format">The ineffective declared format.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("formatted {0}")]
    [Arguments("{invalid")]
    public async Task StringFormatIsIneffectiveForObjectConditionTarget(string format)
    {
        Type? targetType = null;
        var converter = new DelegateConverter(static values => values[0]);
        converter.TargetType = value => targetType = value;
        var binding = CreateBinding(converter);
        binding.StringFormat = format;
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = new Source { Flag = true } });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(targetType).IsEqualTo(typeof(object));
    }

    /// <summary>A format-only object binding keeps its initial fallback because no string transfer applies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FormatOnlyConditionRetainsFallback()
    {
        var binding = new MultiBinding { StringFormat = "{0}", FallbackValue = true };
        binding.Bindings.Add(new Binding(nameof(Source.Flag)) { Source = new Source() });
        var element = new FrameworkElement { Style = CreateStyle(binding, true) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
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

    /// <summary>Creates an aggregate with an actual application converter.</summary>
    /// <param name="converter">The application converter.</param>
    /// <returns>The aggregate definition.</returns>
    private static MultiBinding CreateBinding(IMultiValueConverter converter) => new() { Converter = converter };

    /// <summary>Creates an ordinary style and a MultiDataTrigger using the aggregate as a BindingBase.</summary>
    /// <param name="binding">The aggregate condition binding.</param>
    /// <param name="expected">The condition value.</param>
    /// <returns>The style definition.</returns>
    private static Style CreateStyle(BindingBase binding, object? expected)
    {
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        var trigger = new MultiDataTrigger();
        trigger.Conditions.Add(new Condition { Binding = binding, Value = expected });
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

    /// <summary>Invokes application child conversion through the actual leaf binding pipeline.</summary>
    /// <param name="convert">The application conversion.</param>
    private sealed class DelegateValueConverter(Func<object?, object?> convert) : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => convert(value)!;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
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

        /// <summary>Gets a null source value for child transfer tests.</summary>
        public object? Item => null;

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
