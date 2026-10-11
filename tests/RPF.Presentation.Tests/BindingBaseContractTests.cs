// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;

namespace RPF.Presentation.Tests;

/// <summary>Exercises common binding definitions through real attachment and transfer paths.</summary>
public sealed class BindingBaseContractTests
{
    /// <summary>The first source value.</summary>
    private const string InitialText = "initial";

    /// <summary>The replacement source value.</summary>
    private const string ChangedText = "changed";

    /// <summary>The unavailable-source fallback.</summary>
    private const string FallbackText = "fallback";

    /// <summary>The unavailable nested path.</summary>
    private const string NestedPath = "Child.Text";

    /// <summary>The foreign thread completion timeout in seconds.</summary>
    private const int ThreadTimeoutSeconds = 5;

    /// <summary>Checks base dispatch retains actual identities and live source notifications.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommonExpressionDispatchKeepsTheRealBindingAndTarget()
    {
        var source = new TextBlock { Text = InitialText };
        var target = new TextBlock();
        BindingBase definition = new Binding(nameof(TextBlock.Text)) { Source = source };
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        var initial = target.Text;
        source.Text = ChangedText;
        expression.UpdateTarget();
        DependencyObject owner = target;
        var retained = BindingOperations.GetBindingExpressionBase(owner, TextBlock.TextProperty);
        var binding = BindingOperations.GetBindingBase(owner, TextBlock.TextProperty);
        await Assert.That(initial).IsEqualTo(InitialText);
        await Assert.That(target.Text).IsEqualTo(ChangedText);
        await Assert.That(ReferenceEquals(expression, retained)).IsTrue();
        await Assert.That(ReferenceEquals(binding, definition)).IsTrue();
        await Assert.That(ReferenceEquals(expression.Target, target)).IsTrue();
        await Assert.That(ReferenceEquals(expression.TargetProperty, TextBlock.TextProperty)).IsTrue();
        await Assert.That(expression is Expression).IsTrue();
        await Assert.That(((IWeakEventListener)expression).ReceiveWeakEvent(typeof(object), source, EventArgs.Empty)).IsFalse();
    }

    /// <summary>Checks dependency-property path shorthand uses the same retained source context.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task SourcePathOverloadUsesTheTargetDataContext()
    {
        var source = new TextBlock { Text = InitialText };
        var target = new TextBlock { DataContext = source };
        using var expression = target.SetBinding(TextBlock.TextProperty, nameof(TextBlock.Text));
        source.Text = ChangedText;
        await Assert.That(target.Text).IsEqualTo(ChangedText);
        await Assert.That(ReferenceEquals(expression.DataItem, source)).IsTrue();
    }

    /// <summary>Checks a markup service installs a real expression while absent services retain the definition.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task MarkupServicesAttachOnlyWhenATargetIsAvailable()
    {
        var target = new TextBlock();
        MarkupExtension definition = new Binding(nameof(TextBlock.Text)) { Source = new TextBlock { Text = InitialText } };
        var delayed = definition.ProvideValue(null);
        var installed = definition.ProvideValue(new TargetServices(target, TextBlock.TextProperty));
        using var expression = (BindingExpressionBase)installed;
        await Assert.That(ReferenceEquals(delayed, definition)).IsTrue();
        await Assert.That(ReferenceEquals(target.GetBindingExpression(TextBlock.TextProperty), installed)).IsTrue();
        await Assert.That(target.Text).IsEqualTo(InitialText);
    }

