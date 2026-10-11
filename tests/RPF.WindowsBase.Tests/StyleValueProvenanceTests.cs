// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace RPF.WindowsBase.Tests;

/// <summary>Preserves producer identity before merged styles lose their theme and implicit provenance.</summary>
[NotInParallel]
public sealed class StyleValueProvenanceTests
{
    /// <summary>The original theme value.</summary>
    private const int InitialValue = 7;

    /// <summary>The outer application setter value.</summary>
    private const int ReplacementValue = 8;

    /// <summary>The newer nested theme value.</summary>
    private const int NestedValue = 9;

    /// <summary>Equal application setters replace theme provenance and clearing them restores the theme.</summary>
    /// <param name="basedOn">Whether the application setter belongs to a base style.</param>
    /// <returns>The asynchronous assertions after synchronous style changes.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EqualExplicitSetterRetiresAndRestoresThemeOrigin(bool basedOn)
    {
        var target = new Button();

        // As in WPF, an element takes its theme style when it is initialized.
        target.BeginInit();
        target.EndInit();
        var foreground = target.Foreground;
        var theme = target.ReadStoredStyleValueSource(Control.ForegroundProperty);
        var definition = new Style(typeof(Button));
        definition.Setters.Add(new Setter(Control.ForegroundProperty, foreground));
        target.Style = basedOn ? new Style(typeof(Button), definition) : definition;
        var explicitSource = target.ReadStoredStyleValueSource(Control.ForegroundProperty);
        var explicitValue = target.Foreground;
        target.Style = null;
        var restored = target.ReadStoredStyleValueSource(Control.ForegroundProperty);
        var restoredValue = target.Foreground;

        await Assert.That(theme).IsEqualTo(BaseValueSourceInternal.ThemeStyle);
        await Assert.That(explicitSource).IsEqualTo(BaseValueSourceInternal.Style);
        await Assert.That(explicitValue).IsSameReferenceAs(foreground);
        await Assert.That(restored).IsEqualTo(BaseValueSourceInternal.ThemeStyle);
        await Assert.That(restoredValue).IsSameReferenceAs(foreground);
    }

    /// <summary>A failed implicit search leaves the Style layer absent.</summary>
    /// <returns>The asynchronous source assertion.</returns>
    [Test]
    public async Task MissingImplicitStyleDoesNotCreateAStyleAssignment()
    {
        var target = new FrameworkElement();
        _ = target.Style;

        await Assert.That(target.ReadStoredStyleValueSource(FrameworkElement.StyleProperty)).IsEqualTo(BaseValueSourceInternal.Unknown);
    }

    /// <summary>Only a nonnull implicit style creates a native implicit-reference source.</summary>
    /// <param name="nullValue">Whether the matching dictionary value is explicitly null.</param>
    /// <returns>The asynchronous source and value assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task FoundImplicitStyleRetainsItsReferenceOrigin(bool nullValue)
    {
        var parent = new Border();
        var target = new TextBlock();
        var style = nullValue ? null : new Style(typeof(TextBlock));
        parent.Resources[typeof(TextBlock)] = style;
        parent.Child = target;
        _ = target.Style;

        await Assert.That(target.ReadStoredStyleValueSource(FrameworkElement.StyleProperty))
            .IsEqualTo(nullValue ? BaseValueSourceInternal.Unknown : BaseValueSourceInternal.ImplicitReference);
        await Assert.That(target.Style).IsSameReferenceAs(style);
    }

    /// <summary>Content elements retain their own implicit style source independently of element styles.</summary>
    /// <param name="nullValue">Whether the matching resource is null.</param>
    /// <returns>The asynchronous source and value assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task ContentImplicitStyleRetainsItsReferenceOrigin(bool nullValue)
    {
        var parent = new TextBlock();
        var target = new Run("text");
        var style = nullValue ? null : new Style(typeof(Run));
        parent.Resources[typeof(Run)] = style;
        parent.Inlines.Add(target);
        _ = target.Style;

        await Assert.That(target.ReadStoredStyleValueSource(FrameworkContentElement.StyleProperty))
            .IsEqualTo(nullValue ? BaseValueSourceInternal.Unknown : BaseValueSourceInternal.ImplicitReference);
        await Assert.That(target.Style).IsSameReferenceAs(style);
    }

