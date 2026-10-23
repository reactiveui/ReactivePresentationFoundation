// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Xaml;
using System.Xaml.Schema;
using PresentationParseException = System.Windows.Markup.XamlParseException;

namespace RPF.Presentation.Tests;

/// <summary>Verifies the legacy presentation type mapper and its parser resolution context.</summary>
public sealed class XamlTypeMapperTests
{
    /// <summary>The XML namespace for explicit mappings.</summary>
    private const string TestNamespace = "urn:test";

    /// <summary>The XML namespace used before adding an instruction.</summary>
    private const string LateNamespace = "urn:late";

    /// <summary>The XML namespace used after adding an instruction.</summary>
    private const string FreshNamespace = "urn:fresh";

    /// <summary>The XML namespace for source-known candidates.</summary>
    private const string KnownNamespace = "urn:known";

    /// <summary>The XML namespace for short assembly names.</summary>
    private const string ShortNamespace = "urn:short";

    /// <summary>The XML namespace for internal candidates.</summary>
    private const string InternalNamespace = "urn:internal";

    /// <summary>The XML namespace for live schema instructions.</summary>
    private const string LiveNamespace = "urn:live";

    /// <summary>The XML namespace for deferred assembly loading.</summary>
    private const string PathNamespace = "urn:path";

    /// <summary>The CLR namespace that contains no candidate.</summary>
    private const string MissingNamespace = nameof(Missing);

    /// <summary>The CLR namespace containing primitive types.</summary>
    private const string SystemNamespace = nameof(System);

    /// <summary>Runtime known interfaces outrank earlier reflected candidates in other assemblies.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KnownCommandInterfacePrecedesReflection()
    {
        const string xmlNamespace = "urn:known-command";
        var known = typeof(ICommand);
        XamlTypeMapperShadow.ICommand reflected = new();
        var shadow = reflected.GetType();
        NamespaceMapEntry[] maps =
        [
            new(xmlNamespace, GetAssemblyName(shadow), GetNamespace(shadow)),
            new(xmlNamespace, GetAssemblyName(known), GetNamespace(known)),
        ];
        XamlTypeMapper mapper = new([], maps);
        await Assert.That(reflected.Name).IsEqualTo(nameof(ICommand));
        await Assert.That(mapper.GetType(xmlNamespace, known.Name)).IsEqualTo(known);
    }

    /// <summary>Resolves explicit mappings before processing instructions and keeps caller-owned arrays.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task ExplicitMappingsAndCallerArraysDetermineResolution()
    {
        NamespaceMapEntry[] maps = [new(TestNamespace, GetAssemblyName(typeof(string)), MissingNamespace)];
        XamlTypeMapper mapper = new([], maps);
        maps[0] = new(TestNamespace, GetAssemblyName(typeof(string)), SystemNamespace);
        mapper.AddMappingProcessingInstruction(TestNamespace, MissingNamespace, GetAssemblyName(typeof(string)));
        await Assert.That(mapper.GetType(TestNamespace, nameof(String))).IsEqualTo(typeof(string));
    }

    /// <summary>Retains negative type and namespace caches after later instructions.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task LegacyMissesRemainCachedAfterInstructionsChange()
    {
        XamlTypeMapper mapper = new([]);
        await Assert.That(mapper.GetType(LateNamespace, nameof(String))).IsNull();
        mapper.AddMappingProcessingInstruction(LateNamespace, SystemNamespace, GetAssemblyName(typeof(string)));
        await Assert.That(mapper.GetType(LateNamespace, nameof(String))).IsNull();
        await Assert.That(mapper.GetType(LateNamespace, nameof(Int32))).IsNull();
        mapper.AddMappingProcessingInstruction(FreshNamespace, SystemNamespace, GetAssemblyName(typeof(string)));
        await Assert.That(mapper.GetType(FreshNamespace, nameof(String))).IsEqualTo(typeof(string));
        mapper.AddMappingProcessingInstruction(FreshNamespace, MissingNamespace, GetAssemblyName(typeof(string)));
        await Assert.That(mapper.GetType(FreshNamespace, nameof(String))).IsEqualTo(typeof(string));
    }

    /// <summary>Searches source-known types in every mapping before considering reflected candidates.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task KnownTypePassPrecedesReflectionAcrossAllMappings()
    {
        XamlTypeMapperShadow.Button reflected = new();
        var shadow = reflected.GetType();
        NamespaceMapEntry[] maps =
        [
            new(KnownNamespace, GetAssemblyName(shadow), GetNamespace(shadow)),
            new(KnownNamespace, GetAssemblyName(typeof(Button)), GetNamespace(typeof(Button))),
        ];
        XamlTypeMapper mapper = new([], maps);
        await Assert.That(reflected.Name).IsEqualTo(nameof(Button));
        await Assert.That(mapper.GetType(KnownNamespace, nameof(Button))).IsEqualTo(typeof(Button));
        maps[1] = new(ShortNamespace, "PresentationFramework", GetNamespace(typeof(Button)));
        XamlTypeMapper shortMapper = new([], [new(ShortNamespace, GetAssemblyName(shadow), GetNamespace(shadow)), maps[1]]);
        await Assert.That(shortMapper.GetType(ShortNamespace, nameof(Button))).IsEqualTo(shadow);
    }

