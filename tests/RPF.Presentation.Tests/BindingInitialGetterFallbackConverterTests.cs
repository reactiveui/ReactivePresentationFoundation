// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Security;

namespace RPF.Presentation.Tests;

/// <summary>Checks conversion of a pending fallback after a critical initial source read.</summary>
[NotInParallel]
public sealed class BindingInitialGetterFallbackConverterTests
{
    /// <summary>The string fallback.</summary>
    private const string Fallback = "fallback";

    /// <summary>The converted fallback marker.</summary>
    private const string ConvertedFallback = "converted:fallback";

    /// <summary>The converted source marker.</summary>
    private const string ConvertedSource = "converted:source";

    /// <summary>The expected input sequence after source recovery.</summary>
    private const string FallbackAndSource = "fallback,source";

    /// <summary>The target metadata default marker.</summary>
    private const string DefaultValueText = "default";

    /// <summary>The synthetic getter error message.</summary>
    private const string GetterMessage = "getter";

    /// <summary>Conversion occurs only on invalidation; a recovered source value is converted before it is published.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ConversionIsDeferredUntilInvalidationAndRecoveryIsCached()
    {
        var target = new Target();
        var source = new Source();
        ValueConverter.Reset();
        await Assert.That(() => Bind(target, source)).Throws<TargetInvocationException>();
        var expression = BindingOperations.GetBindingExpression(target, Target.ValueProperty)!;
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(target.Value.Text).IsEqualTo(DefaultValueText);
        await Assert.That(ValueConverter.Inputs.Count).IsEqualTo(0);

        target.InvalidateProperty(Target.ValueProperty);
        await Assert.That(target.Value.Text).IsEqualTo(ConvertedFallback);
        await Assert.That(string.Join(",", ValueConverter.Inputs)).IsEqualTo(Fallback);

        source.ThrowOnRead = false;
        expression.UpdateTarget();
        await Assert.That(target.Value.Text).IsEqualTo(ConvertedFallback);
        await Assert.That(string.Join(",", ValueConverter.Inputs)).IsEqualTo(FallbackAndSource);
        target.InvalidateProperty(Target.ValueProperty);
        target.InvalidateProperty(Target.ValueProperty);
        await Assert.That(target.Value.Text).IsEqualTo(ConvertedSource);
        await Assert.That(string.Join(",", ValueConverter.Inputs)).IsEqualTo(FallbackAndSource);
    }

    /// <summary>A fallback conversion may edit the target, but the pending converted fallback still wins.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantCurrentValueIsReplacedByConvertedFallback()
    {
        var target = new Target();
        var source = new Source();
        ValueConverter.Reset();
        await Assert.That(() => Bind(target, source)).Throws<TargetInvocationException>();
        ValueConverter.OnConvert = () => target.SetCurrentValue(Target.ValueProperty, new Value("edited"));

        target.InvalidateProperty(Target.ValueProperty);

        await Assert.That(target.Value.Text).IsEqualTo(ConvertedFallback);
        await Assert.That(string.Join(",", target.Changes)).IsEqualTo("default->edited,default->converted:fallback");
        ValueConverter.Reset();
    }

    /// <summary>Fallback converter exceptions are swallowed and are not retried by later invalidation.</summary>
    /// <param name="critical">Whether conversion throws a critical exception.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FailedFallbackConversionIsNotRetried(bool critical)
    {
        var target = new Target();
        var source = new Source();
        ValueConverter.Reset();
        await Assert.That(() => Bind(target, source)).Throws<TargetInvocationException>();
        ValueConverter.OnConvert = () => throw (critical ? new SecurityException("conversion") : new InvalidOperationException("conversion"));

        target.InvalidateProperty(Target.ValueProperty);
        target.InvalidateProperty(Target.ValueProperty);

        await Assert.That(target.Value.Text).IsEqualTo(DefaultValueText);
        await Assert.That(string.Join(",", ValueConverter.Inputs)).IsEqualTo(Fallback);
        ValueConverter.Reset();
    }

    /// <summary>A nested successful fallback publication is reverted when the outer conversion fails.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedInvalidationThenCriticalConversionFailureRestoresDefault()
    {
        var target = new Target();
        var source = new Source();
        ValueConverter.Reset();
        await Assert.That(() => Bind(target, source)).Throws<TargetInvocationException>();
        var expression = BindingOperations.GetBindingExpression(target, Target.ValueProperty)!;
        ValueConverter.OnConvert = () =>
        {
            ValueConverter.OnConvert = null;
            target.InvalidateProperty(Target.ValueProperty);
            throw new SecurityException("outer conversion");
        };

        target.InvalidateProperty(Target.ValueProperty);

        await Assert.That(target.Value.Text).IsEqualTo(DefaultValueText);
        await Assert.That(string.Join(",", target.Changes)).IsEqualTo("default->converted:fallback");
        await Assert.That(string.Join(",", ValueConverter.Inputs)).IsEqualTo("fallback,fallback");
        source.ThrowOnRead = false;
        expression.UpdateTarget();
        target.InvalidateProperty(Target.ValueProperty);
        await Assert.That(target.Value.Text).IsEqualTo(ConvertedSource);
        ValueConverter.Reset();
    }

