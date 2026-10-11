// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Collections;
using System.Reflection;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Verifies export of mapper namespace entries for parser handoff.</summary>
public sealed class XamlNamespaceMapExportTests
{
    /// <summary>The captured path on an explicit entry, independent of mapper registrations.</summary>
    private const string CapturedPath = "/assemblies/captured.dll";

    /// <summary>The assembly identity used by the explicit mapping.</summary>
    private const string ExplicitAssemblyName = "Rpf.Explicit";

    /// <summary>The CLR namespace used by the explicit mapping.</summary>
    private const string ExplicitClrNamespace = "Explicit.Namespace";

    /// <summary>The explicit mapping's registered assembly path.</summary>
    private const string ExplicitRegisteredPath = "/assemblies/explicit.dll";

    /// <summary>The namespace used by the first processing instruction.</summary>
    private const string InstructionClrNamespace = "Instruction.Namespace";

    /// <summary>The assembly identity used by the processing instructions.</summary>
    private const string InstructionAssemblyName = "Rpf.Instruction";

    /// <summary>The processing instruction's registered assembly path.</summary>
    private const string InstructionAssemblyPath = "/assemblies/instruction.dll";

    /// <summary>The namespace added by the second processing instruction.</summary>
    private const string FollowingClrNamespace = "Following.Namespace";

    /// <summary>The assembly identity used by the second processing instruction.</summary>
    private const string FollowingAssemblyName = "Rpf.Following";

    /// <summary>The name of the internal captured assembly path property.</summary>
    private const string AssemblyPathPropertyName = "AssemblyPath";

    /// <summary>The name of the internal schema context property.</summary>
    private const string SchemaContextPropertyName = "SchemaContext";

    /// <summary>The name of the internal namespace map exporter.</summary>
    private const string NamespaceMapExporterMethodName = "GetNamespaceMapHashList";

    /// <summary>Reflection flags for instance members that are not public.</summary>
    private const BindingFlags NonPublicInstance = BindingFlags.Instance | BindingFlags.NonPublic;

    /// <summary>Reflection flags for static members that are not public.</summary>
    private const BindingFlags NonPublicStatic = BindingFlags.Static | BindingFlags.NonPublic;

    /// <summary>The ordered entry count when an explicit namespace also has a processing instruction.</summary>
    private const int ExplicitEntryCount = 2;

    /// <summary>Exports explicit mappings and processing instructions as grouped entry arrays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExportIncludesExplicitMappingsAndProcessingInstructions()
    {
        string explicitNamespace = $"urn:rpf:explicit:{Guid.NewGuid():N}";
        string instructionNamespace = $"urn:rpf:instruction:{Guid.NewGuid():N}";
        NamespaceMapEntry explicitMapping = new(explicitNamespace, ExplicitAssemblyName, ExplicitClrNamespace);
        PropertyInfo assemblyPathProperty = typeof(NamespaceMapEntry).GetProperty(AssemblyPathPropertyName, NonPublicInstance)
            ?? throw new InvalidOperationException("The namespace mapping assembly path was not found.");
        assemblyPathProperty.SetValue(explicitMapping, CapturedPath);
        XamlTypeMapper mapper = new([], [explicitMapping]);
        mapper.SetAssemblyPath(ExplicitAssemblyName, ExplicitRegisteredPath);
        mapper.AddMappingProcessingInstruction(instructionNamespace, InstructionClrNamespace, InstructionAssemblyName);
        mapper.AddMappingProcessingInstruction(explicitNamespace, FollowingClrNamespace, FollowingAssemblyName);
        mapper.SetAssemblyPath(InstructionAssemblyName, InstructionAssemblyPath);

        Hashtable exported = Export(mapper);
        NamespaceMapEntry[] explicitMappings = exported[explicitNamespace] as NamespaceMapEntry[]
            ?? throw new InvalidOperationException("The explicit namespace mappings were not exported.");
        NamespaceMapEntry[] instructionMappings = exported[instructionNamespace] as NamespaceMapEntry[]
            ?? throw new InvalidOperationException("The instruction namespace mappings were not exported.");

        await Assert.That(explicitMappings.Length).IsEqualTo(ExplicitEntryCount);
        await Assert.That(ReferenceEquals(explicitMappings[0], explicitMapping)).IsFalse();
        await Assert.That(explicitMappings[0].XmlNamespace).IsEqualTo(explicitNamespace);
        await Assert.That(explicitMappings[0].ClrNamespace).IsEqualTo(ExplicitClrNamespace);
        await Assert.That(explicitMappings[0].AssemblyName).IsEqualTo(ExplicitAssemblyName);
        await Assert.That(GetAssemblyPath(explicitMappings[0])).IsEqualTo(CapturedPath);
        await Assert.That(explicitMappings[1].ClrNamespace).IsEqualTo(FollowingClrNamespace);
        await Assert.That(instructionMappings.Length).IsEqualTo(1);
        await Assert.That(instructionMappings[0].XmlNamespace).IsEqualTo(instructionNamespace);
        await Assert.That(GetAssemblyPath(instructionMappings[0])).IsEqualTo(InstructionAssemblyPath);
    }

