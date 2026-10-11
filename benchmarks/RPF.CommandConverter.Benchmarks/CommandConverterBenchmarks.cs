// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;

namespace RPF.CommandConversion.Benchmarks;

/// <summary>Measures command conversion and the namespace manifest that registered-only XAML lookup builds for the owner types.</summary>
[MemoryDiagnoser(false)]
public class CommandConverterBenchmarks
{
    /// <summary>The converter.</summary>
    private readonly CommandConverter _converter = new();

    /// <summary>The context that resolves to a standard command owner.</summary>
    private readonly OwnerContext _standardContext = new(typeof(ApplicationCommands));

    /// <summary>The context that resolves to the custom owner.</summary>
    private readonly OwnerContext _customContext = new(typeof(BenchmarkCommands));

    /// <summary>The types of the registered namespace.</summary>
    private Type[] _types = null!;

    /// <summary>Gets or sets the CLR namespace whose manifest is built.</summary>
    [Params("System.Collections.Generic", "System", "System.Threading")]
    public string ClrNamespace { get; set; } = string.Empty;

    /// <summary>Registers the custom owner and a first manifest, so that later registrations take the repeated-registration path.</summary>
    [GlobalSetup]
    public void Setup()
    {
        RPF.XamlStaticMemberRegistry.Register(typeof(BenchmarkCommands));
        var list = new List<Type>();
        foreach (var type in typeof(object).Assembly.GetTypes())
        {
            if (type.Namespace == ClrNamespace && !type.IsGenericTypeDefinition)
            {
                list.Add(type);
            }
        }

        _types = list.ToArray();
        RPF.XamlSchemaTypeRegistry.RegisterNamespace(typeof(object).Assembly, ClrNamespace, _types);
    }

    /// <summary>Converts the name of a standard command.</summary>
    /// <returns>The command.</returns>
    [Benchmark(Baseline = true)]
    public object? ConvertStandardName() => _converter.ConvertFrom("Copy");

    /// <summary>Converts a standard command with its owner type.</summary>
    /// <returns>The command.</returns>
    [Benchmark]
    public object? ConvertQualifiedStandardName() => _converter.ConvertFrom(_standardContext, null, "ApplicationCommands.Copy");

    /// <summary>Converts the field and the property of a registered custom owner.</summary>
    /// <returns>The property command.</returns>
    [Benchmark]
    public object? ConvertCustomOwner()
    {
        _ = _converter.ConvertFrom(_customContext, null, "local:BenchmarkCommands.Save");
        return _converter.ConvertFrom(_customContext, null, "local:BenchmarkCommands.Export");
    }

    /// <summary>Registers an identical manifest again, which builds the manifest from the types and compares it with the published one.</summary>
    [Benchmark]
    public void RegisterIdenticalManifest() => RPF.XamlSchemaTypeRegistry.RegisterNamespace(typeof(object).Assembly, ClrNamespace, _types);
}
