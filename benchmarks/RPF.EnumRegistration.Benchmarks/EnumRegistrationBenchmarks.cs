// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using BenchmarkDotNet.Attributes;

namespace RPF.EnumRegistration.Benchmarks;

/// <summary>Measures the registrations that the module initializer of a consumer runs again once the types are known to the registry.</summary>
public class EnumRegistrationBenchmarks
{
    /// <summary>Registers the enums once so that the measured calls take the path of an already registered type.</summary>
    [GlobalSetup]
    public static void Setup()
    {
        RegistrationWorkload.RegisterConverters();
        RegistrationWorkload.RegisterTables();
    }

    /// <summary>Registers sixty-four enums with the conversion registration.</summary>
    [Benchmark(Baseline = true)]
    public void ConversionRegistration() => RegistrationWorkload.RegisterConverters();

    /// <summary>Registers sixty-four enums with the typed value table.</summary>
    [Benchmark]
    public void TypedValueTable() => RegistrationWorkload.RegisterTables();
}
