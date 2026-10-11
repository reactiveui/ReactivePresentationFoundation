// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Xaml;

namespace RPF.Presentation.Tests;

/// <summary>Checks exact private access to non-generic nested owners.</summary>
/// <remarks>
/// Dispatch follows PartialTrustTolerantRuntime and DynamicMethodRuntime at dotnet/wpf
/// commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Grant expectations describe the
/// bounded supported access model and are not native WPF permission or AOT receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Checks exact type access before a nested constructor body executes.</summary>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(HiddenExactGrant, true)]
    [Arguments(HiddenAssemblyGrant, false)]
    [Arguments(HiddenWrongTypeGrant, false)]
    [Arguments(HiddenOtherAssemblyGrant, false)]
    public async Task NestedExactConstructorHonorsGrant(int grant, bool allowed)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(typeof(NestedExactOwner), grant);
        var state = new NestedExactState();
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            StartStickyConstructor(writer, schema.GetXamlType(typeof(NestedExactOwner)), [state]);
            if (allowed)
            {
                writer.WriteEndObject();
                await Assert.That(state.ConstructorCalls).IsEqualTo(1);
                await Assert.That(writer.Result).IsTypeOf<NestedExactOwner>();
                await Assert.That(((NestedExactOwner)writer.Result!).State).IsSameReferenceAs(state);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.ConstructorCalls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Checks exact type access before a nested converter constructor body executes.</summary>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(HiddenExactGrant, true)]
    [Arguments(HiddenAssemblyGrant, false)]
    [Arguments(HiddenWrongTypeGrant, false)]
    [Arguments(HiddenOtherAssemblyGrant, false)]
    public async Task NestedExactConverterHonorsGrant(int grant, bool allowed)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(typeof(NestedExactConverter), grant);
        var state = new HiddenConverterState();
        using var scope = new HiddenConverterScope(state);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            var token = StartHiddenConverter(writer, schema, typeof(NestedExactConverter), state);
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

    /// <summary>Checks exact type access before an unqualified nested factory body executes.</summary>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(HiddenExactGrant, true)]
    [Arguments(HiddenAssemblyGrant, false)]
    [Arguments(HiddenWrongTypeGrant, false)]
    [Arguments(HiddenOtherAssemblyGrant, false)]
    public async Task NestedExactFactoryHonorsGrant(int grant, bool allowed)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(typeof(NestedExactOwner), grant);
        var state = new NestedExactState();
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            StartStickyFactory(writer, schema.GetXamlType(typeof(NestedExactOwner)), "Create", [state]);
            if (allowed)
            {
                writer.WriteEndObject();
                await Assert.That(state.FactoryCalls).IsEqualTo(1);
                await Assert.That(state.ConstructorCalls).IsEqualTo(1);
                await Assert.That(writer.Result).IsTypeOf<NestedExactOwner>();
                await Assert.That(((NestedExactOwner)writer.Result!).State).IsSameReferenceAs(state);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.FactoryCalls).IsEqualTo(0);
            await Assert.That(state.ConstructorCalls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Rejects unsupported factory signature shapes before a nested owner body executes.</summary>
    /// <param name="methodName">The unsupported factory method.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments("CreateHiddenReturn")]
    [Arguments("CreateHiddenParameter")]
    public async Task NestedExactFactoryRejectsHiddenSignatureTypes(string methodName)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(typeof(NestedExactOwner), HiddenExactGrant);
        var state = new NestedExactState();
        var argument = methodName == "CreateHiddenParameter" ? NestedExactOwner.CreateDirect(state) : (object)state;
        state.ConstructorCalls = 0;
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            StartStickyFactory(writer, schema.GetXamlType(typeof(NestedExactOwner)), methodName, [argument]);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.FactoryCalls).IsEqualTo(0);
            await Assert.That(state.ConstructorCalls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A closed generic nested owner remains outside the bounded constructor cohort.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task NestedExactGenericConstructorIsRejected()
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(typeof(NestedGenericOwner<int>), HiddenExactGrant);
        var state = new NestedExactState();
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            StartStickyConstructor(writer, schema.GetXamlType(typeof(NestedGenericOwner<int>)), [state]);
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.ConstructorCalls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Checks exact owner grants for a nested setter and collection getter.</summary>
    /// <param name="getter">Whether to invoke the collection getter.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, HiddenExactGrant, true)]
    [Arguments(false, HiddenAssemblyGrant, false)]
    [Arguments(false, HiddenWrongTypeGrant, false)]
    [Arguments(false, HiddenOtherAssemblyGrant, false)]
    [Arguments(true, HiddenExactGrant, true)]
    [Arguments(true, HiddenAssemblyGrant, false)]
    [Arguments(true, HiddenWrongTypeGrant, false)]
    [Arguments(true, HiddenOtherAssemblyGrant, false)]
    public async Task NestedExactMemberHonorsGrant(bool getter, int grant, bool allowed)
    {
        var state = new HiddenMemberState(failFirst: false);
        var root = new NestedExactMemberOwner(state);
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(typeof(NestedExactMemberOwner), grant);
        settings.RootObjectInstance = root;
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            var seed = StartNestedExactMemberRoot(writer, schema, state);
            writer.WriteEndMember();
            await AssertHiddenMemberSeed(state, seed);
            if (getter)
            {
                await AssertNestedExactGetter(writer, schema, root, state, allowed);
                return;
            }

            await AssertNestedExactSetter(writer, schema, root, state, allowed);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Starts a nested supplied root and the visible base seed property.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="state">The per-test observations.</param>
    /// <returns>The seed invoker observations.</returns>
    private static StickyRestrictedMemberState StartNestedExactMemberRoot(XamlObjectWriter writer, XamlSchemaContext schema, HiddenMemberState state)
    {
        var seed = new StickyRestrictedMemberState();
        var property = typeof(HiddenMemberSeedBase).GetProperty(nameof(HiddenMemberSeedBase.Seed))!;
        writer.WriteStartObject(schema.GetXamlType(typeof(NestedExactMemberOwner)));
        writer.WriteStartMember(new StickyRestrictedMember(property, schema, seed));
        writer.WriteValue(state.SeedValue);
        return seed;
    }

    /// <summary>Checks nested setter authorization before its body is entered.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="root">The supplied root.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertNestedExactSetter(
        XamlObjectWriter writer,
        XamlSchemaContext schema,
        NestedExactMemberOwner root,
        HiddenMemberState state,
        bool allowed)
    {
        var property = typeof(NestedExactMemberOwner).GetProperty(nameof(NestedExactMemberOwner.Value))!;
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

    /// <summary>Checks nested getter authorization before retrieving its collection.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="root">The supplied root.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertNestedExactGetter(
        XamlObjectWriter writer,
        XamlSchemaContext schema,
        NestedExactMemberOwner root,
        HiddenMemberState state,
        bool allowed)
    {
        var property = typeof(NestedExactMemberOwner).GetProperty(nameof(NestedExactMemberOwner.Items))!;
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

    /// <summary>Stores per-call observations for nested construction.</summary>
    public sealed class NestedExactState
    {
        /// <summary>Gets or sets the nested constructor body count.</summary>
        public int ConstructorCalls { get; set; }

        /// <summary>Gets or sets the nested factory body count.</summary>
        public int FactoryCalls { get; set; }
    }

    /// <summary>Provides private nested construction and factory members.</summary>
    private sealed class NestedExactOwner
    {
        /// <summary>Initializes a new instance of the <see cref="NestedExactOwner"/> class.</summary>
        /// <param name="state">The per-call observations.</param>
        private NestedExactOwner(NestedExactState state)
        {
            State = state;
            state.ConstructorCalls++;
        }

        /// <summary>Gets the original constructor state.</summary>
        public NestedExactState State { get; }

        /// <summary>Creates an instance for the hidden-parameter negative control.</summary>
        /// <param name="state">The per-call observations.</param>
        /// <returns>The created owner.</returns>
        public static NestedExactOwner CreateDirect(NestedExactState state)
        {
            _ = (Func<Delegate[]>)Preserve;
            return new(state);
        }

        /// <summary>Preserves private factory overloads used by reflection.</summary>
        /// <returns>The retained delegates.</returns>
        private static Delegate[] Preserve() =>
        [
            (Func<NestedExactState, object>)Create,
            (Func<NestedExactState, NestedExactOwner>)CreateHiddenReturn,
            (Func<NestedExactOwner, object>)CreateHiddenParameter,
        ];

        /// <summary>Creates a nested owner through a visible return type.</summary>
        /// <param name="state">The per-call observations.</param>
        /// <returns>The created owner.</returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Performance",
            "CA1859",
            Justification = "The visible object return type is required to test the nested factory signature gate.")]
        private static object Create(NestedExactState state)
        {
            state.FactoryCalls++;
            return new NestedExactOwner(state);
        }

        /// <summary>Uses a hidden return type as a negative signature control.</summary>
        /// <param name="state">The per-call observations.</param>
        /// <returns>The created owner.</returns>
        private static NestedExactOwner CreateHiddenReturn(NestedExactState state)
        {
            state.FactoryCalls++;
            return new(state);
        }

        /// <summary>Uses a hidden parameter type as a negative signature control.</summary>
        /// <param name="owner">The original owner.</param>
        /// <returns>The same owner.</returns>
        [System.Diagnostics.CodeAnalysis.SuppressMessage(
            "Performance",
            "CA1859",
            Justification = "The visible object return type isolates the hidden parameter signature restriction.")]
        private static object CreateHiddenParameter(NestedExactOwner owner)
        {
            owner.State.FactoryCalls++;
            return owner;
        }
    }

    /// <summary>Provides a closed generic nested constructor restriction control.</summary>
    /// <typeparam name="T">The generic owner argument.</typeparam>
    private sealed class NestedGenericOwner<T>
    {
        /// <summary>Initializes a new instance of the <see cref="NestedGenericOwner{T}"/> class.</summary>
        /// <param name="state">The per-call observations.</param>
        private NestedGenericOwner(NestedExactState state)
        {
            _ = (Func<NestedExactState, NestedGenericOwner<T>>)Preserve;
            State = state;
            state.ConstructorCalls++;
        }

        /// <summary>Gets the constructor observations.</summary>
        public NestedExactState State { get; }

        /// <summary>Preserves the constructor for reflection.</summary>
        /// <param name="state">The constructor observations.</param>
        /// <returns>The constructed instance.</returns>
        private static NestedGenericOwner<T> Preserve(NestedExactState state) => new(state);
    }

    /// <summary>Provides private nested instance accessors on a supplied root.</summary>
    /// <param name="state">The per-test observations.</param>
    private sealed class NestedExactMemberOwner(HiddenMemberState state) : HiddenMemberSeedBase(state)
    {
        /// <summary>Gets the value through a private setter.</summary>
        public object? Value
        {
            get => State.Value;
            private set
            {
                State.Entries++;
                State.Successes++;
                State.Target = this;
                State.Value = value;
            }
        }

        /// <summary>Gets the pre-existing collection.</summary>
        public List<object> Items
        {
            get
            {
                _ = (Action<object>)Preserve;
                State.GetterCalls++;
                State.GetterResult = State.Items;
                return State.Items;
            }
        }

        /// <summary>Preserves the private setter for reflection.</summary>
        /// <param name="value">The value to assign.</param>
        private void Preserve(object value) => Value = value;
    }

    /// <summary>Provides a private nested converter with a private constructor.</summary>
    private sealed class NestedExactConverter : HiddenConverterBase
    {
        /// <summary>Initializes a new instance of the <see cref="NestedExactConverter"/> class.</summary>
        private NestedExactConverter()
        {
            _ = (Func<NestedExactConverter>)Preserve;
            RecordHiddenConverterConstructor();
        }

        /// <summary>Preserves the private constructor for reflection.</summary>
        /// <returns>The created converter.</returns>
        private static NestedExactConverter Preserve() => new();
    }
}