    /// <summary>Reading provenance never evaluates the property, coercer, or application equality.</summary>
    /// <returns>The asynchronous source and counter assertions.</returns>
    [Test]
    public async Task ProvenanceReadDoesNotInvokeValueCallbacks()
    {
        var owner = new Owner();
        owner.SetStyleValue(Owner.ValueProperty, InitialValue, BaseValueSourceInternal.ThemeStyle);
        var getters = owner.GetterCalls;
        var coercers = owner.CoerceCalls;
        owner.RejectGetter = true;
        owner.RejectCoercion = true;
        var source = owner.ReadStoredStyleValueSource(Owner.ValueProperty);
        var finalGetters = owner.GetterCalls;
        var finalCoercers = owner.CoerceCalls;

        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.ThemeStyle);
        await Assert.That(finalGetters).IsEqualTo(getters);
        await Assert.That(finalCoercers).IsEqualTo(coercers);
    }

    /// <summary>Validation rejection leaves the previous raw value and its source untouched.</summary>
    /// <returns>The asynchronous failure, source and value assertions.</returns>
    [Test]
    public async Task RejectedStyleWritePreservesPreviousProducer()
    {
        var owner = new Owner();
        owner.SetStyleValue(Owner.ValueProperty, InitialValue, BaseValueSourceInternal.ThemeStyle);
        Exception? failure = null;
        try
        {
            owner.SetStyleValue(Owner.ValueProperty, "invalid", BaseValueSourceInternal.Style);
        }
        catch (ArgumentException exception)
        {
            failure = exception;
        }

        var source = owner.ReadStoredStyleValueSource(Owner.ValueProperty);
        var value = owner.Value;
        await Assert.That(failure).IsNotNull();
        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.ThemeStyle);
        await Assert.That(value).IsEqualTo(InitialValue);
    }

    /// <summary>Accepted producer identity survives later exceptions and newer nested accepted writes.</summary>
    /// <param name="nested">Whether the notification accepts a replacement instead of throwing.</param>
    /// <returns>The asynchronous acceptance assertions.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task NotificationCannotRestoreRetiredProducer(bool nested)
    {
        var owner = new Owner();
        owner.SetStyleValue(Owner.ValueProperty, InitialValue, BaseValueSourceInternal.ThemeStyle);
        owner.Notified = () =>
        {
            owner.Notified = null;
            if (nested)
            {
                owner.SetStyleValue(Owner.ValueProperty, NestedValue, BaseValueSourceInternal.ThemeStyle);
                return;
            }

            throw new InvalidOperationException("notification");
        };
        Exception? failure = null;
        try
        {
            owner.SetStyleValue(Owner.ValueProperty, ReplacementValue, BaseValueSourceInternal.Style);
        }
        catch (InvalidOperationException exception)
        {
            failure = exception;
        }

        var source = owner.ReadStoredStyleValueSource(Owner.ValueProperty);
        var value = owner.Value;
        await Assert.That(failure is not null).IsEqualTo(!nested);
        await Assert.That(source).IsEqualTo(nested ? BaseValueSourceInternal.ThemeStyle : BaseValueSourceInternal.Style);
        await Assert.That(value).IsEqualTo(nested ? NestedValue : ReplacementValue);
    }

    /// <summary>Removing the raw layer also retires its previously promoted producer tag.</summary>
    /// <returns>The asynchronous source and fallback assertions.</returns>
    [Test]
    public async Task ClearStyleRetiresStoredProducer()
    {
        var owner = new Owner();
        owner.SetStyleValue(Owner.ValueProperty, InitialValue, BaseValueSourceInternal.ThemeStyle);
        owner.ClearStyledValue();
        var source = owner.ReadStoredStyleValueSource(Owner.ValueProperty);
        var value = owner.Value;

        await Assert.That(source).IsEqualTo(BaseValueSourceInternal.Unknown);
        await Assert.That(value).IsEqualTo(0);
    }

    /// <summary>Arms real getter, coercion and notification callbacks after setup.</summary>
    private sealed class Owner : DependencyObject
    {
        /// <summary>Identifies the instrumented integer property.</summary>
        internal static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
            nameof(Value),
            typeof(int),
            typeof(Owner),
            new(0, Changed, Coerce));

        /// <summary>Gets the accepted integer value.</summary>
        internal int Value => (int)GetValue(ValueProperty);

        /// <summary>Gets or sets whether effective reads fail.</summary>
        internal bool RejectGetter { get; set; }

        /// <summary>Gets or sets whether metadata coercion fails.</summary>
        internal bool RejectCoercion { get; set; }

        /// <summary>Gets the effective getter call count.</summary>
        internal int GetterCalls { get; private set; }

        /// <summary>Gets the coercer call count.</summary>
        internal int CoerceCalls { get; private set; }

        /// <summary>Gets or sets the notification action.</summary>
        internal Action? Notified { get; set; }

        /// <summary>Clears the real protected style layer.</summary>
        internal void ClearStyledValue() => ClearStyleValue(ValueProperty);

        /// <inheritdoc/>
        protected override object GetValueCore(DependencyProperty dp)
        {
            GetterCalls++;
            return RejectGetter ? throw new InvalidOperationException("getter") : base.GetValueCore(dp);
        }

        /// <summary>Runs the current notification action.</summary>
        /// <param name="owner">The observed owner.</param>
        /// <param name="args">The accepted change.</param>
        private static void Changed(DependencyObject owner, DependencyPropertyChangedEventArgs args) => ((Owner)owner).Notified?.Invoke();

        /// <summary>Counts or rejects actual metadata evaluation.</summary>
        /// <param name="owner">The observed owner.</param>
        /// <param name="value">The candidate value.</param>
        /// <returns>The unchanged accepted candidate.</returns>
        private static object Coerce(DependencyObject owner, object value)
        {
            var target = (Owner)owner;
            target.CoerceCalls++;
            return target.RejectCoercion ? throw new InvalidOperationException("coercion") : value;
        }
    }
}