    /// <summary>Limits the visibility override to legitimate internal types.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task VisibilityOverrideAdmitsInternalButRejectsPrivateNestedTypes()
    {
        XamlTypeMapperInternalType candidate = new();
        PrivateType privateCandidate = new();
        await Assert.That(candidate.Name).IsEqualTo(nameof(XamlTypeMapperInternalType));
        await Assert.That(privateCandidate.Name).IsEqualTo(nameof(PrivateType));
        var assembly = GetAssemblyName(typeof(XamlTypeMapperTests));
        NamespaceMapEntry[] maps = [new(InternalNamespace, assembly, GetNamespace(typeof(XamlTypeMapperTests)))];
        XamlTypeMapper mapper = new([], maps);
        await Assert.That(() => mapper.GetType(InternalNamespace, nameof(XamlTypeMapperInternalType))).Throws<PresentationParseException>();
        InternalMapper allowed = new(maps);
        await Assert.That(allowed.GetType(InternalNamespace, nameof(XamlTypeMapperInternalType))).IsEqualTo(typeof(XamlTypeMapperInternalType));
        await Assert.That(() => allowed.GetType(InternalNamespace, $"{nameof(XamlTypeMapperTests)}+{nameof(PrivateType)}")).Throws<PresentationParseException>();
    }

    /// <summary>Defers path loading and preserves the public path validation order.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task AssemblyPathsAreCaseInsensitiveAndLoadedLazily()
    {
        XamlTypeMapper mapper = new([]);
        await Assert.That(() => mapper.SetAssemblyPath(string.Empty, string.Empty)).Throws<PresentationParseException>();
        await Assert.That(() => mapper.SetAssemblyPath(null!, string.Empty)).Throws<ArgumentNullException>();
        var missingPath = Path.Combine(Path.GetTempPath(), "rpf-mapper-missing-assembly.dll");
        mapper.SetAssemblyPath("RpfMapperMissingAssembly", missingPath);
        mapper.AddMappingProcessingInstruction(PathNamespace, "Unavailable", "rpfmappermissingassembly");
        await Assert.That(() => mapper.GetType(PathNamespace, "Unknown")).Throws<FileNotFoundException>();
    }

    /// <summary>Shares the mapper's live instructions with the actual parser schema context.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task SchemaContextSeesInstructionsAfterLegacyMisses()
    {
        XamlTypeMapper mapper = new([]);
        await Assert.That(mapper.GetType(LiveNamespace, nameof(String))).IsNull();
        var property = typeof(XamlTypeMapper).GetProperty("SchemaContext", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException();
        var schema = property.GetValue(mapper) as XamlSchemaContext ?? throw new InvalidOperationException();
        mapper.AddMappingProcessingInstruction(LiveNamespace, SystemNamespace, GetAssemblyName(typeof(string)));
        await Assert.That(schema.GetXamlType(new XamlTypeName(LiveNamespace, nameof(String))).UnderlyingType).IsEqualTo(typeof(string));
        await Assert.That(mapper.GetType(LiveNamespace, nameof(String))).IsNull();
    }

    /// <summary>Returns independent default mapper instances and resolves presentation namespace attributes.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task DefaultsAreFreshAndResolvePresentationTypes()
    {
        await Assert.That(ReferenceEquals(XamlTypeMapper.DefaultMapper, XamlTypeMapper.DefaultMapper)).IsFalse();
        var mapper = XamlTypeMapper.DefaultMapper;
        await Assert.That(mapper.GetType("http://schemas.microsoft.com/winfx/2006/xaml/presentation", nameof(Button)))
            .IsEqualTo(typeof(Button));
    }

    /// <summary>Namespace attribute discovery does not load unrelated assembly search entries.</summary>
    /// <returns>The asynchronous assertions.</returns>
    [Test]
    public async Task NamespaceDiscoveryLeavesUnrelatedAssemblyNamesUnloaded()
    {
        XamlTypeMapper mapper = new(["invalid, assembly, identity"]);
        await Assert.That(mapper.GetType("urn:unmapped-lazy", nameof(Button))).IsNull();
    }

    /// <summary>Gets a fixture's full assembly identity.</summary>
    /// <param name="type">The fixture type.</param>
    /// <returns>The identity used by explicit mappings.</returns>
    private static string GetAssemblyName(Type type) => type.Assembly.FullName ?? throw new InvalidOperationException();

    /// <summary>Gets the CLR namespace containing a fixture.</summary>
    /// <param name="type">The fixture type.</param>
    /// <returns>The fixture's CLR namespace.</returns>
    private static string GetNamespace(Type type) => type.Namespace ?? throw new InvalidOperationException();

    /// <summary>A private nested candidate that an override cannot authorize.</summary>
    private sealed class PrivateType
    {
        /// <summary>Gets the name identifying this candidate.</summary>
        public string Name { get; } = nameof(PrivateType);
    }

    /// <summary>A mapper admitting internal types for designer scenarios.</summary>
    private sealed class InternalMapper : XamlTypeMapper
    {
        /// <summary>Initializes a new instance of the <see cref="InternalMapper"/> class.</summary>
        /// <param name="maps">The explicit namespace mappings.</param>
        internal InternalMapper(NamespaceMapEntry[] maps)
            : base([], maps)
        {
        }

        /// <summary>Admits internal types requested by this test.</summary>
        /// <param name="type">The candidate internal type.</param>
        /// <returns>True for internal types.</returns>
        protected override bool AllowInternalType(Type type) => true;
    }
}
