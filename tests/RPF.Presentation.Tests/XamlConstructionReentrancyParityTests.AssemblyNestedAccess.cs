// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks assembly-visible nested owners on elevated access paths.</summary>
/// <remarks>
/// Dispatch follows PartialTrustTolerantRuntime and DynamicMethodRuntime at dotnet/wpf
/// commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Grant expectations exercise the
/// bounded access model and are not native WPF permission or Native AOT receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Selects the public setter.</summary>
    private const int AssemblyNestedPublicSetter = 0;

    /// <summary>Selects the private setter.</summary>
    private const int AssemblyNestedPrivateSetter = 1;

    /// <summary>Selects the collection getter.</summary>
    private const int AssemblyNestedGetter = 2;

    /// <summary>Checks a public nested owner inside an internal ancestor.</summary>
    /// <param name="factory">Whether to invoke a factory instead of a constructor.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, HiddenAssemblyGrant, true)]
    [Arguments(false, HiddenWrongTypeGrant, true)]
    [Arguments(false, HiddenExactGrant, true)]
    [Arguments(false, HiddenOtherAssemblyGrant, false)]
    [Arguments(true, HiddenAssemblyGrant, true)]
    [Arguments(true, HiddenWrongTypeGrant, true)]
    [Arguments(true, HiddenExactGrant, true)]
    [Arguments(true, HiddenOtherAssemblyGrant, false)]
    public async Task AssemblyNestedConstructionHonorsGrant(bool factory, int grant, bool allowed)
    {
        var owner = typeof(AssemblyChainContainer.InternalBranch.Owner);
        await Assert.That(owner.IsNestedPublic).IsTrue();
        await Assert.That(owner.IsVisible).IsFalse();
        await Assert.That(typeof(AssemblyChainContainer.InternalBranch).IsNestedAssembly).IsTrue();
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(owner, grant);
        var state = new AssemblyChainState();
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            if (factory)
            {
                StartStickyFactory(writer, schema.GetXamlType(owner), nameof(AssemblyChainContainer.InternalBranch.Owner.Create), [state]);
            }
            else
            {
                StartStickyConstructor(writer, schema.GetXamlType(owner), [state]);
            }

            if (allowed)
            {
                writer.WriteEndObject();
                await Assert.That(state.ConstructorCalls).IsEqualTo(1);
                await Assert.That(state.FactoryCalls).IsEqualTo(factory ? 1 : 0);
                await Assert.That(writer.Result).IsTypeOf<AssemblyChainContainer.InternalBranch.Owner>();
                await Assert.That(((AssemblyChainContainer.InternalBranch.Owner)writer.Result!).Observations).IsSameReferenceAs(state);
                if (factory)
                {
                    await Assert.That(writer.Result).IsSameReferenceAs(state.FactoryResult);
                }

                return;
            }

            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.ConstructorCalls).IsEqualTo(0);
            await Assert.That(state.FactoryCalls).IsEqualTo(0);
            await Assert.That(state.FactoryResult).IsNull();
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Checks a protected-internal converter inside an internal ancestor.</summary>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(HiddenAssemblyGrant, true)]
    [Arguments(HiddenWrongTypeGrant, true)]
    [Arguments(HiddenExactGrant, true)]
    [Arguments(HiddenOtherAssemblyGrant, false)]
    public async Task AssemblyNestedConverterHonorsGrant(int grant, bool allowed)
    {
        var converter = typeof(AssemblyChainContainer.InternalBranch.Converter);
        await Assert.That(converter.IsNestedFamORAssem).IsTrue();
        await Assert.That(converter.IsVisible).IsFalse();
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(converter, grant);
        var state = new HiddenConverterState();
        using var scope = new HiddenConverterScope(state);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            var token = StartHiddenConverter(writer, schema, converter, state);
            if (allowed)
            {
                writer.WriteEndMember();
                writer.WriteEndObject();
                await AssertHiddenConverterResult(writer, state, token);
                await Assert.That(state.ConstructorCalls).IsEqualTo(1);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.ConstructorCalls).IsEqualTo(0);
            await Assert.That(state.ConvertCalls).IsEqualTo(0);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Checks elevated member access on the assembly-visible nested owner.</summary>
    /// <param name="member">The selected public, private-setter, or getter member.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(AssemblyNestedPublicSetter, HiddenAssemblyGrant, true)]
    [Arguments(AssemblyNestedPublicSetter, HiddenWrongTypeGrant, true)]
    [Arguments(AssemblyNestedPublicSetter, HiddenOtherAssemblyGrant, false)]
    [Arguments(AssemblyNestedPrivateSetter, HiddenAssemblyGrant, false)]
    [Arguments(AssemblyNestedPrivateSetter, HiddenWrongTypeGrant, false)]
    [Arguments(AssemblyNestedPrivateSetter, HiddenExactGrant, true)]
    [Arguments(AssemblyNestedGetter, HiddenAssemblyGrant, true)]
    [Arguments(AssemblyNestedGetter, HiddenExactGrant, true)]
    [Arguments(AssemblyNestedGetter, HiddenOtherAssemblyGrant, false)]
    public async Task AssemblyNestedMemberHonorsGrant(int member, int grant, bool allowed)
    {
        var state = new AssemblyChainState();
        var root = new AssemblyChainContainer.InternalBranch.Owner(state);
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(root.GetType(), grant);
        settings.RootObjectInstance = root;
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var seed = StartAssemblyNestedMemberRoot(writer, schema, root, state.Member);
            writer.WriteEndMember();
            await AssertHiddenMemberSeed(state.Member, seed);
            if (member == AssemblyNestedGetter)
            {
                await AssertAssemblyNestedGetter(writer, schema, root, state.Member, allowed);
                return;
            }

            await AssertAssemblyNestedSetter(writer, schema, root, state.Member, member, allowed);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Starts the supplied nested root and visible base seed setter.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="root">The supplied root.</param>
    /// <param name="state">The per-test observations.</param>
    /// <returns>The custom invoker observations.</returns>
    private static StickyRestrictedMemberState StartAssemblyNestedMemberRoot(
        XamlObjectWriter writer,
        XamlSchemaContext schema,
        AssemblyChainContainer.InternalBranch.Owner root,
        HiddenMemberState state)
    {
        var seed = new StickyRestrictedMemberState();
        var property = typeof(HiddenMemberSeedBase).GetProperty(nameof(HiddenMemberSeedBase.Seed))!;
        writer.WriteStartObject(schema.GetXamlType(root.GetType()));
        writer.WriteStartMember(new StickyRestrictedMember(property, schema, seed));
        writer.WriteValue(state.SeedValue);
        return seed;
    }

    /// <summary>Checks the selected nested setter and the original target and value.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="root">The supplied root.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="member">The selected setter.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertAssemblyNestedSetter(
        XamlObjectWriter writer,
        XamlSchemaContext schema,
        AssemblyChainContainer.InternalBranch.Owner root,
        HiddenMemberState state,
        int member,
        bool allowed)
    {
        var name = member == AssemblyNestedPrivateSetter
            ? nameof(AssemblyChainContainer.InternalBranch.Owner.PrivateValue)
            : nameof(AssemblyChainContainer.InternalBranch.Owner.PublicValue);
        var property = root.GetType().GetProperty(name)!;
        var value = new object();
        writer.WriteStartMember(new HiddenMemberDescriptor(property, schema, reportedPublic: false));
        writer.WriteValue(value);
        if (!allowed)
        {
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await AssertHiddenMemberDenied(writer, state, value, expectedEntries: 0);
            return;
        }

        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(state.Entries).IsEqualTo(1);
        await Assert.That(state.Successes).IsEqualTo(1);
        await Assert.That(state.Target).IsSameReferenceAs(root);
        await Assert.That(state.Value).IsSameReferenceAs(value);
        await Assert.That(writer.Result).IsSameReferenceAs(root);
    }

    /// <summary>Checks the nested getter and its existing collection identity.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="root">The supplied root.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertAssemblyNestedGetter(
        XamlObjectWriter writer,
        XamlSchemaContext schema,
        AssemblyChainContainer.InternalBranch.Owner root,
        HiddenMemberState state,
        bool allowed)
    {
        var property = root.GetType().GetProperty(nameof(AssemblyChainContainer.InternalBranch.Owner.Items))!;
        writer.WriteStartMember(new HiddenGetterDescriptor(property, schema));
        if (!allowed)
        {
            var exception = await Assert.That(() => writer.WriteGetObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.GetterCalls).IsEqualTo(0);
            await Assert.That(state.GetterResult).IsNull();
            return;
        }

        writer.WriteGetObject();
        var item = new object();
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteValue(item);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(state.GetterCalls).IsEqualTo(1);
        await Assert.That(state.GetterResult).IsSameReferenceAs(state.Items);
        await Assert.That(state.Items.Count).IsEqualTo(1);
        await Assert.That(state.Items[0]).IsSameReferenceAs(item);
        await Assert.That(writer.Result).IsSameReferenceAs(root);
    }

    /// <summary>Stores observations for the assembly-visible nested fixture.</summary>
    public sealed class AssemblyChainState
    {
        /// <summary>Gets the member observations.</summary>
        public HiddenMemberState Member { get; } = new(failFirst: false);

        /// <summary>Gets or sets constructor entries.</summary>
        public int ConstructorCalls { get; set; }

        /// <summary>Gets or sets factory entries.</summary>
        public int FactoryCalls { get; set; }

        /// <summary>Gets or sets the factory result.</summary>
        public object? FactoryResult { get; set; }

        /// <summary>Records a factory result using a visible return type.</summary>
        /// <param name="value">The original result.</param>
        /// <returns>The same result.</returns>
        public object Capture(object value) => FactoryResult = value;
    }

    /// <summary>Contains a mixed-accessibility nested fixture chain.</summary>
    public class AssemblyChainContainer
    {
        /// <summary>Gets or sets a marker on the nonsealed container.</summary>
        public int Marker { get; set; }

        /// <summary>Provides an internal ancestor for visible nested leaves.</summary>
        internal class InternalBranch
        {
            /// <summary>Gets or sets a marker on the nonsealed branch.</summary>
            internal int Marker { get; set; }

            /// <summary>Provides a public leaf with an internal ancestor.</summary>
            [System.Diagnostics.CodeAnalysis.SuppressMessage(
                "Design",
                "SST2324",
                Justification = "A public nested owner under an internal ancestor is required to test the CLR visibility chain.")]
            public sealed class Owner : HiddenMemberSeedBase
            {
                /// <summary>Initializes a new instance of the <see cref="Owner"/> class.</summary>
                /// <param name="state">The per-test observations.</param>
                internal Owner(AssemblyChainState state)
                    : base(state.Member)
                {
                    Observations = state;
                    state.ConstructorCalls++;
                }

                /// <summary>Gets the construction observations.</summary>
                public AssemblyChainState Observations { get; }

                /// <summary>Gets or sets the ordinary member value.</summary>
                public object? PublicValue
                {
                    get => State.Value;
                    set
                    {
                        State.Entries++;
                        State.Successes++;
                        State.Target = this;
                        State.Value = value;
                    }
                }

                /// <summary>Gets the value through a private setter.</summary>
                public object? PrivateValue
                {
                    get => PublicValue;
                    private set => PublicValue = value;
                }

                /// <summary>Gets the pre-existing collection.</summary>
                public List<object> Items
                {
                    get
                    {
                        State.GetterCalls++;
                        State.GetterResult = State.Items;
                        return State.Items;
                    }
                }

                /// <summary>Creates the owner through a visible return type.</summary>
                /// <param name="state">The per-test observations.</param>
                /// <returns>The created owner as an object.</returns>
                [System.Diagnostics.CodeAnalysis.SuppressMessage(
                    "Design",
                    "SST2324",
                    Justification = "A public factory on the hidden nested owner is required to test independent owner authorization.")]
                public static object Create(AssemblyChainState state)
                {
                    state.FactoryCalls++;
                    return state.Capture(new Owner(state));
                }

                /// <summary>Preserves the private setter for reflection.</summary>
                /// <param name="value">The value to assign.</param>
                internal void Preserve(object value) => PrivateValue = value;
            }

            /// <summary>Provides a protected-internal leaf with an internal ancestor.</summary>
            [System.Diagnostics.CodeAnalysis.SuppressMessage(
                "Design",
                "SST2324",
                Justification = "A protected-internal nested converter is required to test assembly-visible CLR type chains.")]
            protected internal sealed class Converter : HiddenConverterBase
            {
                /// <summary>Initializes a new instance of the <see cref="Converter"/> class.</summary>
                internal Converter() => RecordHiddenConverterConstructor();

                /// <summary>Preserves the internal constructor for reflection.</summary>
                /// <returns>The created converter.</returns>
                internal static Converter Preserve() => new();
            }
        }
    }
}
