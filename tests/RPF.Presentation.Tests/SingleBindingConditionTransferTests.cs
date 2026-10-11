// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Presentation.Tests;

/// <summary>Verifies untargeted single-binding transfers through actual trigger observations.</summary>
[NotInParallel]
public sealed class SingleBindingConditionTransferTests
{
    /// <summary>The width supplied by the ordinary style.</summary>
    private const double OrdinaryWidth = 20;

    /// <summary>The width supplied by the active condition.</summary>
    private const double ActiveWidth = 40;

    /// <summary>Missing paths skip user conversion and transfer the fallback or object default.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <param name="fallback">Whether a fallback is declared.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task MissingPathTransfersFallbackOrNull(bool multi, bool fallback)
    {
        var calls = 0;
        var source = new Source();
        var binding = new Binding("Unavailable")
        {
            Source = source,
            FallbackValue = fallback ? true : DependencyProperty.UnsetValue,
            TargetNullValue = false,
            Converter = new Converter(_ =>
            {
                calls++;
                return false;
            }),
        };
        var element = new FrameworkElement { Style = CreateStyle(binding, fallback ? true : null, multi) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(calls).IsEqualTo(0);
    }

    /// <summary>Source UnsetValue skips conversion during live changes and uses fallback.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task LiveSourceUnsetValueSkipsConverter(bool multi)
    {
        var calls = 0;
        var source = new Source { Item = false };
        var binding = CreateBinding(source, new Converter(value =>
        {
            calls++;
            return value;
        }));
        binding.FallbackValue = true;
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multi) };
        var initial = element.Width;
        var before = calls;
        source.Item = DependencyProperty.UnsetValue;
        await Assert.That(initial).IsEqualTo(OrdinaryWidth);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(calls).IsEqualTo(before);
    }

    /// <summary>Without a converter a raw DoNothing retains the initial object default.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RawDoNothingWithoutConverterRetainsNull(bool multi)
    {
        var binding = CreateBinding(new Source { Item = Binding.DoNothing }, null);
        var element = new FrameworkElement { Style = CreateStyle(binding, null, multi) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>A converter's UnsetValue transfers fallback without subsequently applying TargetNullValue.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConverterUnsetValueTransfersNullFallback(bool multi)
    {
        var source = new Source { Item = true };
        var binding = CreateBinding(source, new Converter(static _ => DependencyProperty.UnsetValue));
        binding.FallbackValue = null;
        binding.TargetNullValue = false;
        var element = new FrameworkElement { Style = CreateStyle(binding, null, multi) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Initial and later DoNothing retain the current fallback or successfully transferred value.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <param name="fallback">Whether an initial fallback is supplied.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task DoNothingRetainsInitialAndTransferredValues(bool multi, bool fallback)
    {
        var source = new Source { Item = Binding.DoNothing };
        var binding = CreateBinding(source, new Converter(static value => value));
        binding.FallbackValue = fallback ? true : DependencyProperty.UnsetValue;
        var element = new FrameworkElement { Style = CreateStyle(binding, fallback ? true : null, multi) };
        var initial = element.Width;
        source.Item = false;
        var changed = element.Width;
        source.Item = Binding.DoNothing;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(changed).IsEqualTo(OrdinaryWidth);
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>DoNothing supplied by null replacement retains the current transfer before fallback handling.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NullReplacementDoNothingRetainsValue(bool multi)
    {
        var source = new Source();
        var binding = CreateBinding(source, null);
        binding.FallbackValue = true;
        binding.TargetNullValue = Binding.DoNothing;
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multi) };
        var initial = element.Width;
        source.Item = false;
        source.Item = null;
        await Assert.That(initial).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>Explicit fallback DoNothing is transferred after the no-transfer sentinel check.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ExplicitFallbackDoNothingIsTransferred(bool multi)
    {
        var binding = new Binding("Unavailable") { Source = new Source(), FallbackValue = Binding.DoNothing };
        var element = new FrameworkElement { Style = CreateStyle(binding, Binding.DoNothing, multi) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>A real source DoNothing reaches an explicit converter before sentinel processing.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task RawDoNothingReachesUserConverter(bool multi)
    {
        var source = new Source { Item = Binding.DoNothing };
        var binding = CreateBinding(source, new Converter(static value => ReferenceEquals(value, Binding.DoNothing)));
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multi) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Null, database null and SQL null use TargetNullValue on source and converter paths.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <param name="converted">Whether the null comes from user conversion.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false, false)]
    [Arguments(false, true)]
    [Arguments(true, false)]
    [Arguments(true, true)]
    public async Task AllNullKindsUseTargetNullValue(bool multi, bool converted)
    {
        var source = new Source();
        var binding = CreateBinding(source, converted ? new Converter(static value => value) : null);
        binding.TargetNullValue = true;
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multi) };
        var clrNull = element.Width;
        source.Item = DBNull.Value;
        var databaseNull = element.Width;
        source.Item = System.Data.SqlTypes.SqlString.Null;
        var sqlNull = element.Width;
        source.Item = new ConvertibleDatabaseNull();
        await Assert.That(clrNull).IsEqualTo(ActiveWidth);
        await Assert.That(databaseNull).IsEqualTo(ActiveWidth);
        await Assert.That(sqlNull).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Without TargetNullValue only unconverted DBNull uses fallback; SQL null remains an object.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task DatabaseNullWithoutConverterUsesFallback(bool multi)
    {
        var source = new Source { Item = DBNull.Value };
        var binding = CreateBinding(source, null);
        binding.FallbackValue = true;
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multi) };
        var databaseNull = element.Width;
        source.Item = System.Data.SqlTypes.SqlString.Null;
        await Assert.That(databaseNull).IsEqualTo(ActiveWidth);
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
    }

    /// <summary>An explicit user converter preserves DBNull when no TargetNullValue is supplied.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UserConverterPreservesDatabaseNull(bool multi)
    {
        var source = new Source { Item = DBNull.Value };
        var binding = CreateBinding(source, new Converter(static value => value));
        binding.FallbackValue = false;
        var element = new FrameworkElement { Style = CreateStyle(binding, DBNull.Value, multi) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Object condition transfers ignore even malformed string formats and receive object target type.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ObjectTargetIgnoresStringFormat(bool multi)
    {
        var converter = new Converter(static value => value);
        var binding = CreateBinding(new Source { Item = true }, converter);
        binding.StringFormat = "{invalid";
        var element = new FrameworkElement { Style = CreateStyle(binding, true, multi) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
        await Assert.That(converter.TargetType).IsEqualTo(typeof(object));
    }

    /// <summary>Unrelated condition refreshes consume the cached transfer without rerunning application conversion.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnrelatedPropertyRefreshUsesCachedTransfer(bool multi)
    {
        var calls = 0;
        var source = new Source { Item = false };
        var binding = CreateBinding(source, new Converter(value =>
        {
            calls++;
            return value;
        }));
        var style = CreateStyle(binding, true, multi);
        var trigger = new Trigger { Property = FrameworkElement.HeightProperty, Value = ActiveWidth };
        trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        style.Triggers.Add(trigger);
        var element = new FrameworkElement { Style = style };
        var initial = calls;
        element.Height = ActiveWidth;
        var refreshed = calls;
        source.Item = true;
        await Assert.That(refreshed).IsEqualTo(initial);
        await Assert.That(calls).IsEqualTo(initial + 1);
    }

    /// <summary>Application conversion changing its real producer settles before condition publication.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task SourceReentryPublishesSettledTransfer(bool multi)
    {
        var source = new Source { Item = false };
        var converter = new Converter(value =>
        {
            if (Equals(value, false))
            {
                source.Item = true;
            }

            return value;
        });
        var element = new FrameworkElement { Style = CreateStyle(CreateBinding(source, converter), true, multi) };
        await Assert.That(element.Width).IsEqualTo(ActiveWidth);
    }

    /// <summary>Replacing the style from conversion retires the old producer and prevents obsolete setters.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConverterReplacementRetiresOldObservation(bool multi)
    {
        var source = new Source { Item = false };
        var element = new FrameworkElement();
        var replacement = CreateStyle(CreateBinding(new Source { Item = false }, null), true, multi);
        var converter = new Converter(value =>
        {
            if (Equals(value, true))
            {
                element.Style = replacement;
            }

            return value;
        });
        element.Style = CreateStyle(CreateBinding(source, converter), true, multi);
        var late = source.CaptureNotification();
        source.Item = true;
        late();
        await Assert.That(element.Style).IsSameReferenceAs(replacement);
        await Assert.That(element.Width).IsEqualTo(OrdinaryWidth);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Converter errors preserve their identity when retiring the actual producer also fails.</summary>
    /// <param name="multi">Whether to use a MultiDataTrigger condition.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ConverterFailureSurvivesProducerReleaseFailure(bool multi)
    {
        var expected = new InvalidOperationException("single converter failure");
        var source = new Source { ThrowOnRemove = true };
        var binding = CreateBinding(source, new Converter(_ => throw expected));
        Exception? failure = null;
        try
        {
            _ = new FrameworkElement { Style = CreateStyle(binding, true, multi) };
        }
        catch (Exception exception)
        {
            failure = exception;
        }

        await Assert.That(failure).IsSameReferenceAs(expected);
        await Assert.That(source.Subscribers).IsEqualTo(0);
    }

    /// <summary>Creates a single definition observing an actual producer.</summary>
    /// <param name="source">The observable source.</param>
    /// <param name="converter">The optional user converter.</param>
    /// <returns>The condition definition.</returns>
    private static Binding CreateBinding(Source source, IValueConverter? converter) => new(nameof(Source.Item)) { Source = source, Converter = converter };

    /// <summary>Creates a style using either supported single-binding condition owner.</summary>
    /// <param name="binding">The single binding definition.</param>
    /// <param name="expected">The expected transferred value.</param>
    /// <param name="multi">Whether to create a MultiDataTrigger.</param>
    /// <returns>The populated style.</returns>
    private static Style CreateStyle(Binding binding, object? expected, bool multi)
    {
        var style = new Style(typeof(FrameworkElement));
        style.Setters.Add(new Setter(FrameworkElement.WidthProperty, OrdinaryWidth));
        if (multi)
        {
            var trigger = new MultiDataTrigger();
            trigger.Conditions.Add(new Condition { Binding = binding, Value = expected });
            trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
            style.Triggers.Add(trigger);
        }
        else
        {
            var trigger = new DataTrigger { Binding = binding, Value = expected };
            trigger.Setters.Add(new Setter(FrameworkElement.WidthProperty, ActiveWidth));
            style.Triggers.Add(trigger);
        }

        return style;
    }

    /// <summary>Runs real application conversion through the condition pipeline.</summary>
    /// <param name="convert">The application callback.</param>
    private sealed class Converter(Func<object?, object?> convert) : IValueConverter
    {
        /// <summary>Gets the target type supplied by the binding pipeline.</summary>
        public Type? TargetType { get; private set; }

        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture)
        {
            TargetType = targetType;
            return convert(value)!;
        }

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Reports database null through the canonical convertible contract.</summary>
    private sealed class ConvertibleDatabaseNull : IConvertible
    {
        /// <inheritdoc/>
        TypeCode IConvertible.GetTypeCode() => TypeCode.DBNull;

        /// <inheritdoc/>
        bool IConvertible.ToBoolean(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        byte IConvertible.ToByte(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        char IConvertible.ToChar(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        DateTime IConvertible.ToDateTime(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        decimal IConvertible.ToDecimal(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        double IConvertible.ToDouble(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        short IConvertible.ToInt16(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        int IConvertible.ToInt32(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        long IConvertible.ToInt64(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        sbyte IConvertible.ToSByte(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        float IConvertible.ToSingle(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        string IConvertible.ToString(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        object IConvertible.ToType(Type conversionType, IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        ushort IConvertible.ToUInt16(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        uint IConvertible.ToUInt32(IFormatProvider? provider) => throw new NotSupportedException();

        /// <inheritdoc/>
        ulong IConvertible.ToUInt64(IFormatProvider? provider) => throw new NotSupportedException();
    }

    /// <summary>Exposes actual registrations and notification snapshots for lifecycle assertions.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <summary>Retains the registered application handlers.</summary>
        private PropertyChangedEventHandler? _handlers;

        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged
        {
            add
            {
                _handlers += value;
                Subscribers++;
            }
            remove
            {
                _handlers -= value;
                Subscribers--;
                CompleteRemoval();
            }
        }

        /// <summary>Gets or sets whether release fails after removing the actual handler.</summary>
        public bool ThrowOnRemove { get; set; }

        /// <summary>Gets the number of actual producer registrations.</summary>
        public int Subscribers { get; private set; }

        /// <summary>Gets or sets the observed object, including source sentinel values.</summary>
        public object? Item
        {
            get => field;
            set
            {
                field = value;
                _handlers?.Invoke(this, new(nameof(Item)));
            }
        }

        /// <summary>Captures the producer's actual callbacks before observation retirement.</summary>
        /// <returns>A callback invoking the registered snapshot.</returns>
        public Action CaptureNotification()
        {
            var captured = _handlers;
            return () => captured?.Invoke(this, new(nameof(Item)));
        }

        /// <summary>Raises the producer's configured removal failure after releasing its handler.</summary>
        private void CompleteRemoval()
        {
            if (!ThrowOnRemove)
            {
                return;
            }

            throw new InvalidOperationException("actual single producer removal failure");
        }
    }
}
