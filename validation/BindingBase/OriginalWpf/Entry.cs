// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Markup;

namespace BindingBaseCompatibilityFixture;

/// <summary>Requires genuine WPF declarations while observing the portable binding engine.</summary>
public static class Entry
{
    /// <summary>The independent probe completion marker.</summary>
    private const int Success = 31;

    /// <summary>The original source value.</summary>
    private const string InitialText = "initial";

    /// <summary>The changed source value.</summary>
    private const string ChangedText = "changed";

    /// <summary>Requires the original WPF sentinel field declaration independently of the new base types.</summary>
    /// <returns>The success marker after the stable sentinel identity is observed.</returns>
    public static int ProbeDoNothingField()
    {
        Require(ReferenceEquals(Binding.DoNothing, Binding.DoNothing));
        Require(!ReferenceEquals(Binding.DoNothing, DependencyProperty.UnsetValue));
        return Success;
    }

    /// <summary>Requires the actual reference hierarchy and common expression identities.</summary>
    /// <returns>The success marker after real transfers complete.</returns>
    public static int ProbeHierarchyAndTransfers()
    {
        Require(typeof(Binding).BaseType == typeof(BindingBase));
        Require(typeof(BindingBase).BaseType == typeof(MarkupExtension));
        Require(typeof(BindingExpressionBase).BaseType == typeof(Expression));
        var source = new TextBlock { Text = InitialText };
        var target = new TextBlock();
        BindingBase definition = new Binding(nameof(TextBlock.Text)) { Source = source };
        var expression = target.SetBinding(TextBlock.TextProperty, definition);
        Require(expression is BindingExpression && expression is IWeakEventListener);
        Require(ReferenceEquals(expression.ParentBindingBase, definition));
        Require(ReferenceEquals(expression.Target, target));
        Require(ReferenceEquals(expression.TargetProperty, TextBlock.TextProperty));
        Require(target.Text == InitialText);
        source.Text = ChangedText;
        expression.UpdateTarget();
        Require(target.Text == ChangedText);
        DependencyObject owner = target;
        Require(ReferenceEquals(BindingOperations.GetBindingExpressionBase(owner, TextBlock.TextProperty), expression));
        Require(ReferenceEquals(BindingOperations.GetBindingBase(owner, TextBlock.TextProperty), definition));
        BindingOperations.ClearBinding(owner, TextBlock.TextProperty);
        RejectDetachedUpdate(expression.UpdateTarget);
        RejectDetachedUpdate(expression.UpdateSource);
        return Success;
    }

    /// <summary>Requires the real markup service contract to install an expression.</summary>
    /// <returns>The success marker after attachment and value transfer.</returns>
    public static int ProbeMarkupServices()
    {
        var target = new TextBlock();
        MarkupExtension definition = new Binding(nameof(TextBlock.Text)) { Source = new TextBlock { Text = InitialText } };
        Require(ReferenceEquals(definition.ProvideValue(null), definition));
        var expression = definition.ProvideValue(new TargetServices(target, TextBlock.TextProperty));
        Require(expression is BindingExpressionBase);
        Require(ReferenceEquals(expression, BindingOperations.GetBindingExpressionBase(target, TextBlock.TextProperty)));
        Require(target.Text == InitialText);
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        return Success;
    }

    /// <summary>Requires the ordinary generic markup consumer to accept a typed property's returned expression.</summary>
    /// <returns>The success marker after live transfer and clearing.</returns>
    public static int ProbeMarkupTypedRoundTrip() => ProbeMarkupRoundTrip(new TextBlock(), TextBlock.TextProperty);

    /// <summary>Requires an object property to retain the binding rather than storing its expression as a literal.</summary>
    /// <returns>The success marker after live transfer and clearing.</returns>
    public static int ProbeMarkupObjectRoundTrip() => ProbeMarkupRoundTrip(new ContentControl(), ContentControl.ContentProperty);