    /// <summary>Nested fallback invalidations each publish their captured original history.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedInvalidationsPublishBothFallbackValues()
    {
        var target = new Target();
        var source = new Source();
        ValueConverter.Reset();
        await Assert.That(() => Bind(target, source)).Throws<TargetInvocationException>();
        ValueConverter.OnConvert = () =>
        {
            ValueConverter.OnConvert = null;
            target.InvalidateProperty(Target.ValueProperty);
        };

        target.InvalidateProperty(Target.ValueProperty);

        await Assert.That(target.Value.Text).IsEqualTo(ConvertedFallback);
        await Assert.That(string.Join(",", ValueConverter.Inputs)).IsEqualTo("fallback,fallback");
        await Assert.That(string.Join(",", target.Changes)).IsEqualTo("default->converted:fallback,default->converted:fallback");
        ValueConverter.Reset();
    }

    /// <summary>A nested source refresh is superseded by the outer prepared fallback.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NestedTargetRefreshIsSupersededByFallback()
    {
        var target = new Target();
        var source = new Source();
        ValueConverter.Reset();
        await Assert.That(() => Bind(target, source)).Throws<TargetInvocationException>();
        var expression = BindingOperations.GetBindingExpression(target, Target.ValueProperty)!;
        source.ThrowOnRead = false;
        ValueConverter.OnConvert = () =>
        {
            ValueConverter.OnConvert = null;
            expression.UpdateTarget();
        };

        target.InvalidateProperty(Target.ValueProperty);

        await Assert.That(target.Value.Text).IsEqualTo(ConvertedFallback);
        await Assert.That(string.Join(",", ValueConverter.Inputs)).IsEqualTo(FallbackAndSource);
        expression.UpdateTarget();
        target.InvalidateProperty(Target.ValueProperty);
        await Assert.That(target.Value.Text).IsEqualTo(ConvertedSource);
        ValueConverter.Reset();
    }

