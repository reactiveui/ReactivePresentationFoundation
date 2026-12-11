// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;
using BenchmarkDotNet.Attributes;

namespace RPF.Bindings.Benchmarks;

/// <summary>Attaches and clears a multi-binding, which creates and disposes one binding expression for each child.</summary>
[MemoryDiagnoser]
public class MultiBindingAttachBenchmarks
{
    /// <summary>The text of every source.</summary>
    private const string SourceText = "value";

    /// <summary>The target of the multi-binding.</summary>
    private TextBlock? _target;

    /// <summary>The definition that is attached.</summary>
    private MultiBinding? _definition;

    /// <summary>The definition whose children read a property of their source.</summary>
    private MultiBinding? _pathDefinition;

    /// <summary>Gets or sets the number of child bindings.</summary>
    [Params(2, 8, 32)]
    public int Children { get; set; }

    /// <summary>Creates the target and the definition.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _target = new();
        _definition = new() { Converter = new FirstValueConverter() };
        for (var index = 0; index < Children; index++)
        {
            _definition.Bindings.Add(new Binding { Source = SourceText });
        }

        _pathDefinition = new() { Converter = new FirstValueConverter() };
        for (var index = 0; index < Children; index++)
        {
            _pathDefinition.Bindings.Add(new Binding(nameof(string.Length)) { Source = SourceText });
        }
    }

    /// <summary>Attaches the definition and clears it again.</summary>
    [Benchmark]
    public void AttachAndClear()
    {
        _ = BindingOperations.SetBinding(_target!, TextBlock.TextProperty, _definition!);
        BindingOperations.ClearBinding(_target!, TextBlock.TextProperty);
    }

    /// <summary>Attaches the definition whose children read a property of their source and clears it again.</summary>
    [Benchmark]
    public void AttachAndClearWithPath()
    {
        _ = BindingOperations.SetBinding(_target!, TextBlock.TextProperty, _pathDefinition!);
        BindingOperations.ClearBinding(_target!, TextBlock.TextProperty);
    }

    /// <summary>Returns the first child value.</summary>
    private sealed class FirstValueConverter : IMultiValueConverter
    {
        /// <inheritdoc/>
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture) => values[0];

        /// <inheritdoc/>
        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
