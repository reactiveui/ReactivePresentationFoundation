// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks a pending local expression keeps its raw base beneath a newer current modifier.</summary>
[NotInParallel]
public sealed class CurrentValuePendingExpressionTests
{
    /// <summary>Names source getter reentry after expression installation.</summary>
    private const string GetterPhase = "getter";

    /// <summary>Names converter reentry during initial transfer.</summary>
    private const string ConverterPhase = "converter";

    /// <summary>Names validation reentry during initial raw publication.</summary>
    private const string ValidatorPhase = "validator";

    /// <summary>The metadata fallback.</summary>
    private const string DefaultText = "default";

    /// <summary>The original binding source.</summary>
    private const string SourceText = "source-initial";

    /// <summary>The newer nonlocal current modifier.</summary>
    private const string CurrentText = "current";

    /// <summary>A later explicit source notification.</summary>
    private const string UpdatedText = "source-next";

    /// <summary>A lower style setter.</summary>
    private const string StyleText = "style";

    /// <summary>Late initial raw publication preserves the local expression under lower-layer changes.</summary>
    /// <param name="phase">The application callback that starts the current request.</param>
    /// <param name="oneTime">Whether later source notifications must retain the initial one-time result.</param>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    [Arguments(GetterPhase, false)]
    [Arguments(GetterPhase, true)]
    [Arguments(ConverterPhase, false)]
    [Arguments(ConverterPhase, true)]
    [Arguments(ValidatorPhase, false)]
    [Arguments(ValidatorPhase, true)]
    public async Task PendingInstalledBindingKeepsCurrentAndOriginalRawSource(string phase, bool oneTime)
    {
        var target = new Element();
        var source = new Source();
        var reentered = false;
        void Reenter()
        {
            if (reentered || BindingOperations.GetBindingExpression(target, Element.ValueProperty) is null)
            {
                return;
            }

            reentered = true;
            target.SetCurrentValue(Element.ValueProperty, CurrentText);
        }

        var binding = new Binding(nameof(Source.Text)) { Source = source, Mode = oneTime ? BindingMode.OneTime : BindingMode.OneWay };
        Configure(phase, source, binding, Reenter);
        BindingExpressionBase original;
        try
        {
            original = BindingOperations.SetBinding(target, Element.ValueProperty, binding);
        }
        finally
        {
            Element.Validating = null;
            source.Getting = null;
        }

        var initial = Snapshot(target, original);
        var style = new Style(typeof(Element));
        style.Setters.Add(new Setter(Element.ValueProperty, StyleText));
        target.Style = style;
        var styled = Snapshot(target, original);
        target.Style = null;
        var clearedStyle = Snapshot(target, original);
        target.CoerceValue(Element.ValueProperty);
        var recoerced = Snapshot(target, original);
        source.Text = UpdatedText;
        var updated = Snapshot(target, original);
        BindingOperations.ClearBinding(target, Element.ValueProperty);
        var clearedBinding = Snapshot(target, original);
        var rawCleared = ReferenceEquals(clearedBinding.Raw, DependencyProperty.UnsetValue);
        var expectedInitial = new State(CurrentText, SourceText, true);
        var expectedUpdated = oneTime ? expectedInitial : new State(UpdatedText, UpdatedText, true);
        await Assert.That(reentered).IsTrue();
        await Assert.That(initial).IsEqualTo(expectedInitial);
        await Assert.That(styled).IsEqualTo(expectedInitial);
        await Assert.That(clearedStyle).IsEqualTo(expectedInitial);
        await Assert.That(recoerced).IsEqualTo(expectedInitial);
        await Assert.That(updated).IsEqualTo(expectedUpdated);
        await Assert.That(clearedBinding.Effective).IsEqualTo(DefaultText);
        await Assert.That(clearedBinding.ExpressionPreserved).IsFalse();
        await Assert.That(rawCleared).IsTrue();
    }

    /// <summary>Registers the one application callback at the selected binding stage.</summary>
    /// <param name="phase">The binding stage.</param>
    /// <param name="source">The real observable producer.</param>
    /// <param name="binding">The actual binding definition.</param>
    /// <param name="reenter">The guarded newer request.</param>
    private static void Configure(string phase, Source source, Binding binding, Action reenter)
    {
        if (phase == GetterPhase)
        {
            source.Getting = reenter;
        }
        else if (phase == ConverterPhase)
        {
            binding.Converter = new Converter(reenter);
        }
        else
        {
            Element.Validating = reenter;
        }
    }

    /// <summary>Reads public state without invoking a source transfer.</summary>
    /// <param name="target">The live target.</param>
    /// <param name="expression">The original installed expression.</param>
    /// <returns>The raw, effective and expression observations.</returns>
    private static State Snapshot(Element target, BindingExpressionBase expression) => new(
        target.GetValue(Element.ValueProperty),
        target.HasLocalValue(Element.ValueProperty) ? target.CaptureRawSourceValues()[0] : DependencyProperty.UnsetValue,
        ReferenceEquals(expression, BindingOperations.GetBindingExpression(target, Element.ValueProperty)));

    /// <summary>Stores public observations without retaining callback state.</summary>
    /// <param name="Effective">The effective value.</param>
    /// <param name="Raw">The actual raw local source.</param>
    /// <param name="ExpressionPreserved">Whether the original expression remains installed.</param>
    private readonly record struct State(object? Effective, object? Raw, bool ExpressionPreserved);

    /// <summary>Provides a real styleable dependency-property target.</summary>
    private sealed class Element : FrameworkElement
    {
        /// <summary>Identifies the property used by the expression and every lower style.</summary>
        public static readonly DependencyProperty ValueProperty = DependencyProperty.Register("Value", typeof(string), typeof(Element), new(DefaultText), static _ => Validate());

        /// <summary>Gets or sets one-shot initial publication validation.</summary>
        public static Action? Validating { get; set; }

        /// <summary>Invokes validation reentry once so nested current validation remains ordinary.</summary>
        /// <returns>Whether the real source value is accepted.</returns>
        private static bool Validate()
        {
            var callback = Validating;
            Validating = null;
            callback?.Invoke();
            return true;
        }
    }

    /// <summary>Provides a source getter and subsequent ordinary change notification.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets initial getter reentry.</summary>
        public Action? Getting { get; set; }

        /// <summary>Gets or sets the observable source value.</summary>
        public string Text
        {
            get
            {
                Getting?.Invoke();
                return field;
            }

            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Text)));
            }
        } = SourceText;
    }

    /// <summary>Runs application conversion during the real initial binding transfer.</summary>
    /// <param name="reenter">The newer current-value request.</param>
    private sealed class Converter(Action reenter) : IValueConverter
    {
        /// <inheritdoc/>
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            reenter();
            return value;
        }

        /// <inheritdoc/>
        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