    /// <summary>The pending fallback can publish after its converter replaces the binding reentrantly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantReplacementDetachesOriginalButPendingFallbackPublishes()
    {
        var target = new Target();
        var source = new Source();
        ValueConverter.Reset();
        await Assert.That(() => Bind(target, source)).Throws<TargetInvocationException>();
        var original = BindingOperations.GetBindingExpression(target, Target.ValueProperty)!;
        var replacementSource = new Source { ThrowOnRead = false };
        BindingExpressionBase? replacement = null;
        ValueConverter.OnConvert = () =>
        {
            ValueConverter.OnConvert = null;
            replacement = Bind(target, replacementSource);
        };

        target.InvalidateProperty(Target.ValueProperty);

        await Assert.That(target.Value.Text).IsEqualTo(ConvertedFallback);
        await Assert.That(string.Join(",", ValueConverter.Inputs)).IsEqualTo(FallbackAndSource);
        await Assert.That(string.Join(",", target.Changes)).IsEqualTo("default->converted:source,default->converted:fallback");
        await Assert.That(BindingOperations.GetBindingExpression(target, Target.ValueProperty)).IsSameReferenceAs(original);
        await Assert.That(original.Status).IsEqualTo(BindingStatus.Detached);
        await Assert.That(replacement).IsNotNull();
        await Assert.That(replacement!.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(target.ReadLocalValue(Target.ValueProperty)).IsSameReferenceAs(original);
        var valueSource = DependencyPropertyHelper.GetValueSource(target, Target.ValueProperty);
        await Assert.That(valueSource.BaseValueSource).IsEqualTo(BaseValueSource.Local);
        await Assert.That(valueSource.IsExpression).IsTrue();
        await Assert.That(valueSource.IsCurrent).IsFalse();
        await Assert.That(original.UpdateTarget).Throws<InvalidOperationException>();
        ValueConverter.Reset();
    }

    /// <summary>The pending fallback restores the detached expression identity after a nested local removal.</summary>
    /// <param name="assignValue">Whether to replace the binding with a local value instead of clearing it.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ReentrantLocalRemovalRestoresDetachedExpression(bool assignValue)
    {
        var target = new Target();
        var source = new Source();
        ValueConverter.Reset();
        await Assert.That(() => Bind(target, source)).Throws<TargetInvocationException>();
        var original = BindingOperations.GetBindingExpression(target, Target.ValueProperty)!;
        ValueConverter.OnConvert = () =>
        {
            ValueConverter.OnConvert = null;
            if (assignValue)
            {
                target.SetValue(Target.ValueProperty, new Value("edited"));
            }
            else
            {
                BindingOperations.ClearBinding(target, Target.ValueProperty);
            }
        };

        target.InvalidateProperty(Target.ValueProperty);

        await Assert.That(target.Value.Text).IsEqualTo(ConvertedFallback);
        await Assert.That(target.ReadLocalValue(Target.ValueProperty)).IsSameReferenceAs(original);
        await Assert.That(BindingOperations.GetBindingExpression(target, Target.ValueProperty)).IsSameReferenceAs(original);
        await Assert.That(original.Status).IsEqualTo(BindingStatus.Detached);
        var valueSource = DependencyPropertyHelper.GetValueSource(target, Target.ValueProperty);
        await Assert.That(valueSource.BaseValueSource).IsEqualTo(BaseValueSource.Local);
        await Assert.That(valueSource.IsExpression).IsTrue();
        await Assert.That(valueSource.IsCurrent).IsFalse();
        target.InvalidateProperty(Target.ValueProperty);
        await Assert.That(target.Value.Text).IsEqualTo(ConvertedFallback);
        var retainedSource = DependencyPropertyHelper.GetValueSource(target, Target.ValueProperty);
        await Assert.That(retainedSource.BaseValueSource).IsEqualTo(BaseValueSource.Local);
        await Assert.That(retainedSource.IsExpression).IsTrue();
        await Assert.That(target.ReadLocalValue(Target.ValueProperty)).IsSameReferenceAs(original);
        ValueConverter.Reset();
    }

    /// <summary>A critical failure constructing the deferred fallback converter propagates as a reflection exception.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CriticalFallbackConverterConstructorFailurePropagates()
    {
        var target = new Target();
        var source = new ConstructorFailureSource();
        await Assert.That(() => BindingOperations.SetBinding(target, Target.ConstructorValueProperty, new Binding(nameof(ConstructorFailureSource.Text))
        {
            Source = source,
            FallbackValue = Fallback,
        })).Throws<TargetInvocationException>();
        var expression = BindingOperations.GetBindingExpression(target, Target.ConstructorValueProperty)!;
        var failure = await Assert.That(() => target.InvalidateProperty(Target.ConstructorValueProperty)).Throws<TargetInvocationException>();
        await Assert.That(failure!.InnerException).IsTypeOf<SecurityException>();
        await Assert.That(target.GetValue(Target.ConstructorValueProperty)).IsNull();
        source.ThrowOnRead = false;
        expression.UpdateTarget();
        target.InvalidateProperty(Target.ConstructorValueProperty);
        await Assert.That(target.GetValue(Target.ConstructorValueProperty)).IsSameReferenceAs(source.Recovered);
    }

    /// <summary>A critical failure checking deferred fallback converter support propagates directly.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task CriticalFallbackCanConvertFromFailurePropagates()
    {
        var target = new Target();
        var source = new CanConvertFailureSource();
        await Assert.That(() => BindingOperations.SetBinding(target, Target.CanConvertValueProperty, new Binding(nameof(CanConvertFailureSource.Text))
        {
            Source = source,
            FallbackValue = Fallback,
        })).Throws<TargetInvocationException>();
        var expression = BindingOperations.GetBindingExpression(target, Target.CanConvertValueProperty)!;
        await Assert.That(() => target.InvalidateProperty(Target.CanConvertValueProperty)).Throws<SecurityException>();
        await Assert.That(target.GetValue(Target.CanConvertValueProperty)).IsNull();
        source.ThrowOnRead = false;
        expression.UpdateTarget();
        target.InvalidateProperty(Target.CanConvertValueProperty);
        await Assert.That(target.GetValue(Target.CanConvertValueProperty)).IsSameReferenceAs(source.Recovered);
    }

    /// <summary>Attaches the binding under test.</summary>
    /// <param name="target">The target element.</param>
    /// <param name="source">The source object.</param>
    /// <returns>The attached expression.</returns>
    private static BindingExpressionBase Bind(Target target, Source source) => BindingOperations.SetBinding(target, Target.ValueProperty, new Binding(nameof(Source.Text))
    {
        Source = source,
        Mode = BindingMode.OneWay,
        FallbackValue = Fallback,
    });

    /// <summary>Value with a distinctive string conversion.</summary>
    [TypeConverter(typeof(ValueConverter))]
    public sealed class Value
    {
        /// <summary>Initializes a new instance of the <see cref="Value"/> class.</summary>
        /// <param name="text">The value marker.</param>
        public Value(string text) => Text = text;

        /// <summary>Gets the value marker.</summary>
        public string Text { get; }
    }

    /// <summary>Records string conversions and optionally reenters the target.</summary>
    public sealed class ValueConverter : TypeConverter
    {
        /// <summary>Gets the converted input values.</summary>
        internal static List<string> Inputs { get; } = [];

        /// <summary>Gets or sets a callback run during conversion.</summary>
        internal static Action? OnConvert { get; set; }

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(string) || base.CanConvertFrom(context, sourceType);

        /// <inheritdoc />
        public override object? ConvertFrom(ITypeDescriptorContext? context, CultureInfo? culture, object value)
        {
            if (value is string text)
            {
                Inputs.Add(text);
                OnConvert?.Invoke();
                return new Value($"converted:{text}");
            }

            return base.ConvertFrom(context, culture, value);
        }

        /// <summary>Clears all state between tests.</summary>
        internal static void Reset()
        {
            Inputs.Clear();
            OnConvert = null;
        }
    }

    /// <summary>Value with a converter whose constructor throws.</summary>
    [TypeConverter(typeof(ConstructorFailureConverter))]
    public sealed class ConstructorValue
    {
        /// <summary>Gets a marker for the recovered value.</summary>
        public string Marker => "recovered";
    }

    /// <summary>Throws a critical exception when constructed.</summary>
    public sealed class ConstructorFailureConverter : TypeConverter
    {
        /// <summary>Initializes a new instance of the <see cref="ConstructorFailureConverter"/> class.</summary>
        public ConstructorFailureConverter() => throw new SecurityException("constructor");
    }

    /// <summary>Value with a converter whose support check throws.</summary>
    [TypeConverter(typeof(CanConvertFailureConverter))]
    public sealed class CanConvertValue
    {
        /// <summary>Gets a marker for the recovered value.</summary>
        public string Marker => "recovered";
    }

    /// <summary>Throws a critical exception from the conversion support check.</summary>
    public sealed class CanConvertFailureConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => throw new SecurityException("support");
    }

