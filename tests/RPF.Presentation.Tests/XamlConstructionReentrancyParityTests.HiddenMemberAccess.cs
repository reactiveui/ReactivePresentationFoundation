// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks setter access on a supplied internal root against pinned WPF source.</summary>
/// <remarks>
/// Dispatch follows PartialTrustTolerantRuntime.SetValue at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Grant expectations exercise the bounded
/// supported access model and are not native WPF or Native AOT receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Checks internal owner and setter visibility after an earlier access denial.</summary>
    /// <param name="propertyName">The reflected property to write.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether the setter is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PublicValue), HiddenAssemblyGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PublicValue), HiddenWrongTypeGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PublicValue), HiddenExactGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PublicValue), HiddenOtherAssemblyGrant, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.InternalValue), HiddenAssemblyGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.InternalValue), HiddenWrongTypeGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.InternalValue), HiddenExactGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.InternalValue), HiddenOtherAssemblyGrant, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PrivateValue), HiddenAssemblyGrant, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PrivateValue), HiddenWrongTypeGrant, false)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PrivateValue), HiddenExactGrant, true)]
    [Arguments(nameof(XamlConstructionReentrancyParityInternalMemberOwner.PrivateValue), HiddenOtherAssemblyGrant, false)]
    public async Task HiddenOwnerSetterHonorsGrant(string propertyName, int grant, bool allowed)
    {
        var state = new HiddenMemberState(failFirst: false);
        var root = new XamlConstructionReentrancyParityInternalMemberOwner(state);
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenMemberSettings(root, grant);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var seed = StartHiddenMemberRoot(writer, schema, state);
            writer.WriteEndMember();
            await AssertHiddenMemberSeed(state, seed);
            var value = new object();
            WriteHiddenMemberValue(writer, schema, propertyName, value, reportedPublic: false);
            if (allowed)
            {
                writer.WriteEndMember();
                writer.WriteEndObject();
                await AssertHiddenMemberResult(writer, root, state, value, expectedEntries: 1);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await AssertHiddenMemberDenied(writer, state, value, expectedEntries: 0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A custom invoker checks the hidden owner when transparent setter invocation fails.</summary>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether elevated retry is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(HiddenAssemblyGrant, true)]
    [Arguments(HiddenOtherAssemblyGrant, false)]
    public async Task CustomHiddenSetterInvokerChecksOwnerOnRetry(int grant, bool allowed)
    {
        var state = new HiddenMemberState(failFirst: true);
        var root = new XamlConstructionReentrancyParityInternalMemberOwner(state);
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenMemberSettings(root, grant);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var seed = StartHiddenMemberRoot(writer, schema, state);
            writer.WriteEndMember();
            await AssertHiddenMemberSeed(state, seed);
            var value = new object();
            WriteHiddenMemberValue(writer, schema, nameof(XamlConstructionReentrancyParityInternalMemberOwner.PublicValue), value, reportedPublic: true);
            if (allowed)
            {
                writer.WriteEndMember();
                writer.WriteEndObject();
                await AssertHiddenMemberResult(writer, root, state, value, expectedEntries: 2);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await AssertHiddenMemberDenied(writer, state, value, expectedEntries: 1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Without an access grant a custom invoker failure does not retry the setter.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task HiddenMemberSeedWithoutGrantDoesNotRetry()
    {
        var state = new HiddenMemberState(failFirst: false);
        var root = new XamlConstructionReentrancyParityInternalMemberOwner(state);
        var schema = new XamlSchemaContext();
        using var writer = new XamlObjectWriter(schema, new XamlObjectWriterSettings { RootObjectInstance = root });
        try
        {
            var seed = StartHiddenMemberRoot(writer, schema, state);
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsSameReferenceAs(seed.AccessFailure);
            await Assert.That(seed.InvokerCalls).IsEqualTo(1);
            await Assert.That(state.SeedCalls).IsEqualTo(0);
            await Assert.That(state.Entries).IsEqualTo(0);
            await Assert.That(state.Successes).IsEqualTo(0);
            await Assert.That(state.Value).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates writer settings for the supplied hidden root and grant.</summary>
    /// <param name="root">The root instance.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <returns>The writer settings.</returns>
    private static async Task<XamlObjectWriterSettings> CreateHiddenMemberSettings(XamlConstructionReentrancyParityInternalMemberOwner root, int grant)
    {
        var settings = await CreateHiddenConverterSettings(typeof(XamlConstructionReentrancyParityInternalMemberOwner), grant);
        settings.RootObjectInstance = root;
        return settings;
    }

    /// <summary>Starts the supplied root and a custom-invoker seed property.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="state">The per-test observations.</param>
    /// <returns>The seed invoker observations.</returns>
    private static StickyRestrictedMemberState StartHiddenMemberRoot(XamlObjectWriter writer, XamlSchemaContext schema, HiddenMemberState state)
    {
        var seed = new StickyRestrictedMemberState();
        var property = typeof(HiddenMemberSeedBase).GetProperty(nameof(HiddenMemberSeedBase.Seed))!;
        writer.WriteStartObject(schema.GetXamlType(typeof(XamlConstructionReentrancyParityInternalMemberOwner)));
        writer.WriteStartMember(new StickyRestrictedMember(property, schema, seed));
        writer.WriteValue(state.SeedValue);
        return seed;
    }

    /// <summary>Writes one reflected property value with controlled schema visibility.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="propertyName">The property to write.</param>
    /// <param name="value">The original input value.</param>
    /// <param name="reportedPublic">The member visibility reported by the schema.</param>
    private static void WriteHiddenMemberValue(XamlObjectWriter writer, XamlSchemaContext schema, string propertyName, object value, bool reportedPublic)
    {
        var property = typeof(XamlConstructionReentrancyParityInternalMemberOwner).GetProperty(propertyName)!;
        writer.WriteStartMember(new HiddenMemberDescriptor(property, schema, reportedPublic));
        writer.WriteValue(value);
    }

    /// <summary>Checks that the public-base setter seeded shared access denial.</summary>
    /// <param name="state">The per-test observations.</param>
    /// <param name="seed">The seed invoker observations.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertHiddenMemberSeed(HiddenMemberState state, StickyRestrictedMemberState seed)
    {
        await Assert.That(seed.InvokerCalls).IsEqualTo(1);
        await Assert.That(state.SeedCalls).IsEqualTo(1);
        await Assert.That(state.ReceivedSeed).IsSameReferenceAs(state.SeedValue);
    }

    /// <summary>Checks successful setter execution and original target and value identity.</summary>
    /// <param name="writer">The completed writer.</param>
    /// <param name="root">The supplied root.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="value">The original input value.</param>
    /// <param name="expectedEntries">The expected number of setter entries.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertHiddenMemberResult(
        XamlObjectWriter writer,
        XamlConstructionReentrancyParityInternalMemberOwner root,
        HiddenMemberState state,
        object value,
        int expectedEntries)
    {
        await Assert.That(state.Entries).IsEqualTo(expectedEntries);
        await Assert.That(state.Successes).IsEqualTo(1);
        await Assert.That(state.Target).IsSameReferenceAs(root);
        await Assert.That(state.Value).IsSameReferenceAs(value);
        await Assert.That(writer.Result).IsSameReferenceAs(root);
    }

    /// <summary>Checks denied execution and the pending writer value.</summary>
    /// <param name="writer">The writer after the failed write.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="value">The original input value.</param>
    /// <param name="expectedEntries">The expected number of setter entries.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertHiddenMemberDenied(XamlObjectWriter writer, HiddenMemberState state, object value, int expectedEntries)
    {
        await Assert.That(state.Entries).IsEqualTo(expectedEntries);
        await Assert.That(state.Successes).IsEqualTo(0);
        await Assert.That(state.Target).IsNull();
        await Assert.That(state.Value).IsNull();
        await Assert.That(writer.Result).IsSameReferenceAs(value);
    }

    /// <summary>Holds all observations for one supplied-root setter scenario.</summary>
    /// <param name="failFirst">Whether the first public setter entry throws.</param>
    public sealed class HiddenMemberState(bool failFirst)
    {
        /// <summary>Gets whether the first public setter entry fails.</summary>
        public bool FailFirst { get; } = failFirst;

        /// <summary>Gets the intentional transparent setter failure.</summary>
        public MethodAccessException Failure { get; } = new("hidden member access");

        /// <summary>Gets the seed value.</summary>
        public object SeedValue { get; } = new();

        /// <summary>Gets or sets the value accepted by the seed setter.</summary>
        public object? ReceivedSeed { get; set; }

        /// <summary>Gets or sets the seed setter entry count.</summary>
        public int SeedCalls { get; set; }

        /// <summary>Gets or sets the hidden setter entry count.</summary>
        public int Entries { get; set; }

        /// <summary>Gets or sets the successful hidden setter count.</summary>
        public int Successes { get; set; }

        /// <summary>Gets or sets the hidden setter target.</summary>
        public object? Target { get; set; }

        /// <summary>Gets the collection used by the hidden getter.</summary>
        public List<object> Items { get; } = new();

        /// <summary>Gets or sets the collection returned by the getter.</summary>
        public object? GetterResult { get; set; }

        /// <summary>Gets or sets the hidden getter entry count.</summary>
        public int GetterCalls { get; set; }

        /// <summary>Gets or sets the accepted hidden setter value.</summary>
        public object? Value { get; set; }
    }

    /// <summary>Provides a visible base setter used to seed shared access denial.</summary>
    /// <param name="state">The per-test observations.</param>
    public class HiddenMemberSeedBase(HiddenMemberState state)
    {
        /// <summary>Gets the per-test observations.</summary>
        public HiddenMemberState State { get; } = state;

        /// <summary>Gets or sets the seed value.</summary>
        public object? Seed
        {
            get => State.ReceivedSeed;
            set
            {
                State.SeedCalls++;
                State.ReceivedSeed = value;
            }
        }
    }

    /// <summary>Forwards through a custom invoker to select the transparent path first.</summary>
    /// <param name="member">The reflected member.</param>
    private sealed class HiddenForwardingMemberInvoker(XamlMember member) : XamlMemberInvoker(member)
    {
    }

    /// <summary>Controls setter visibility and optionally supplies a custom forwarding invoker.</summary>
    /// <param name="property">The reflected property.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="reportedPublic">The reported setter visibility.</param>
    private sealed class HiddenMemberDescriptor(PropertyInfo property, XamlSchemaContext schema, bool reportedPublic) : XamlMember(property, schema)
    {
        /// <inheritdoc/>
        protected override bool LookupIsWritePublic() => reportedPublic;

        /// <inheritdoc/>
        protected override XamlMemberInvoker LookupInvoker() => reportedPublic ? new HiddenForwardingMemberInvoker(this) : base.LookupInvoker();
    }
}