    /// <summary>Checks common policies distinguish unavailable, null, formatted and do-nothing values.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CommonTargetPoliciesAffectActualTransfers()
    {
        var target = new TextBlock { Text = InitialText };
        var definition = new Binding(NestedPath) { FallbackValue = FallbackText };
        using var expression = target.SetBinding(TextBlock.TextProperty, (BindingBase)definition);
        var fallback = target.Text;
        var nullDefinition = new Binding(NestedPath) { Source = new NullSource(), TargetNullValue = ChangedText, StringFormat = "<{0}>" };
        using var nullExpression = target.SetBinding(TextBlock.TextProperty, (BindingBase)nullDefinition);
        var nullValue = target.Text;
        var retainedDefinition = new Binding(NestedPath) { Source = new NullSource(), Converter = new SentinelConverter(Binding.DoNothing) };
        using var retainedExpression = target.SetBinding(TextBlock.TextProperty, (BindingBase)retainedDefinition);
        var unchanged = target.Text;
        var convertedDefinition = new Binding(NestedPath)
        {
            Source = new NullSource(), Converter = new SentinelConverter(DependencyProperty.UnsetValue), FallbackValue = FallbackText, StringFormat = "<{0}>",
        };
        using var convertedExpression = target.SetBinding(TextBlock.TextProperty, (BindingBase)convertedDefinition);
        await Assert.That(fallback).IsEqualTo(FallbackText);
        await Assert.That(nullValue).IsEqualTo(ChangedText);
        await Assert.That(unchanged).IsEqualTo(nullValue);
        await Assert.That(target.Text).IsEqualTo(FallbackText);
        await Assert.That(definition.ShouldSerializeFallbackValue()).IsTrue();
        await Assert.That(nullDefinition.ShouldSerializeTargetNullValue()).IsTrue();
    }