    /// <summary>Provides a source already matching the constructor-failure target type.</summary>
    private sealed class ConstructorFailureSource
    {
        /// <summary>Gets the source value or throws.</summary>
        public ConstructorValue Text => ThrowOnRead ? throw new SecurityException(GetterMessage) : Recovered;

        /// <summary>Gets the recovered value.</summary>
        internal ConstructorValue Recovered { get; } = new();

        /// <summary>Gets or sets whether the getter fails.</summary>
        internal bool ThrowOnRead { get; set; } = true;
    }

    /// <summary>Provides a source already matching the support-check-failure target type.</summary>
    private sealed class CanConvertFailureSource
    {
        /// <summary>Gets the source value or throws.</summary>
        public CanConvertValue Text => ThrowOnRead ? throw new SecurityException(GetterMessage) : Recovered;

        /// <summary>Gets the recovered value.</summary>
        internal CanConvertValue Recovered { get; } = new();

        /// <summary>Gets or sets whether the getter fails.</summary>
        internal bool ThrowOnRead { get; set; } = true;
    }

    /// <summary>Provides a source with a failing initial getter.</summary>
    private sealed class Source
    {
        /// <summary>Gets the source value or throws a critical exception.</summary>
        public string Text => ThrowOnRead ? throw new SecurityException(GetterMessage) : "source";

        /// <summary>Gets or sets whether the getter fails.</summary>
        internal bool ThrowOnRead { get; set; } = true;
    }

    /// <summary>Records changes to a custom dependency property.</summary>
    private sealed class Target : FrameworkElement
    {
        /// <summary>Identifies the target for a failing converter constructor.</summary>
        internal static readonly DependencyProperty ConstructorValueProperty = DependencyProperty.Register(
            nameof(ConstructorValue),
            typeof(ConstructorValue),
            typeof(Target));

        /// <summary>Identifies the target for a failing converter support check.</summary>
        internal static readonly DependencyProperty CanConvertValueProperty = DependencyProperty.Register(
            nameof(CanConvertValue),
            typeof(CanConvertValue),
            typeof(Target));

        /// <summary>Identifies the custom target property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(Value),
            typeof(Target),
            new(new Value(DefaultValueText), OnValueChanged));

        /// <summary>Gets the current target value.</summary>
        public Value Value => (Value)GetValue(ValueProperty);

        /// <summary>Gets the target change log.</summary>
        internal List<string> Changes { get; } = [];

        /// <summary>Records a property change.</summary>
        /// <param name="target">The changed object.</param>
        /// <param name="args">The old and new values.</param>
        private static void OnValueChanged(DependencyObject target, DependencyPropertyChangedEventArgs args) =>
            ((Target)target).Changes.Add($"{((Value)args.OldValue).Text}->{((Value)args.NewValue).Text}");
    }
}
