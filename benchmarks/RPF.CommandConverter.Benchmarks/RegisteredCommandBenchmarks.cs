// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using BenchmarkDotNet.Attributes;

namespace RPF.CommandConversion.Benchmarks;

/// <summary>Measures command lookup when only preserved metadata is available.</summary>
public class RegisteredCommandBenchmarks
{
    /// <summary>The switch controlling fallback discovery.</summary>
    private const string Switch = "RPF.ReflectionFallbackEnabled";

    /// <summary>Clears the cached fallback mode after changing the switch outside the measured operation.</summary>
    private static readonly Action ResetCache = typeof(XamlValueSerializerRegistry)
        .GetMethod("ResetReflectionFallbackCache", BindingFlags.NonPublic | BindingFlags.Static)!
        .CreateDelegate<Action>();

    /// <summary>The converter used by XAML command attributes.</summary>
    private readonly CommandConverter _converter = new();

    /// <summary>The type resolver for an owner without command metadata.</summary>
    private readonly OwnerContext _unknown = new(typeof(OwnerContext));

    /// <summary>The type resolver for a registered custom command.</summary>
    private readonly OwnerContext _custom = new(typeof(BenchmarkCommands));

    /// <summary>The original fallback mode.</summary>
    private bool _previous;

    /// <summary>Configures the registered-only lookup path.</summary>
    [GlobalSetup]
    public void Setup()
    {
        _previous = !AppContext.TryGetSwitch(Switch, out var enabled) || enabled;
        AppContext.SetSwitch(Switch, false);
        ResetCache();
        if (XamlValueSerializerRegistry.ConverterReflectionFallbackEnabled)
        {
            throw new InvalidOperationException("Reflection fallback must be disabled.");
        }

        RPF.XamlStaticMemberRegistry.Register(typeof(BenchmarkCommands));
    }

    /// <summary>Restores fallback discovery.</summary>
    [GlobalCleanup]
    public void Cleanup()
    {
        AppContext.SetSwitch(Switch, _previous);
        ResetCache();
    }

    /// <summary>Converts a registered command property.</summary>
    /// <returns>The resolved command.</returns>
    [Benchmark]
    public object? RegisteredProperty() => _converter.ConvertFrom(_custom, null, "local:BenchmarkCommands.Export");

    /// <summary>Attempts a command on an unregistered owner.</summary>
    /// <returns>The exception type indicating refusal.</returns>
    [Benchmark]
    public Type UnregisteredOwner()
    {
        try
        {
            _ = _converter.ConvertFrom(_unknown, null, "local:OwnerContext.Text");
        }
        catch (InvalidOperationException error)
        {
            return error.GetType();
        }
        catch (NotSupportedException error)
        {
            return error.GetType();
        }

        throw new InvalidOperationException("An unregistered command was accepted.");
    }
}
