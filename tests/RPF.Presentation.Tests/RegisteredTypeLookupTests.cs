// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Markup;
using RPF.Presentation.Tests.TypeLookupProbes;

namespace RPF.Presentation.Tests;

/// <summary>Checks how the legacy type mapper finds types by name when reflection discovery is on and off.</summary>
[NotInParallel]
public sealed class RegisteredTypeLookupTests
{
    /// <summary>The switch controlling reflection discovery.</summary>
    private const string ReflectionSwitch = "RPF.ReflectionFallbackEnabled";

    /// <summary>The XML namespace that the mapper maps to the probe namespace.</summary>
    private const string ProbeNamespace = "urn:registered-type-lookup";

    /// <summary>With reflection discovery on, a mapped type is found by its name.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ReflectionFindsAMappedTypeByName()
    {
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, true);
        try
        {
            var mapper = CreateMapper();

            await Assert.That(mapper.GetType(ProbeNamespace, nameof(UnregisteredLookupProbe))).IsEqualTo(typeof(UnregisteredLookupProbe));
            await Assert.That(mapper.GetType(ProbeNamespace, "AbsentType")).IsNull();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>With reflection discovery off, only mapped types whose names were registered are found.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task OnlyRegisteredNamesAreFoundWhenReflectionIsOff()
    {
        RuntimeTypeRegistry.RegisterTypeName(typeof(RegisteredLookupProbe));
        var previous = RuntimeTypeRegistry.ReflectionFallbackEnabled;
        ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, false);
        try
        {
            var mapper = CreateMapper();

            await Assert.That(mapper.GetType(ProbeNamespace, nameof(RegisteredLookupProbe))).IsEqualTo(typeof(RegisteredLookupProbe));
            await Assert.That(mapper.GetType(ProbeNamespace, nameof(UnregisteredLookupProbe))).IsNull();
        }
        finally
        {
            ReflectionFallbackCacheIsolation.SetSwitch(ReflectionSwitch, previous);
        }
    }

    /// <summary>Creates a mapper that maps the probe namespace to the probe types.</summary>
    /// <returns>The mapper.</returns>
    private static XamlTypeMapper CreateMapper()
    {
        var mapper = new XamlTypeMapper([]);
        mapper.AddMappingProcessingInstruction(ProbeNamespace, typeof(RegisteredLookupProbe).Namespace!, typeof(RegisteredLookupProbe).Assembly.FullName!);
        return mapper;
    }
}
