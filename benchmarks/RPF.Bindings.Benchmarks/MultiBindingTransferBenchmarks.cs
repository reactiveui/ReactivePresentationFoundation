// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using BenchmarkDotNet.Attributes;

namespace RPF.Bindings.Benchmarks;

/// <summary>Transfers the sources of a multi-binding to its target: the child values, the combination and the target policies of the aggregate.</summary>
[MemoryDiagnoser]
public class MultiBindingTransferBenchmarks
{
    /// <summary>The text of a source before it is skipped.</summary>
    private const string FirstText = "first";

    /// <summary>The text that a child converter turns into DoNothing.</summary>
    private const string SkipText = "skip";

    /// <summary>The fallback value of the aggregate.</summary>
    private const string FallbackText = "fallback";

    /// <summary>The composite format of the aggregate.</summary>
    private const string PairFormat = "{0}-{1}";

    /// <summary>The target of the multi-binding.</summary>
    private FrameworkElement? _target;

    /// <summary>The target property.</summary>
    private DependencyProperty? _property;

    /// <summary>The expression that transfers the sources.</summary>
    private MultiBindingExpression? _expression;

    /// <summary>The sources, which the bindings only hold weakly.</summary>
    private Source[] _sources = [];

    /// <summary>The kinds of transfer that the benchmark measures.</summary>
    public enum TransferScenario
    {
        /// <summary>The aggregate converter combines the child values into the text of the target.</summary>
        Converter,

        /// <summary>The string format of the aggregate is applied without a converter to a string target.</summary>
        Format,

        /// <summary>The string format has no converter and the target is not a string, so nothing is transferred.</summary>
        FormatWithoutConverterForObjectTarget,

        /// <summary>Every child converter returns DoNothing, so each child keeps the value it had before.</summary>
        ChildDoNothingKeepsValue,

        /// <summary>The aggregate converter rejects the values, so the fallback value of the aggregate is published.</summary>
        FallbackValue,
    }

    /// <summary>Gets or sets the kind of transfer.</summary>
    [Params(
        TransferScenario.Converter,
        TransferScenario.Format,
        TransferScenario.FormatWithoutConverterForObjectTarget,
        TransferScenario.ChildDoNothingKeepsValue,
        TransferScenario.FallbackValue)]
    public TransferScenario Scenario { get; set; }

    /// <summary>Gets or sets the number of child bindings.</summary>
    [Params(2, 8, 32)]
    public int Children { get; set; }

    /// <summary>Creates the target and attaches the multi-binding, which transfers once.</summary>
    [GlobalSetup]
    public void Setup()
    {
        var toObject = Scenario == TransferScenario.FormatWithoutConverterForObjectTarget;
        _target = toObject ? new Border() : new TextBlock();
        _property = toObject ? FrameworkElement.TagProperty : TextBlock.TextProperty;
        _sources = new Source[Children];
        var definition = new MultiBinding();
        for (var index = 0; index < Children; index++)
        {
            _sources[index] = new() { Text = FirstText };
            var child = new Binding(nameof(Source.Text)) { Source = _sources[index] };
            if (Scenario == TransferScenario.ChildDoNothingKeepsValue)
            {
                child.Converter = new SkippingConverter();
            }

            definition.Bindings.Add(child);
        }

        Configure(definition);
        _expression = (MultiBindingExpression)BindingOperations.SetBinding(_target, _property, definition);
        if (Scenario == TransferScenario.ChildDoNothingKeepsValue)
        {
            foreach (var source in _sources)
            {
                source.Text = SkipText;
            }
        }
    }

    /// <summary>Runs the transfer of the aggregate again, the way an explicit update of the target does.</summary>
    [Benchmark]
    public void UpdateTarget() => _expression!.UpdateTarget();

    /// <summary>Sets the converter, the format and the fallback value of the scenario on the aggregate.</summary>
    /// <param name="definition">The aggregate.</param>
    private void Configure(MultiBinding definition)
    {
        if (Scenario is TransferScenario.Format or TransferScenario.FormatWithoutConverterForObjectTarget)
        {
            definition.StringFormat = PairFormat;
            return;
        }

        if (Scenario == TransferScenario.FallbackValue)
        {
            definition.Converter = new UnsetConverter();
            definition.FallbackValue = FallbackText;
            return;
        }

        definition.Converter = new FirstValueConverter();
    }

    /// <summary>Supplies one notifying text member.</summary>
    private sealed class Source : INotifyPropertyChanged
    {
        /// <inheritdoc/>
        public event PropertyChangedEventHandler? PropertyChanged;

        /// <summary>Gets or sets the text.</summary>
        public string? Text
        {
            get;
            set
            {
                field = value;
                PropertyChanged?.Invoke(this, new(nameof(Text)));
            }
        }
    }

    /// <summary>Returns DoNothing for the skip text and the value unchanged otherwise.</summary>
    private sealed class SkippingConverter : IValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
            Equals(value, SkipText) ? Binding.DoNothing : value;

        /// <inheritdoc/>
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => value;
    }

    /// <summary>Returns the first child value.</summary>
    private sealed class FirstValueConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => values[0];

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }

    /// <summary>Rejects every combination of values.</summary>
    private sealed class UnsetConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => DependencyProperty.UnsetValue;

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
