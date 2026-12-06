// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;

namespace RPF.Presentation.Tests;

/// <summary>Checks the status of aggregate and child expressions against the WPF 11.0.0 MultiBindingExpression source.</summary>
#if NATIVE_WPF
[TUnit.Core.Executors.STAThreadExecutor]
#endif
public sealed class MultiBindingStatusTests
{
    /// <summary>The aggregate fallback value.</summary>
    private const string FallbackText = "fallback";

    /// <summary>The first child value.</summary>
    private const string FirstText = "first";

    /// <summary>The second child value.</summary>
    private const string SecondText = "second";

    /// <summary>A reverse-converted first value.</summary>
    private const string ChangedFirstText = "changed-first";

    /// <summary>A reverse-converted second value.</summary>
    private const string ChangedSecondText = "changed-second";

    /// <summary>A member name the sources do not declare.</summary>
    private const string MissingPath = "Missing";

    /// <summary>The number of child bindings of the editable aggregate.</summary>
    private const int ChildCount = 2;

    /// <summary>An attached aggregate and its attached children are active and become detached with the binding.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachedAggregateAndChildrenAreActive()
    {
        var target = new TextBlock();
        var expression = Attach(target, new ResultConverter(static _ => FirstText), TextBlock.TextProperty, Child(nameof(Source.First), new()));

        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(expression.BindingExpressions[0].Status).IsEqualTo(BindingStatus.Active);

        BindingOperations.ClearBinding(target, TextBlock.TextProperty);

        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Detached);
    }

    /// <summary>A converter that cannot produce a value leaves the aggregate in UpdateTargetError unless a fallback value is set.</summary>
    /// <param name="fallback">Whether the aggregate declares a fallback value.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task UnsetConverterResultReportsUpdateTargetErrorOnlyWithoutFallback(bool fallback)
    {
        var target = new TextBlock();
        var definition = new MultiBinding { Converter = new ResultConverter(static _ => DependencyProperty.UnsetValue) };
        definition.Bindings.Add(Child(nameof(Source.First), new()));
        if (fallback)
        {
            definition.FallbackValue = FallbackText;
        }

        var expression = (MultiBindingExpression)BindingOperations.SetBinding(target, TextBlock.TextProperty, definition);

        await Assert.That(expression.Status).IsEqualTo(fallback ? BindingStatus.Active : BindingStatus.UpdateTargetError);
        await Assert.That(target.Text).IsEqualTo(fallback ? FallbackText : string.Empty);
    }

    /// <summary>The error status of an aggregate is not cleared by a later transfer, because WPF leaves it only on a source update.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UpdateTargetErrorStaysAfterALaterSuccessfulTransfer()
    {
        var source = new Source { First = FirstText };
        var target = new TextBlock();
        var converter = new ResultConverter(static values => values[0] is string text && text.Length > FirstText.Length ? text : DependencyProperty.UnsetValue);
        var expression = Attach(target, converter, TextBlock.TextProperty, Child(nameof(Source.First), source));
        var failed = expression.Status;
        source.First = SecondText + SecondText;

        await Assert.That(failed).IsEqualTo(BindingStatus.UpdateTargetError);
        await Assert.That(target.Text).IsEqualTo(SecondText + SecondText);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateTargetError);
    }

    /// <summary>A child whose path does not resolve reports PathError and hands the unset value to the aggregate converter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnresolvedChildReportsPathErrorAndOffersUnsetValue()
    {
        var target = new TextBlock();
        var converter = new ResultConverter(static values => values[1]);
        var expression = Attach(target, converter, TextBlock.TextProperty, Child(MissingPath, new()), Child(nameof(Source.Second), new() { Second = SecondText }));

        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(expression.BindingExpressions[0].Status).IsEqualTo(BindingStatus.PathError);
        await Assert.That(expression.BindingExpressions[1].Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(converter.LastValues[0]).IsSameReferenceAs(DependencyProperty.UnsetValue);
        await Assert.That(target.Text).IsEqualTo(SecondText);
    }

    /// <summary>A reverse conversion that cannot split the edit reports UpdateSourceError until the next update starts.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task FailedReverseConversionReportsUpdateSourceErrorUntilTheNextUpdate()
    {
        var source = new Source { First = FirstText, Second = SecondText };
        var converter = new EditableConverter();
        var target = new TextBox();
        var definition = new MultiBinding { Converter = converter, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        definition.Bindings.Add(Child(nameof(Source.First), source));
        definition.Bindings.Add(Child(nameof(Source.Second), source));
        var expression = (MultiBindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, definition);
        var initial = expression.Status;

        converter.Results = [DependencyProperty.UnsetValue, ChangedSecondText];
        target.SetCurrentValue(TextBox.TextProperty, "edit-one");
        expression.UpdateSource();
        var failed = expression.Status;
        var firstAfterFailure = source.First;

        converter.Results = [ChangedFirstText, ChangedSecondText];
        target.SetCurrentValue(TextBox.TextProperty, "edit-two");
        expression.UpdateSource();

        await Assert.That(initial).IsEqualTo(BindingStatus.Active);
        await Assert.That(failed).IsEqualTo(BindingStatus.UpdateSourceError);
        await Assert.That(firstAfterFailure).IsEqualTo(FirstText);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(source.First).IsEqualTo(ChangedFirstText);
        await Assert.That(source.Second).IsEqualTo(ChangedSecondText);
    }

    /// <summary>A source setter that throws leaves the child and the aggregate in UpdateSourceError.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ThrowingChildSetterReportsUpdateSourceError()
    {
        var source = new Source { First = FirstText, Second = SecondText, ThrowOnSecondSet = true };
        var converter = new EditableConverter { Results = [ChangedFirstText, ChangedSecondText] };
        var target = new TextBox();
        var definition = new MultiBinding { Converter = converter, Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.Explicit };
        definition.Bindings.Add(Child(nameof(Source.First), source));
        definition.Bindings.Add(Child(nameof(Source.Second), source));
        var expression = (MultiBindingExpression)BindingOperations.SetBinding(target, TextBox.TextProperty, definition);

        target.SetCurrentValue(TextBox.TextProperty, "edit");
        expression.UpdateSource();

        await Assert.That(expression.BindingExpressions.Count).IsEqualTo(ChildCount);
        await Assert.That(expression.BindingExpressions[0].Status).IsEqualTo(BindingStatus.Active);
        await Assert.That(expression.BindingExpressions[1].Status).IsEqualTo(BindingStatus.UpdateSourceError);
        await Assert.That(expression.Status).IsEqualTo(BindingStatus.UpdateSourceError);
    }

    /// <summary>Creates a child definition that reads one member of a source.</summary>
    /// <param name="path">The member path.</param>
    /// <param name="source">The source object.</param>
    /// <returns>The child binding.</returns>
    private static Binding Child(string path, Source source) => new(path) { Source = source };

    /// <summary>Attaches an aggregate whose children are the given bindings.</summary>
    /// <param name="target">The binding target.</param>
    /// <param name="converter">The aggregate converter.</param>
    /// <param name="property">The target property.</param>
    /// <param name="children">The child bindings.</param>
    /// <returns>The retained expression.</returns>
    private static MultiBindingExpression Attach(DependencyObject target, IMultiValueConverter converter, DependencyProperty property, params Binding[] children)
    {
        var definition = new MultiBinding { Converter = converter };
        foreach (var child in children)
        {
            definition.Bindings.Add(child);
        }

        return (MultiBindingExpression)BindingOperations.SetBinding(target, property, definition);
    }

    /// <summary>Supplies two notifying text members.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the first text.</summary>
        public string? First
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(First)));
            }
        }

        /// <summary>Gets or sets the second text.</summary>
        public string? Second
        {
            get;
            set
            {
                if (ThrowOnSecondSet)
                {
                    throw new InvalidOperationException("The source rejects the second text.");
                }

                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Second)));
            }
        }

        /// <summary>Gets or sets whether the second setter throws.</summary>
        public bool ThrowOnSecondSet { get; set; }
    }

    /// <summary>Computes the aggregate value from the child values and remembers them.</summary>
    /// <param name="result">The result computation.</param>
    private sealed class ResultConverter(Func<object[], object> result) : IMultiValueConverter
    {
        /// <summary>Gets the values of the latest conversion.</summary>
        public object[] LastValues { get; private set; } = [];

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            LastValues = [.. values];
            return result(values);
        }

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Joins the children for display and returns configurable reverse results.</summary>
    private sealed class EditableConverter : IMultiValueConverter
    {
        /// <summary>Gets or sets the ordered reverse results.</summary>
        public object[] Results { get; set; } = [];

        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => $"{values[0]}|{values[1]}";

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => Results;
    }
}
