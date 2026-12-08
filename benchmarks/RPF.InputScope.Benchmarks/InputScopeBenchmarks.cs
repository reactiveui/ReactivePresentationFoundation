// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.ComponentModel;
using System.Windows.Input;
using BenchmarkDotNet.Attributes;

namespace RPF.InputScope.Benchmarks;

/// <summary>Measures lookup of input-scope converter metadata and converters.</summary>
public class InputScopeBenchmarks
{
    /// <summary>The selected input-scope type.</summary>
    private Type _type = null!;

    /// <summary>Gets or sets whether to use the input-scope name type.</summary>
    [Params(false, true)]
    public bool Name { get; set; }

    /// <summary>Checks the loaded converter and selects the benchmark type.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _type = Name ? typeof(InputScopeName) : typeof(System.Windows.Input.InputScope);
        var expected = Name ? typeof(InputScopeNameConverter) : typeof(InputScopeConverter);
        if (TypeDescriptor.GetConverter(_type).GetType() != expected)
        {
            throw new InvalidOperationException("The converter did not resolve to its expected type.");
        }

        var expectedVersion = Environment.GetEnvironmentVariable("RPF_INPUT_SCOPE_EXPECTED_VERSION") ?? "4.0.0.0";
        var attribute = (TypeConverterAttribute?)Attribute.GetCustomAttribute(_type, typeof(TypeConverterAttribute));
        if (attribute?.ConverterTypeName.Contains($"Version={expectedVersion}", StringComparison.Ordinal) != true)
        {
            throw new InvalidOperationException("The benchmark loaded unexpected converter metadata.");
        }
    }

    /// <summary>Gets a cached converter through the component model.</summary>
    /// <returns>The converter.</returns>
    [Benchmark]
    public TypeConverter Converter() => TypeDescriptor.GetConverter(_type);

    /// <summary>Reads the converter attribute through reflection.</summary>
    /// <returns>The converter attribute.</returns>
    [Benchmark]
    public Attribute? Metadata() => Attribute.GetCustomAttribute(_type, typeof(TypeConverterAttribute));
}
