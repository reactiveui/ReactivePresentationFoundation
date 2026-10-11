// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks shared constructor and factory access state against pinned WPF source.</summary>
/// <remarks>
/// Source-derived from PartialTrustTolerantRuntime.CreateInstance and CreateWithFactoryMethod,
/// and DynamicMethodRuntime.LoadArguments, at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d. These are not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>The marker recorded by the internal constructor.</summary>
    private const string StickyInternalConstructorMarker = "internal";

    /// <summary>The marker recorded by the private constructor.</summary>
    private const string StickyPrivateConstructorMarker = "private";

    /// <summary>Specifies that no constructor access is granted.</summary>
    private const int StickyConstructorNoGrant = 0;

    /// <summary>Specifies access to the constructor owner's assembly.</summary>
    private const int StickyConstructorAssemblyGrant = 1;

    /// <summary>Specifies private access to the exact constructor owner.</summary>
    private const int StickyConstructorPrivateGrant = 2;

    /// <summary>Specifies access to an unrelated assembly.</summary>
    private const int StickyConstructorUnrelatedGrant = 3;

    /// <summary>Factory fallback state controls later default constructor invocation.</summary>
    /// <param name="accessFailure">Whether the seed throws a method-access failure.</param>
    /// <param name="customInvoker">Whether the constructor type supplies a custom invoker.</param>
    /// <param name="freshWriter">Whether to construct with a fresh writer.</param>
    /// <param name="expectInvalidCast">Whether elevated unboxing should fail.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false, false, true)]
    [Arguments(false, false, false, false)]
    [Arguments(true, true, false, false)]
    [Arguments(true, false, true, false)]
    public async Task FactoryFallbackStateControlsLaterConstructor(bool accessFailure, bool customInvoker, bool freshWriter, bool expectInvalidCast)
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var seed = new StickyFactoryState(accessFailure);
        using var seededWriter = new XamlObjectWriter(schema, settings);
        try
        {
            StartStickyFactory(seededWriter, schema.GetXamlType(typeof(StickyFactoryRoot)), nameof(StickyFactoryRoot.Seed), [seed]);
            seededWriter.WriteEndObject();
            await Assert.That(seed.SeedCalls).IsEqualTo(StickySeedAttempts);
            await Assert.That(seededWriter.Result).IsSameReferenceAs(seed.SeedResult);
            seededWriter.Clear();
            using var otherWriter = freshWriter ? new XamlObjectWriter(schema, settings) : null;
            var writer = otherWriter ?? seededWriter;
            try
            {
                await AssertStickyConstructorAfterFactory(writer, schema, customInvoker, expectInvalidCast);
            }
            finally
            {
                writer.Clear();
            }
        }
        finally
        {
            seededWriter.Clear();
        }
    }

    /// <summary>A constructor access failure changes later nonpublic factory dispatch.</summary>
    /// <param name="accessFailure">Whether the constructor first throws a method-access error.</param>
    /// <param name="expectInvalidCast">Whether the later elevated factory rejects the original integer box.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, true)]
    [Arguments(false, false)]
    public async Task ConstructorFallbackStateControlsLaterFactory(bool accessFailure, bool expectInvalidCast)
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var seed = new StickyConstructorSeedState(accessFailure);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            StartStickyConstructor(writer, schema.GetXamlType(typeof(StickyConstructorSeedRoot)), [seed]);
            writer.WriteEndObject();
            await Assert.That(seed.Calls).IsEqualTo(StickySeedAttempts);
            await Assert.That(writer.Result).IsTypeOf<StickyConstructorSeedRoot>();
            await Assert.That(((StickyConstructorSeedRoot)writer.Result!).State).IsSameReferenceAs(seed);
            writer.Clear();
            await AssertFactoryAfterStickyConstructor(writer, schema, expectInvalidCast);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Constructor fallback honors assembly and exact private-type grants.</summary>
    /// <param name="privateConstructor">Whether to select the private constructor.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="authorized">Whether the selected constructor is accessible.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, StickyConstructorNoGrant, false)]
    [Arguments(true, StickyConstructorAssemblyGrant, false)]
    [Arguments(true, StickyConstructorPrivateGrant, true)]
    [Arguments(true, StickyConstructorUnrelatedGrant, false)]
    [Arguments(false, StickyConstructorNoGrant, false)]
    [Arguments(false, StickyConstructorAssemblyGrant, true)]
    [Arguments(false, StickyConstructorPrivateGrant, true)]
    [Arguments(false, StickyConstructorUnrelatedGrant, false)]
    public async Task ConstructorFallbackHonorsAccessGrant(bool privateConstructor, int grant, bool authorized)
    {
        var settings = await CreateStickyConstructorGrant(grant);
        var state = new StickyRestrictedConstructorState();
        using var writer = new XamlObjectWriter(new(), settings);
        try
        {
            var type = writer.SchemaContext.GetXamlType(typeof(StickyRestrictedConstructorRoot));
            object[] arguments = privateConstructor ? [state] : [state, StickyInternalConstructorMarker];
            StartStickyConstructor(writer, type, arguments);
            if (authorized)
            {
                writer.WriteEndObject();
                await Assert.That(state.Calls).IsEqualTo(1);
                await Assert.That(state.Kind).IsEqualTo(privateConstructor ? StickyPrivateConstructorMarker : StickyInternalConstructorMarker);
                await Assert.That(writer.Result).IsTypeOf<StickyRestrictedConstructorRoot>();
                await Assert.That(((StickyRestrictedConstructorRoot)writer.Result!).State).IsSameReferenceAs(state);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            if (grant == StickyConstructorNoGrant)
            {
                await Assert.That(exception!.InnerException).IsTypeOf<MissingMethodException>();
            }
            else
            {
                await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            }

            await Assert.That(state.Calls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A custom invoker still runs first and can request elevated constructor fallback.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task CustomConstructorInvokerAccessFailureRetriesElevatedAfterStickyFactory()
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var seed = new StickyFactoryState(accessFailure: true);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            StartStickyFactory(writer, schema.GetXamlType(typeof(StickyFactoryRoot)), nameof(StickyFactoryRoot.Seed), [seed]);
            writer.WriteEndObject();
            await Assert.That(seed.SeedCalls).IsEqualTo(StickySeedAttempts);
            await Assert.That(writer.Result).IsSameReferenceAs(seed.SeedResult);
            writer.Clear();
            var state = new StickyConstructorState();
            var type = new StickyFailingConstructorType(schema, state);
            await Assert.That(type.IsPublic).IsFalse();
            StartStickyConstructor(writer, type, [(long)StickyFactoryArgument, state]);
            writer.WriteEndObject();
            await Assert.That(state.InvokerCalls).IsEqualTo(1);
            await Assert.That(state.ConstructorCalls).IsEqualTo(1);
            await Assert.That(state.Number).IsEqualTo((long)StickyFactoryArgument);
            await Assert.That(writer.Result).IsTypeOf<StickyConstructorRoot>();
            await Assert.That(((StickyConstructorRoot)writer.Result!).State).IsSameReferenceAs(state);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates the requested constructor access grant.</summary>
    /// <param name="grant">The access grant kind.</param>
    /// <returns>The configured writer settings.</returns>
    private static async Task<XamlObjectWriterSettings> CreateStickyConstructorGrant(int grant)
    {
        var settings = new XamlObjectWriterSettings();
        if (grant == StickyConstructorNoGrant)
        {
            return settings;
        }

        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var privateGrant = grant == StickyConstructorPrivateGrant;
        var method = property!.PropertyType.GetMethod(privateGrant ? "PrivateAccessTo" : "AssemblyAccessTo", [privateGrant ? typeof(Type) : typeof(Assembly)]);
        await Assert.That(method).IsNotNull();
        object target = grant switch
        {
            StickyConstructorPrivateGrant => typeof(StickyRestrictedConstructorRoot),
            StickyConstructorUnrelatedGrant => typeof(string).Assembly,
            _ => typeof(StickyRestrictedConstructorRoot).Assembly,
        };
        var permission = method!.Invoke(null, [target]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
        return settings;
    }

    /// <summary>Exercises constructor dispatch after seeding the factory runtime.</summary>
    /// <param name="writer">The writer after its prior construction and Clear.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="customInvoker">Whether to supply an explicit invoker.</param>
    /// <param name="expectInvalidCast">Whether elevated argument validation should fail.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertStickyConstructorAfterFactory(XamlObjectWriter writer, XamlSchemaContext schema, bool customInvoker, bool expectInvalidCast)
    {
        var state = new StickyConstructorState();
        var type = new StickyConstructorType(schema, state, customInvoker);
        await Assert.That(type.IsPublic).IsFalse();
        StartStickyConstructor(writer, type, [StickyFactoryArgument, state]);
        if (expectInvalidCast)
        {
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<InvalidCastException>();
            await Assert.That(state.InvokerCalls).IsEqualTo(0);
            await Assert.That(state.ConstructorCalls).IsEqualTo(0);
            await Assert.That(writer.Result).IsNull();
            return;
        }

        writer.WriteEndObject();
        await Assert.That(state.InvokerCalls).IsEqualTo(customInvoker ? 1 : 0);
        await Assert.That(state.ConstructorCalls).IsEqualTo(1);
        await Assert.That(state.Number).IsEqualTo((long)StickyFactoryArgument);
        await Assert.That(writer.Result).IsTypeOf<StickyConstructorRoot>();
        await Assert.That(((StickyConstructorRoot)writer.Result!).State).IsSameReferenceAs(state);
        if (!customInvoker)
        {
            return;
        }

        await Assert.That(state.OriginalArgument).IsTypeOf<int>();
        await Assert.That((int)state.OriginalArgument!).IsEqualTo(StickyFactoryArgument);
    }

    /// <summary>Exercises factory dispatch after seeding the constructor runtime.</summary>
    /// <param name="writer">The writer after its prior construction and Clear.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="expectInvalidCast">Whether elevated argument validation should fail.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertFactoryAfterStickyConstructor(XamlObjectWriter writer, XamlSchemaContext schema, bool expectInvalidCast)
    {
        var state = new StickyFactoryState(accessFailure: true);
        var type = new StickyNonPublicType(schema);
        await Assert.That(type.IsPublic).IsFalse();
        StartStickyFactory(writer, type, nameof(StickyFactoryRoot.Widen), [StickyFactoryArgument, state]);
        if (expectInvalidCast)
        {
            var exception = await Assert.That(() => writer.WriteEndObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<InvalidCastException>();
            await Assert.That(state.WidenCalls).IsEqualTo(0);
            await Assert.That(state.WidenResult).IsNull();
            await Assert.That(writer.Result).IsNull();
            return;
        }

        writer.WriteEndObject();
        await Assert.That(state.WidenCalls).IsEqualTo(1);
        await Assert.That(state.ReceivedNumber).IsEqualTo((long)StickyFactoryArgument);
        await Assert.That(state.WidenResult).IsNotNull();
        await Assert.That(writer.Result).IsSameReferenceAs(state.WidenResult);
    }

    /// <summary>Writes a constructor with explicit original arguments.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="type">The declared constructed type.</param>
    /// <param name="arguments">The original arguments.</param>
    private static void StartStickyConstructor(XamlObjectWriter writer, XamlType type, object[] arguments)
    {
        writer.WriteStartObject(type);
        writer.WriteStartMember(XamlLanguage.Arguments);
        foreach (var argument in arguments)
        {
            writer.WriteValue(argument);
        }

        writer.WriteEndMember();
    }

    /// <summary>Records entry to a private or internal constructor.</summary>
    public sealed class StickyRestrictedConstructorState
    {
        /// <summary>Gets or sets the number of constructor entries.</summary>
        public int Calls { get; set; }

        /// <summary>Gets or sets the selected constructor marker.</summary>
        public string? Kind { get; set; }
    }

    /// <summary>Provides private and internal constructors for access checks.</summary>
    public sealed class StickyRestrictedConstructorRoot
    {
        /// <summary>Initializes a new instance of the <see cref="StickyRestrictedConstructorRoot"/> class.</summary>
        /// <param name="state">The test-local invocation state.</param>
        /// <param name="kind">The selected constructor marker.</param>
        internal StickyRestrictedConstructorRoot(StickyRestrictedConstructorState state, string kind)
        {
            State = state;
            state.Calls++;
            state.Kind = kind;
        }

        /// <summary>Initializes a new instance of the <see cref="StickyRestrictedConstructorRoot"/> class.</summary>
        /// <param name="state">The test-local constructor state.</param>
        private StickyRestrictedConstructorRoot(StickyRestrictedConstructorState state)
            : this(state, StickyPrivateConstructorMarker)
        {
        }

        /// <summary>Gets the test-local constructor state.</summary>
        public StickyRestrictedConstructorState State { get; }

        /// <summary>Preserves both constructor signatures for reflection.</summary>
        /// <param name="state">The supplied constructor state.</param>
        /// <param name="usePrivate">Whether to select the private constructor.</param>
        /// <returns>The constructed fixture.</returns>
        public static StickyRestrictedConstructorRoot Preserve(StickyRestrictedConstructorState state, bool usePrivate) =>
            usePrivate ? new(state) : new(state, StickyInternalConstructorMarker);
    }

    /// <summary>Records constructor dispatch for one test.</summary>
    public sealed class StickyConstructorState
    {
        /// <summary>Gets or sets the custom invoker entry count.</summary>
        public int InvokerCalls { get; set; }

        /// <summary>Gets or sets the constructor entry count.</summary>
        public int ConstructorCalls { get; set; }

        /// <summary>Gets or sets the numeric value received by the constructor.</summary>
        public long Number { get; set; }

        /// <summary>Gets or sets the original argument seen by the custom invoker.</summary>
        public object? OriginalArgument { get; set; }
    }

    /// <summary>Records a constructor fallback seed.</summary>
    public sealed class StickyConstructorSeedState
    {
        /// <summary>Initializes a new instance of the <see cref="StickyConstructorSeedState"/> class.</summary>
        /// <param name="accessFailure">Whether to throw a method-access error first.</param>
        public StickyConstructorSeedState(bool accessFailure) => FirstFailure = accessFailure
            ? new MethodAccessException("constructor seed access")
            : new MissingMethodException("constructor seed missing");

        /// <summary>Gets the failure raised on the initial constructor attempt.</summary>
        public Exception FirstFailure { get; }

        /// <summary>Gets or sets the constructor entry count.</summary>
        public int Calls { get; set; }
    }

    /// <summary>Records a widened constructor argument and the resulting object.</summary>
    public sealed class StickyConstructorRoot
    {
        /// <summary>Initializes a new instance of the <see cref="StickyConstructorRoot"/> class.</summary>
        /// <param name="number">The constructor's long value.</param>
        /// <param name="state">The per-test construction state.</param>
        public StickyConstructorRoot(long number, StickyConstructorState state)
        {
            State = state;
            state.ConstructorCalls++;
            state.Number = number;
        }

        /// <summary>Gets the per-test construction state.</summary>
        public StickyConstructorState State { get; }
    }

    /// <summary>Seeds runtime fallback by failing its first constructor invocation.</summary>
    public sealed class StickyConstructorSeedRoot
    {
        /// <summary>Initializes a new instance of the <see cref="StickyConstructorSeedRoot"/> class.</summary>
        /// <param name="state">The per-test seed state.</param>
        public StickyConstructorSeedRoot(StickyConstructorSeedState state)
        {
            State = state;
            state.Calls++;
            if (state.Calls != 1)
            {
                return;
            }

            throw state.FirstFailure;
        }

        /// <summary>Gets the per-test seed state.</summary>
        public StickyConstructorSeedState State { get; }
    }

    /// <summary>Uses a failing custom invoker for a nonpublic schema constructor type.</summary>
    /// <param name="schema">The owning schema context.</param>
    /// <param name="state">The isolated invocation state.</param>
    private sealed class StickyFailingConstructorType(XamlSchemaContext schema, StickyConstructorState state)
        : XamlType(typeof(StickyConstructorRoot), schema)
    {
        /// <summary>The custom constructor invoker.</summary>
        private StickyFailingConstructorInvoker? _invoker;

        /// <inheritdoc/>
        protected override bool LookupIsPublic() => false;

        /// <inheritdoc/>
        protected override XamlTypeInvoker LookupInvoker() => _invoker ??= new(this, state);
    }

    /// <summary>Throws a method-access failure from the custom constructor invoker.</summary>
    /// <param name="type">The schema type whose constructor is requested.</param>
    /// <param name="state">The isolated invocation state.</param>
    private sealed class StickyFailingConstructorInvoker(XamlType type, StickyConstructorState state) : XamlTypeInvoker(type)
    {
        /// <inheritdoc/>
        public override object CreateInstance(object[] arguments)
        {
            state.InvokerCalls++;
            state.OriginalArgument = arguments[0];
            throw new MethodAccessException("custom constructor invoker access");
        }
    }

    /// <summary>Reports a public CLR constructor type as nonpublic to the XAML runtime.</summary>
    /// <param name="schema">The owning schema context.</param>
    /// <param name="state">The isolated invocation state.</param>
    /// <param name="customInvoker">Whether to supply a custom constructor invoker.</param>
    private sealed class StickyConstructorType(XamlSchemaContext schema, StickyConstructorState state, bool customInvoker)
        : XamlType(typeof(StickyConstructorRoot), schema)
    {
        /// <summary>The optional custom constructor invoker.</summary>
        private StickyConstructorInvoker? _invoker;

        /// <inheritdoc/>
        protected override bool LookupIsPublic() => false;

        /// <inheritdoc/>
        protected override XamlTypeInvoker LookupInvoker() => customInvoker ? (_invoker ??= new(this, state)) : base.LookupInvoker();
    }

    /// <summary>Creates a constructor root through a custom schema invoker.</summary>
    /// <param name="type">The schema type whose constructor is requested.</param>
    /// <param name="state">The isolated invocation state.</param>
    private sealed class StickyConstructorInvoker(XamlType type, StickyConstructorState state) : XamlTypeInvoker(type)
    {
        /// <inheritdoc/>
        public override object CreateInstance(object[] arguments)
        {
            state.InvokerCalls++;
            state.OriginalArgument = arguments[0];
            return new StickyConstructorRoot((int)arguments[0], state);
        }
    }
}