    /// <summary>Requires real common defaults and fallback/null/format policies.</summary>
    /// <returns>The success marker after the observed target values match.</returns>
    public static int ProbeCommonPolicies()
    {
        BindingBase defaults = new Binding();
        Require(ReferenceEquals(defaults.FallbackValue, DependencyProperty.UnsetValue));
        Require(ReferenceEquals(defaults.TargetNullValue, DependencyProperty.UnsetValue));
        Require(defaults.StringFormat is null);
        Require(!defaults.ShouldSerializeFallbackValue() && !defaults.ShouldSerializeTargetNullValue());
        var target = new TextBlock();
        BindingBase unavailable = new Binding(nameof(TextBlock.Text)) { FallbackValue = InitialText };
        _ = BindingOperations.SetBinding(target, TextBlock.TextProperty, unavailable);
        Require(target.Text == InitialText);
        var nullSource = new ContentControl();
        BindingBase nullValue = new Binding(nameof(ContentControl.Content)) { Source = nullSource, TargetNullValue = ChangedText, StringFormat = "<{0}>" };
        _ = target.SetBinding(TextBlock.TextProperty, nullValue);
        Require(target.Text == ChangedText);
        Require(unavailable.ShouldSerializeFallbackValue() && nullValue.ShouldSerializeTargetNullValue());
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        return Success;
    }

    /// <summary>Requires converter sentinels to select real fallback or unchanged target behavior.</summary>
    /// <returns>The success marker after both sentinel transfers.</returns>
    public static int ProbeConverterSentinels()
    {
        var source = new TextBlock { Text = ChangedText };
        var target = new TextBlock { Text = InitialText };
        BindingBase unchanged = new Binding(nameof(TextBlock.Text)) { Source = source, Converter = new SentinelConverter(Binding.DoNothing) };
        _ = target.SetBinding(TextBlock.TextProperty, unchanged);
        Require(target.Text == InitialText);
        BindingBase fallback = new Binding(nameof(TextBlock.Text)) { Source = source, Converter = new SentinelConverter(DependencyProperty.UnsetValue), FallbackValue = InitialText };
        _ = target.SetBinding(TextBlock.TextProperty, fallback);
        Require(target.Text == InitialText);
        BindingOperations.ClearBinding(target, TextBlock.TextProperty);
        return Success;
    }

    /// <summary>Uses only genuine public markup and dependency-property contracts.</summary>
    /// <param name="target">The ordinary markup target.</param>
    /// <param name="property">The typed or object-valued target property.</param>
    /// <returns>The success marker after actual behavior completes.</returns>
    private static int ProbeMarkupRoundTrip(FrameworkElement target, DependencyProperty property)
    {
        var source = new TextBlock { Text = InitialText };
        MarkupExtension definition = new Binding(nameof(TextBlock.Text)) { Source = source };
        var expression = definition.ProvideValue(new TargetServices(target, property));
        DependencyObject owner = target;
        owner.SetValue(property, expression);
        Require(Equals(owner.GetValue(property), InitialText));
        Require(ReferenceEquals(BindingOperations.GetBindingExpressionBase(owner, property), expression));
        source.Text = ChangedText;
        Require(Equals(owner.GetValue(property), ChangedText));
        BindingOperations.ClearBinding(owner, property);
        source.Text = InitialText;
        Require(Equals(owner.GetValue(property), property.GetMetadata(target.GetType()).DefaultValue));
        Require(BindingOperations.GetBindingExpressionBase(owner, property) is null);
        return Success;
    }

    /// <summary>Rejects a mismatched independently observed result.</summary>
    /// <param name="condition">The required result.</param>
    private static void Require(bool condition)
    {
        if (condition)
        {
            return;
        }

        throw new InvalidOperationException("The public binding contract did not match the observed result.");
    }

    /// <summary>Requires the documented detached-expression update failure.</summary>
    /// <param name="update">The actual expression update call.</param>
    private static void RejectDetachedUpdate(Action update)
    {
        try
        {
            update();
        }
        catch (InvalidOperationException)
        {
            return;
        }

        throw new InvalidOperationException("A detached binding accepted an explicit update.");
    }

    /// <summary>Supplies a real converter result to exercise both public sentinel contracts.</summary>
    /// <param name="result">The actual conversion result.</param>
    private sealed class SentinelConverter(object result) : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => result;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, System.Globalization.CultureInfo culture) => value;
    }

    /// <summary>Supplies the genuine service interface requested by a markup extension.</summary>
    /// <param name="target">The actual target object.</param>
    /// <param name="property">The actual target property.</param>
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
