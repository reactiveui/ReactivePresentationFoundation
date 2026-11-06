// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;

namespace RPF.Presentation.Tests;

/// <summary>Checks WPF default conversion for bindings to a whole source.</summary>
[NotInParallel]
public sealed class BindingWholeSourceDefaultConverterTests
{
    /// <summary>The first converter's marker.</summary>
    private const string FirstMarker = "first";

    /// <summary>The second converter's marker.</summary>
    private const string SecondMarker = "second";

    /// <summary>Counts failed selection attempts.</summary>
    private static int _failedSelectionCalls;

    /// <summary>Replaces the binding when the converter is selected.</summary>
    private static Action? _onReentrantSelection;

    /// <summary>Runtime source types choose converters, which remain cached across source changes.</summary>
    /// <param name="path">The whole-source path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments(".")]
    public async Task RuntimeConvertersAreReusedAfterSourceReplacement(string path)
    {
        var target = new Target { DataContext = new FirstSource() };
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(path) { Mode = BindingMode.OneWay });
        await Assert.That(target.Value?.Text).IsEqualTo(FirstMarker);

        var provider = TypeDescriptor.AddAttributes(typeof(FirstSource), new TypeConverterAttribute(typeof(ReplacementConverter)));
        try
        {
            expression.UpdateTarget();
            await Assert.That(target.Value?.Text).IsEqualTo(FirstMarker);
            target.DataContext = new SecondSource();
            await Assert.That(target.Value?.Text).IsEqualTo(SecondMarker);
            target.DataContext = new FirstSource();
            await Assert.That(target.Value?.Text).IsEqualTo(FirstMarker);

            var another = new Target { DataContext = new FirstSource() };
            using var anotherExpression = another.SetBinding(Target.ValueProperty, new Binding(path));
            await Assert.That(another.Value?.Text).IsEqualTo(FirstMarker);
        }
        finally
        {
            TypeDescriptor.RemoveProvider(provider, typeof(FirstSource));
        }
    }

    /// <summary>Null contexts transfer the configured target-null value before and after conversion.</summary>
    /// <param name="path">The whole-source path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments(".")]
    public async Task NullContextUsesTargetNullValueAndRecovers(string path)
    {
        var nullValue = new TargetValue("null");
        var fallback = new TargetValue("fallback");
        var target = new Target();
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(path)
        {
            TargetNullValue = nullValue,
            FallbackValue = fallback,
            Mode = BindingMode.OneWay,
        });
        await Assert.That(target.Value).IsSameReferenceAs(nullValue);
        target.DataContext = new SecondSource();
        await Assert.That(target.Value?.Text).IsEqualTo(SecondMarker);
        target.DataContext = null;
        await Assert.That(target.Value).IsSameReferenceAs(nullValue);
        target.DataContext = new SecondSource();
        await Assert.That(target.Value?.Text).IsEqualTo(SecondMarker);
    }

    /// <summary>A previously selected converter receives a null root without an explicit replacement.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NullContextUsesPreviouslySelectedConverter()
    {
        var target = new Target { DataContext = new FirstSource() };
        using var expression = target.SetBinding(Target.ValueProperty, new Binding { Mode = BindingMode.OneWay });
        target.DataContext = null;
        await Assert.That(target.Value?.Text).IsEqualTo("converted-null");
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
    }

    /// <summary>An explicitly supplied whole source also uses its runtime converter.</summary>
    /// <param name="path">The whole-source path.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments("")]
    [Arguments(".")]
    public async Task ExplicitSourceUsesRuntimeConverter(string path)
    {
        var target = new Target { DataContext = new SecondSource() };
        using var expression = target.SetBinding(Target.ValueProperty, new Binding(path) { Source = new FirstSource() });
        await Assert.That(target.Value?.Text).IsEqualTo(FirstMarker);
        target.DataContext = null;
        await Assert.That(target.Value?.Text).IsEqualTo(FirstMarker);
    }

    /// <summary>A failed initial converter selection retains the expression and does not immediately retry.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task FailedSelectionRetainsExpressionWithoutImmediateRetry()
    {
        ResetFailureCount();
        var target = new Target { DataContext = new FailingSource() };
        await Assert.That(() => target.SetBinding(Target.ValueProperty, new Binding())).Throws<InvalidOperationException>();
        var expression = BindingOperations.GetBindingExpression(target, Target.ValueProperty)!;
        await Assert.That(expression).IsNotNull();
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(_failedSelectionCalls).IsEqualTo(1);
        expression.UpdateTarget();
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(_failedSelectionCalls).IsEqualTo(1);
        expression.Dispose();
    }

    /// <summary>A converter that replaces its binding leaves the replacement installed.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReentrantSelectionKeepsReplacementBinding()
    {
        var target = new Target { DataContext = new ReentrantSource() };
        SetReentrantCallback(() =>
        {
            SetReentrantCallback(null);
            _ = target.SetBinding(Target.ValueProperty, new Binding { Source = new SecondSource(), Mode = BindingMode.OneWay });
        });
        try
        {
            await Assert.That(() => target.SetBinding(Target.ValueProperty, new Binding())).Throws<InvalidOperationException>();
            var replacement = BindingOperations.GetBindingExpression(target, Target.ValueProperty)!;
            await Assert.That(replacement).IsNotNull();
            await Assert.That(replacement.Status).IsEqualTo(BindingStatus.Active);
            await Assert.That(target.Value?.Text).IsEqualTo(SecondMarker);
            target.DataContext = null;
            await Assert.That(target.Value?.Text).IsEqualTo(SecondMarker);
            replacement.Dispose();
        }
        finally
        {
            SetReentrantCallback(null);
        }
    }

    /// <summary>Resets the converter selection count.</summary>
    private static void ResetFailureCount() => _failedSelectionCalls = 0;

    /// <summary>Updates the converter selection callback.</summary>
    /// <param name="callback">The callback, or null to clear it.</param>
    private static void SetReentrantCallback(Action? callback) => _onReentrantSelection = callback;

    /// <summary>A source with its own converter.</summary>
    [TypeConverter(typeof(FirstConverter))]
    public sealed class FirstSource
    {
        /// <inheritdoc />
        public override string ToString() => FirstMarker;
    }

    /// <summary>A second source with a different converter.</summary>
    [TypeConverter(typeof(SecondConverter))]
    public sealed class SecondSource
    {
        /// <inheritdoc />
        public override string ToString() => SecondMarker;
    }

    /// <summary>A source whose converter fails during selection.</summary>
    [TypeConverter(typeof(FailingConverter))]
    public sealed class FailingSource
    {
        /// <inheritdoc />
        public override string ToString() => nameof(FailingSource);
    }

    /// <summary>A source whose converter replaces the binding during selection.</summary>
    [TypeConverter(typeof(ReentrantConverter))]
    public sealed class ReentrantSource
    {
        /// <inheritdoc />
        public override string ToString() => nameof(ReentrantSource);
    }

    /// <summary>Converts the first source.</summary>
    public sealed class FirstConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(TargetValue);

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(TargetValue);

        /// <inheritdoc />
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) =>
            new TargetValue(value is null ? "converted-null" : ((FirstSource)value).ToString());
    }

    /// <summary>Converts the second source.</summary>
    public sealed class SecondConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(TargetValue);

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(TargetValue);

        /// <inheritdoc />
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => new TargetValue(((SecondSource)value!).ToString());
    }

    /// <summary>Would replace the first converter if the cached selection were discarded.</summary>
    public sealed class ReplacementConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType) => destinationType == typeof(TargetValue);

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(TargetValue);

        /// <inheritdoc />
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => new TargetValue("replacement");
    }

    /// <summary>Fails capability selection and records attempts.</summary>
    public sealed class FailingConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            _failedSelectionCalls++;
            throw new InvalidOperationException("selection");
        }
    }

    /// <summary>Replaces the binding while its converter is being selected.</summary>
    public sealed class ReentrantConverter : TypeConverter
    {
        /// <inheritdoc />
        public override bool CanConvertTo(ITypeDescriptorContext? context, Type? destinationType)
        {
            _onReentrantSelection?.Invoke();
            return destinationType == typeof(TargetValue);
        }

        /// <inheritdoc />
        public override bool CanConvertFrom(ITypeDescriptorContext? context, Type sourceType) => sourceType == typeof(TargetValue);

        /// <inheritdoc />
        public override object? ConvertTo(ITypeDescriptorContext? context, CultureInfo? culture, object? value, Type destinationType) => new TargetValue("reentrant");
    }

    /// <summary>Exposes the typed binding target.</summary>
    private sealed class Target : FrameworkElement
    {
        /// <summary>Identifies the bound property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(nameof(Value), typeof(TargetValue), typeof(Target));

        /// <summary>Gets the current target value.</summary>
        public TargetValue? Value => (TargetValue?)GetValue(ValueProperty);
    }

    /// <summary>The target value produced by source converters.</summary>
    /// <param name="Text">The conversion marker.</param>
    public sealed record TargetValue(string Text);
}
