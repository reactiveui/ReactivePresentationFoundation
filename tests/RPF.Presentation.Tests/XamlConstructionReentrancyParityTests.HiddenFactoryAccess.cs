// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks qualified factories on an internal owner against pinned WPF source.</summary>
/// <remarks>
/// Dispatch follows ClrObjectRuntime and PartialTrustTolerantRuntime at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Grant expectations exercise the bounded
/// supported access model and are not native WPF or Native AOT receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Selects the private factory on the internal owner.</summary>
    private const string HiddenPrivateFactory = "CreatePrivate";

    /// <summary>Selects the absence of a factory access grant.</summary>
    private const int HiddenNoGrant = 4;

    /// <summary>Checks method and owner access for a qualified internal factory owner.</summary>
    /// <param name="methodName">The factory method to invoke.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether the factory should succeed.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreatePublic), HiddenAssemblyGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreatePublic), HiddenWrongTypeGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreatePublic), HiddenExactGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreatePublic), HiddenOtherAssemblyGrant, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreatePublic), HiddenNoGrant, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreateInternal), HiddenAssemblyGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreateInternal), HiddenWrongTypeGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreateInternal), HiddenExactGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreateInternal), HiddenOtherAssemblyGrant, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreateInternal), HiddenNoGrant, false)]
    [Arguments(HiddenPrivateFactory, HiddenAssemblyGrant, false)]
    [Arguments(HiddenPrivateFactory, HiddenWrongTypeGrant, false)]
    [Arguments(HiddenPrivateFactory, HiddenExactGrant, true)]
    [Arguments(HiddenPrivateFactory, HiddenOtherAssemblyGrant, false)]
    [Arguments(HiddenPrivateFactory, HiddenNoGrant, false)]
    public async Task QualifiedHiddenFactoryHonorsOwnerAndMethodGrant(string methodName, int grant, bool allowed)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenFactorySettings(grant);
        using var writer = new XamlObjectWriter(schema, settings);
        var state = new HiddenFactoryState(failFirst: false);
        try
        {
            if (grant != HiddenNoGrant)
            {
                await SeedHiddenConverterAccess(writer, schema);
            }

            WriteQualifiedHiddenFactory(writer, schema, methodName, state);
            if (allowed)
            {
                writer.WriteEndObject();
                await AssertHiddenFactoryResult(writer, state, expectedEntries: 1);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            if (grant is HiddenAssemblyGrant or HiddenWrongTypeGrant)
            {
                await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            }

            await Assert.That(state.Entries).IsEqualTo(0);
            await Assert.That(state.Successes).IsEqualTo(0);
            await Assert.That(state.Result).IsNull();
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A reported-public hidden owner still requires authorization on elevated retry.</summary>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether elevated retry is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(HiddenAssemblyGrant, true)]
    [Arguments(HiddenOtherAssemblyGrant, false)]
    [Arguments(HiddenNoGrant, false)]
    public async Task ReportedPublicHiddenFactoryChecksOwnerOnRetry(int grant, bool allowed)
    {
        var schema = new ReportedPublicHiddenFactorySchema();
        var settings = await CreateHiddenFactorySettings(grant);
        using var writer = new XamlObjectWriter(schema, settings);
        var state = new HiddenFactoryState(failFirst: true);
        try
        {
            if (grant != HiddenNoGrant)
            {
                await SeedHiddenConverterAccess(writer, schema);
            }

            await Assert.That(schema.GetXamlType(typeof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner)).IsPublic).IsTrue();
            WriteQualifiedHiddenFactory(writer, schema, nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner.CreatePublic), state);
            if (allowed)
            {
                writer.WriteEndObject();
                await AssertHiddenFactoryResult(writer, state, expectedEntries: 2);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            if (grant == HiddenNoGrant)
            {
                await Assert.That(exception.InnerException).IsSameReferenceAs(state.Failure);
            }

            await Assert.That(state.Entries).IsEqualTo(1);
            await Assert.That(state.Successes).IsEqualTo(0);
            await Assert.That(state.Result).IsNull();
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates settings for a hidden factory owner access grant.</summary>
    /// <param name="grant">The configured access grant.</param>
    /// <returns>The writer settings.</returns>
    private static async Task<XamlObjectWriterSettings> CreateHiddenFactorySettings(int grant) =>
        grant == HiddenNoGrant
            ? new XamlObjectWriterSettings()
            : await CreateHiddenConverterSettings(typeof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner), grant);

    /// <summary>Writes a qualified factory and its original argument.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="methodName">The factory method name.</param>
    /// <param name="state">The per-call observations.</param>
    private static void WriteQualifiedHiddenFactory(XamlObjectWriter writer, XamlSchemaContext schema, string methodName, HiddenFactoryState state)
    {
        var assemblyName = typeof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner).Assembly.GetName().Name;
        writer.WriteNamespace(new($"clr-namespace:RPF.Presentation.Tests;assembly={assemblyName}", "p"));
        writer.WriteStartObject(schema.GetXamlType(typeof(HiddenFactoryResult)));
        writer.WriteStartMember(XamlLanguage.FactoryMethod);
        writer.WriteValue($"p:{nameof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner)}.{methodName}");
        writer.WriteEndMember();
        writer.WriteStartMember(XamlLanguage.Arguments);
        writer.WriteValue(state);
        writer.WriteEndMember();
    }

    /// <summary>Checks successful factory identity and entry counts.</summary>
    /// <param name="writer">The completed writer.</param>
    /// <param name="state">The per-call observations.</param>
    /// <param name="expectedEntries">The expected number of method entries.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertHiddenFactoryResult(XamlObjectWriter writer, HiddenFactoryState state, int expectedEntries)
    {
        await Assert.That(state.Entries).IsEqualTo(expectedEntries);
        await Assert.That(state.Successes).IsEqualTo(1);
        await Assert.That(state.Result).IsNotNull();
        await Assert.That(writer.Result).IsSameReferenceAs(state.Result);
        await Assert.That(state.Result!.State).IsSameReferenceAs(state);
    }

    /// <summary>Stores observations for one qualified factory invocation.</summary>
    /// <param name="failFirst">Whether the first method entry fails with method access.</param>
    public sealed class HiddenFactoryState(bool failFirst)
    {
        /// <summary>Gets whether the first entry should fail.</summary>
        public bool FailFirst { get; } = failFirst;

        /// <summary>Gets the exact intentional transparent failure.</summary>
        public MethodAccessException Failure { get; } = new("hidden factory access");

        /// <summary>Gets or sets the number of factory entries.</summary>
        public int Entries { get; set; }

        /// <summary>Gets or sets the number of completed factory bodies.</summary>
        public int Successes { get; set; }

        /// <summary>Gets or sets the created result.</summary>
        public HiddenFactoryResult? Result { get; set; }
    }

    /// <summary>Contains the original factory argument state.</summary>
    /// <param name="state">The original factory state.</param>
    public sealed class HiddenFactoryResult(HiddenFactoryState state)
    {
        /// <summary>Gets the original factory state.</summary>
        public HiddenFactoryState State { get; } = state;
    }

    /// <summary>Reports the internal owner public to exercise authorization after transparent failure.</summary>
    private sealed class ReportedPublicHiddenFactorySchema : XamlSchemaContext
    {
        /// <inheritdoc/>
        public override XamlType GetXamlType(Type type) => type == typeof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner)
            ? new ReportedPublicHiddenFactoryType(this)
            : base.GetXamlType(type);
    }

    /// <summary>Reports a hidden CLR type as public for the schema override control.</summary>
    /// <param name="schema">The owning schema context.</param>
    private sealed class ReportedPublicHiddenFactoryType(XamlSchemaContext schema) : XamlType(typeof(XamlConstructionReentrancyParityInternalQualifiedFactoryOwner), schema)
    {
        /// <inheritdoc/>
        protected override bool LookupIsPublic() => true;
    }
}