    /// <summary>Retains the upstream CLR URI split guard, which omits ordinary observed CLR namespaces.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExportOmitsObservedClrNamespaceWithRegisteredPath()
    {
        // LoadFile intentionally creates an independent identity. Never cache another copy of the running test assembly.
        Assembly testAssembly = typeof(RPF.Xaml.NamespaceFixture.NamespaceMarker).Assembly;
        string assemblyName = testAssembly.GetName().Name
            ?? throw new InvalidOperationException("The test assembly name was not found.");
        string clrNamespace = typeof(RPF.Xaml.NamespaceFixture.NamespaceMarker).Namespace
            ?? throw new InvalidOperationException("The test namespace was not found.");
        string clrNamespaceUri = $"clr-namespace:{clrNamespace};assembly={assemblyName}";
        XamlTypeMapper mapper = new([]);
        mapper.SetAssemblyPath(assemblyName, testAssembly.Location);
        XamlSchemaContext context = GetSchemaContext(mapper);
        var resolved = context.GetXamlType(new XamlTypeName(clrNamespaceUri, nameof(RPF.Xaml.NamespaceFixture.NamespaceMarker)));

        Hashtable exported = InvokeExporter(context);
        await Assert.That(resolved).IsNotNull();
        await Assert.That(exported.ContainsKey(clrNamespaceUri)).IsFalse();
    }

    /// <summary>Gets the mapper's current parser schema context.</summary>
    /// <param name="mapper">The mapper under test.</param>
    /// <returns>The mapper-aware context.</returns>
    private static XamlSchemaContext GetSchemaContext(XamlTypeMapper mapper)
    {
        PropertyInfo property = typeof(XamlTypeMapper).GetProperty(SchemaContextPropertyName, NonPublicInstance)
            ?? throw new InvalidOperationException("The mapper schema context property was not found.");
        return (XamlSchemaContext)(property.GetValue(mapper)
            ?? throw new InvalidOperationException("The mapper schema context was null."));
    }

    /// <summary>Exports mappings through the outer mapper API.</summary>
    /// <param name="mapper">The mapper whose current context is exported.</param>
    /// <returns>The exported namespace map table.</returns>
    private static Hashtable Export(XamlTypeMapper mapper) => InvokeExporter(GetSchemaContext(mapper));

    /// <summary>Invokes the internal exporter for a schema context.</summary>
    /// <param name="context">The schema context.</param>
    /// <returns>The exported namespace map table.</returns>
    private static Hashtable InvokeExporter(XamlSchemaContext context)
    {
        MethodInfo method = typeof(XamlTypeMapper).GetMethod(NamespaceMapExporterMethodName, NonPublicStatic)
            ?? throw new InvalidOperationException("The namespace map exporter was not found.");
        return (Hashtable)(method.Invoke(null, [context])
            ?? throw new InvalidOperationException("The namespace map exporter returned null."));
    }

    /// <summary>Reads the captured assembly path from an exported mapping.</summary>
    /// <param name="mapping">The exported mapping.</param>
    /// <returns>The assembly path captured during export.</returns>
    private static string? GetAssemblyPath(NamespaceMapEntry mapping)
    {
        PropertyInfo property = typeof(NamespaceMapEntry).GetProperty(AssemblyPathPropertyName, NonPublicInstance)
            ?? throw new InvalidOperationException("The namespace mapping assembly path was not found.");
        return (string?)property.GetValue(mapping);
    }
}