    /// <summary>Checks fallback policies preserve an explicit null dependency-property default.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnavailableValuesUseTheRealPropertyDefault()
    {
        var target = new ContentControl { Content = new() };
        var definition = new Binding();
        using var expression = target.SetBinding(ContentControl.ContentProperty, (BindingBase)definition);
        await Assert.That(target.Content).IsNull();
        await Assert.That(ReferenceEquals(definition.FallbackValue, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(ReferenceEquals(definition.TargetNullValue, DependencyProperty.UnsetValue)).IsTrue();
        await Assert.That(definition.StringFormat).IsNull();
        await Assert.That(definition.ShouldSerializeFallbackValue()).IsFalse();
        await Assert.That(definition.ShouldSerializeTargetNullValue()).IsFalse();
    }

    /// <summary>Checks failed path resolution uses fallback before invoking a converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnavailableSourcesUseFallbackBeforeConverter()
    {
        var converter = new SentinelConverter(Binding.DoNothing);
        var target = new TextBlock { Text = InitialText };
        BindingBase definition = new Binding(NestedPath) { Converter = converter, FallbackValue = FallbackText };
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(target.Text).IsEqualTo(FallbackText);
        await Assert.That(converter.Calls).IsEqualTo(0);
    }

    /// <summary>Checks an invalid null replacement is ignored before formatting the source null.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NullDoNothingReplacementIsIgnored()
    {
        var target = new TextBlock { Text = InitialText };
        BindingBase definition = new Binding(NestedPath) { Source = new NullSource(), TargetNullValue = Binding.DoNothing, StringFormat = "{0}" };
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        await Assert.That(target.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Checks an ordinary literal assignment removes the legacy map entry after direct extension disposal.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task DirectDisposeAllowsOrdinaryLiteralAssignmentWithoutWritingSource()
    {
        var source = new TextBlock { Text = InitialText };
        var target = new TextBlock();
        BindingBase definition = new Binding(nameof(TextBlock.Text)) { Source = source, Mode = BindingMode.TwoWay };
        var expression = target.SetBinding(TextBlock.TextProperty, definition);
        expression.Dispose();
        target.SetValue(TextBlock.TextProperty, ChangedText);
        await Assert.That(target.Text).IsEqualTo(ChangedText);
        await Assert.That(source.Text).IsEqualTo(InitialText);
        await Assert.That(target.GetBindingExpression(TextBlock.TextProperty)).IsNull();
        await Assert.That(() => expression.UpdateTarget()).Throws<InvalidOperationException>();
    }

    /// <summary>Checks public updates reject detachment while late producer notifications remain harmless.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClearingBindingRetiresCommonUpdatesAndProducerCallbacks()
    {
        var source = new TextBlock { Text = InitialText };
        var target = new TextBlock();
        BindingBase definition = new Binding(nameof(TextBlock.Text)) { Source = source };
        var expression = BindingOperations.SetBinding((DependencyObject)target, TextBlock.TextProperty, definition);
        BindingOperations.ClearBinding((DependencyObject)target, TextBlock.TextProperty);
        source.Text = ChangedText;
        expression.Dispose();
        await Assert.That(() => expression.UpdateTarget()).Throws<InvalidOperationException>();
        await Assert.That(() => expression.UpdateSource()).Throws<InvalidOperationException>();
        await Assert.That(target.GetBindingExpression(TextBlock.TextProperty)).IsNull();
        await Assert.That(target.Text).IsEqualTo(string.Empty);
    }

    /// <summary>Checks an object target that can never have a mentor accepts the binding and keeps it inactive.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NonElementTargetsWithoutAMentorKeepTheBindingInactive()
    {
        var target = new DependencyObject();
        var expression = BindingOperations.SetBinding(target, TextBlock.TextProperty, new Binding());

        await Assert.That(BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty)).IsSameReferenceAs(expression);
    }

    /// <summary>Checks common entry points reject foreign ownership without replacing the active binding.</summary>
    /// <param name="update">Whether to update the existing expression instead of replacing it.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task CommonEntryPointsPreserveOwnerThreadBoundaries(bool update)
    {
        var target = new TextBlock();
        BindingBase definition = new Binding(nameof(TextBlock.Text)) { Source = new TextBlock { Text = InitialText } };
        using var expression = target.SetBinding(TextBlock.TextProperty, definition);
        Exception? failure = null;
        var worker = new Thread(() =>
        {
            try
            {
                if (update)
                {
                    expression.UpdateTarget();
                }
                else
                {
                    _ = BindingOperations.SetBinding((DependencyObject)target, TextBlock.TextProperty, definition);
                }
            }
            catch (InvalidOperationException error)
            {
                failure = error;
            }
        }) { IsBackground = true };
        worker.Start();
        var joined = worker.Join(TimeSpan.FromSeconds(ThreadTimeoutSeconds));
        var retained = ReferenceEquals(target.GetBindingExpression(TextBlock.TextProperty), expression);
        await Assert.That(joined).IsTrue();
        await Assert.That(failure is InvalidOperationException).IsTrue();
        await Assert.That(retained).IsTrue();
        await Assert.That(target.Text).IsEqualTo(InitialText);
    }

    /// <summary>Supplies a null path leaf through a real source object.</summary>
    private sealed class NullSource
    {
        /// <summary>Gets the child owning the null leaf.</summary>
        public NullSource Child => this;

        /// <summary>Gets the null source value.</summary>
        public string? Text => null;
    }

    /// <summary>Returns one of the binding engine's supported transfer sentinels.</summary>
    /// <param name="result">The conversion result.</param>
    private sealed class SentinelConverter(object result) : IValueConverter
    {
        /// <summary>Gets the number of actual converter invocations.</summary>
        public int Calls { get; private set; }

        /// <inheritdoc/>
        public object Convert(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture)
        {
            Calls++;
            return result;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, System.Globalization.CultureInfo culture) => value;
    }

    /// <summary>Supplies the target services used by an actual markup consumer.</summary>
    /// <param name="target">The receiving object.</param>
    /// <param name="property">The receiving property.</param>
    private sealed class TargetServices(object target, object property) : IServiceProvider, IProvideValueTarget
    {
        /// <inheritdoc/>
        public object TargetObject => target;

        /// <inheritdoc/>
        public object TargetProperty => property;

        /// <inheritdoc/>
        public object? GetService(Type serviceType) => serviceType == typeof(IProvideValueTarget) ? this : null;
    }
}
