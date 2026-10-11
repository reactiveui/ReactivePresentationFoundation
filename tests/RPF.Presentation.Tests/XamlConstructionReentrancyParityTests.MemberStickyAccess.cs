// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Security;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks shared member access state against the pinned WPF runtime.</summary>
/// <remarks>
/// Source-derived from PartialTrustTolerantRuntime.GetValue and SetValue, ClrObjectRuntime,
/// DynamicMethodRuntime, and CriticalExceptions at dotnet/wpf commit
/// 4726a1a94599e1c2aa090f5326e2ca930f016c7d; not native runtime receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Selects the private setter access test.</summary>
    private const int StickyPrivateSetter = 0;

    /// <summary>Selects the internal setter access test.</summary>
    private const int StickyInternalSetter = 1;

    /// <summary>Selects the public setter access test.</summary>
    private const int StickyPublicSetter = 2;

    /// <summary>Specifies private access to a different type in the same assembly.</summary>
    private const int StickyWrongPrivateTypeGrant = 4;

    /// <summary>Seeds method-access denial through a factory.</summary>
    private const int StickyMemberFactorySeed = 0;

    /// <summary>Seeds method-access denial through a constructor.</summary>
    private const int StickyMemberConstructorSeed = 1;

    /// <summary>Seeds only missing-method fallback through a factory.</summary>
    private const int StickyMemberMissingSeed = 2;

    /// <summary>Uses the default reflected member invoker.</summary>
    private const int StickyMemberDefaultInvoker = 0;

    /// <summary>Uses a custom invoker that delegates successfully.</summary>
    private const int StickyMemberCustomInvoker = 1;

    /// <summary>Throws a method-access failure from the custom invoker.</summary>
    private const int StickyMemberAccessFailure = 2;

    /// <summary>Throws a direct security failure from the custom invoker.</summary>
    private const int StickyMemberSecurityFailure = 3;

    /// <summary>Throws a reflection-wrapped security failure from the custom invoker.</summary>
    private const int StickyMemberWrappedSecurityFailure = 4;

    /// <summary>Throws a missing-method failure from the custom invoker.</summary>
    private const int StickyMemberMissingFailure = 5;

    /// <summary>Factory and constructor fallback state controls reflected setter dispatch.</summary>
    /// <param name="seedKind">The origin and kind of initial retry.</param>
    /// <param name="publicMember">Whether the schema reports the setter public.</param>
    /// <param name="customInvoker">Whether a custom member invoker is used.</param>
    /// <param name="freshWriter">Whether to use a new writer after seeding.</param>
    /// <param name="expectInvalidCast">Whether elevated unboxing rejects the integer.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(StickyMemberFactorySeed, false, false, false, true)]
    [Arguments(StickyMemberConstructorSeed, false, false, false, true)]
    [Arguments(StickyMemberMissingSeed, false, false, false, false)]
    [Arguments(StickyMemberFactorySeed, true, false, false, false)]
    [Arguments(StickyMemberFactorySeed, false, true, false, false)]
    [Arguments(StickyMemberFactorySeed, false, false, true, false)]
    public async Task StickyConstructionStateControlsSetter(int seedKind, bool publicMember, bool customInvoker, bool freshWriter, bool expectInvalidCast)
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        using var seededWriter = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedStickyMemberWriter(seededWriter, schema, seedKind);
            seededWriter.Clear();
            using var otherWriter = freshWriter ? new XamlObjectWriter(schema, settings) : null;
            var writer = otherWriter ?? seededWriter;
            try
            {
                await AssertStickySetter(writer, schema, publicMember, customInvoker, expectInvalidCast);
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

    /// <summary>Member failures distinguish method access, direct security, wrapped security and missing methods.</summary>
    /// <param name="behavior">The custom invoker failure to raise.</param>
    /// <param name="expectRetry">Whether WPF retries the real setter with elevated access.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(StickyMemberAccessFailure, true)]
    [Arguments(StickyMemberSecurityFailure, true)]
    [Arguments(StickyMemberWrappedSecurityFailure, false)]
    [Arguments(StickyMemberMissingFailure, false)]
    public async Task MemberInvokerFailureControlsLaterFactoryState(int behavior, bool expectRetry)
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        var state = new StickyMemberState(behavior);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            StartStickyMemberRoot(writer, schema, state);
            var member = new StickySetterMember(schema, state, publicMember: false, behavior);
            writer.WriteStartMember(member);
            writer.WriteValue((long)StickyFactoryArgument);
            await CompleteStickyFailingSetter(writer, state, behavior, expectRetry);
            writer.Clear();
            await AssertFactoryAfterStickyConstructor(writer, schema, expectInvalidCast: expectRetry);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Getter exception wrapping identifies transparent and elevated invocation.</summary>
    /// <param name="sticky">Whether a previous factory call sets the access-denied flag.</param>
    /// <param name="publicMember">Whether the getter metadata reports public visibility.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, false)]
    [Arguments(true, true)]
    [Arguments(false, false)]
    public async Task StickyStateControlsGetterInvocation(bool sticky, bool publicMember)
    {
        var schema = new XamlSchemaContext();
        var settings = new XamlObjectWriterSettings();
        await ConfigureFactoryAccess(settings, AssemblyFactoryAccess);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedStickyMemberWriter(writer, schema, sticky ? StickyMemberFactorySeed : StickyMemberMissingSeed);
            writer.Clear();
            var state = new StickyMemberState(StickyMemberDefaultInvoker);
            StartStickyMemberRoot(writer, schema, state);
            var member = new StickyGetterMember(schema, publicMember);
            writer.WriteStartMember(member);
            var exception = await Assert.That(() => writer.WriteGetObject()).Throws<XamlObjectWriterException>();
            await Assert.That(state.GetterCalls).IsEqualTo(1);
            Exception expected = sticky && !publicMember ? state.GetterInner : state.GetterWrapper;
            await Assert.That(exception!.InnerException).IsSameReferenceAs(expected);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Private and internal setter fallback honors the exact access grant.</summary>
    /// <param name="setter">The accessor visibility to exercise.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="authorized">Whether the accessor should run.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(StickyPrivateSetter, StickyConstructorNoGrant, false)]
    [Arguments(StickyPrivateSetter, StickyConstructorAssemblyGrant, false)]
    [Arguments(StickyPrivateSetter, StickyConstructorPrivateGrant, true)]
    [Arguments(StickyPrivateSetter, StickyConstructorUnrelatedGrant, false)]
    [Arguments(StickyPrivateSetter, StickyWrongPrivateTypeGrant, false)]
    [Arguments(StickyInternalSetter, StickyConstructorNoGrant, false)]
    [Arguments(StickyInternalSetter, StickyConstructorAssemblyGrant, true)]
    [Arguments(StickyInternalSetter, StickyConstructorPrivateGrant, true)]
    [Arguments(StickyInternalSetter, StickyConstructorUnrelatedGrant, false)]
    [Arguments(StickyInternalSetter, StickyWrongPrivateTypeGrant, true)]
    [Arguments(StickyPublicSetter, StickyConstructorNoGrant, true)]
    [Arguments(StickyPublicSetter, StickyConstructorUnrelatedGrant, true)]
    public async Task RestrictedSetterFallbackHonorsGrant(int setter, int grant, bool authorized)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateStickyMemberGrant(grant);
        var state = new StickyRestrictedMemberState();
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            StartStickyConstructor(writer, schema.GetXamlType(typeof(StickyRestrictedMemberRoot)), [state]);
            var member = CreateStickyRestrictedMember(setter, schema, state);
            object value = (long)StickyFactoryArgument;
            writer.WriteStartMember(member);
            writer.WriteValue(value);
            if (authorized)
            {
                writer.WriteEndMember();
                writer.WriteEndObject();
                await Assert.That(state.InvokerCalls).IsEqualTo(setter == StickyPublicSetter ? 0 : 1);
                await Assert.That(state.SetterCalls).IsEqualTo(1);
                await Assert.That(state.Number).IsEqualTo((long)StickyFactoryArgument);
                await Assert.That(writer.Result).IsTypeOf<StickyRestrictedMemberRoot>();
                await Assert.That(((StickyRestrictedMemberRoot)writer.Result!).State).IsSameReferenceAs(state);
                return;
            }

            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.InvokerCalls).IsEqualTo(1);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
            await Assert.That(state.Number).IsEqualTo(0L);
            await Assert.That(writer.Result).IsTypeOf<long>();
            await Assert.That((long)writer.Result!).IsEqualTo((long)StickyFactoryArgument);
            await Assert.That(writer.Result).IsSameReferenceAs(value);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates the selected reflected setter member for the grant test.</summary>
    /// <param name="setter">The setter visibility to exercise.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-test accessor state.</param>
    /// <returns>The reflected setter member.</returns>
    private static XamlMember CreateStickyRestrictedMember(int setter, XamlSchemaContext schema, StickyRestrictedMemberState state)
    {
        var property = typeof(StickyRestrictedMemberRoot).GetProperty(setter switch
        {
            StickyPrivateSetter => nameof(StickyRestrictedMemberRoot.PrivateValue),
            StickyInternalSetter => nameof(StickyRestrictedMemberRoot.InternalValue),
            _ => nameof(StickyRestrictedMemberRoot.PublicValue),
        })!;
        return setter == StickyPublicSetter
            ? new XamlMember(property, schema)
            : new StickyRestrictedMember(property, schema, state);
    }

    /// <summary>Creates the access grant used for restricted member invocation.</summary>
    /// <param name="grant">The selected access grant.</param>
    /// <returns>The configured writer settings.</returns>
    private static async Task<XamlObjectWriterSettings> CreateStickyMemberGrant(int grant)
    {
        var settings = new XamlObjectWriterSettings();
        if (grant == StickyConstructorNoGrant)
        {
            return settings;
        }

        var property = typeof(XamlObjectWriterSettings).GetProperty("AccessLevel");
        await Assert.That(property).IsNotNull();
        var privateGrant = grant is StickyConstructorPrivateGrant or StickyWrongPrivateTypeGrant;
        var method = property!.PropertyType.GetMethod(privateGrant ? "PrivateAccessTo" : "AssemblyAccessTo", [privateGrant ? typeof(Type) : typeof(Assembly)]);
        await Assert.That(method).IsNotNull();
        object target = grant switch
        {
            StickyConstructorPrivateGrant => typeof(StickyRestrictedMemberRoot),
            StickyWrongPrivateTypeGrant => typeof(StickyMemberRoot),
            StickyConstructorUnrelatedGrant => typeof(string).Assembly,
            _ => typeof(StickyRestrictedMemberRoot).Assembly,
        };
        var permission = method!.Invoke(null, [target]);
        await Assert.That(permission).IsNotNull();
        property.SetValue(settings, permission);
        return settings;
    }

    /// <summary>Seeds fallback using an existing per-instance factory or constructor fixture.</summary>
    /// <param name="writer">The writer to seed.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="seedKind">The requested seed path.</param>
    /// <returns>The assertion task.</returns>
    private static async Task SeedStickyMemberWriter(XamlObjectWriter writer, XamlSchemaContext schema, int seedKind)
    {
        if (seedKind == StickyMemberConstructorSeed)
        {
            var constructor = new StickyConstructorSeedState(accessFailure: true);
            StartStickyConstructor(writer, schema.GetXamlType(typeof(StickyConstructorSeedRoot)), [constructor]);
            writer.WriteEndObject();
            await Assert.That(constructor.Calls).IsEqualTo(StickySeedAttempts);
            await Assert.That(writer.Result).IsTypeOf<StickyConstructorSeedRoot>();
            return;
        }

        var factory = new StickyFactoryState(accessFailure: seedKind == StickyMemberFactorySeed);
        StartStickyFactory(writer, schema.GetXamlType(typeof(StickyFactoryRoot)), nameof(StickyFactoryRoot.Seed), [factory]);
        writer.WriteEndObject();
        await Assert.That(factory.SeedCalls).IsEqualTo(StickySeedAttempts);
        await Assert.That(writer.Result).IsSameReferenceAs(factory.SeedResult);
    }

    /// <summary>Writes and verifies the setter after the selected seed.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="publicMember">Whether the setter reports public metadata.</param>
    /// <param name="customInvoker">Whether to use a custom invoker.</param>
    /// <param name="expectInvalidCast">Whether elevated argument validation fails.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertStickySetter(XamlObjectWriter writer, XamlSchemaContext schema, bool publicMember, bool customInvoker, bool expectInvalidCast)
    {
        var behavior = customInvoker ? StickyMemberCustomInvoker : StickyMemberDefaultInvoker;
        var state = new StickyMemberState(behavior);
        StartStickyMemberRoot(writer, schema, state);
        var member = new StickySetterMember(schema, state, publicMember, behavior);
        await Assert.That(member.IsWritePublic).IsEqualTo(publicMember);
        writer.WriteStartMember(member);
        writer.WriteValue(StickyFactoryArgument);
        if (expectInvalidCast)
        {
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<InvalidCastException>();
            await Assert.That(state.InvokerCalls).IsEqualTo(0);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
            return;
        }

        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(state.InvokerCalls).IsEqualTo(customInvoker ? 1 : 0);
        await Assert.That(state.SetterCalls).IsEqualTo(1);
        await Assert.That(state.Number).IsEqualTo((long)StickyFactoryArgument);
        await Assert.That(writer.Result).IsTypeOf<StickyMemberRoot>();
        await Assert.That(((StickyMemberRoot)writer.Result!).State).IsSameReferenceAs(state);
    }

    /// <summary>Verifies the custom setter outcome before probing the shared flag.</summary>
    /// <param name="writer">The writer with the value pending.</param>
    /// <param name="state">The invocation observations.</param>
    /// <param name="behavior">The selected invoker failure.</param>
    /// <param name="expectRetry">Whether elevated invocation should succeed.</param>
    /// <returns>The assertion task.</returns>
    private static async Task CompleteStickyFailingSetter(XamlObjectWriter writer, StickyMemberState state, int behavior, bool expectRetry)
    {
        if (expectRetry)
        {
            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(state.InvokerCalls).IsEqualTo(1);
            await Assert.That(state.SetterCalls).IsEqualTo(1);
            await Assert.That(state.Number).IsEqualTo((long)StickyFactoryArgument);
            await Assert.That(writer.Result).IsTypeOf<StickyMemberRoot>();
            await Assert.That(((StickyMemberRoot)writer.Result!).State).IsSameReferenceAs(state);
            return;
        }

        if (behavior == StickyMemberWrappedSecurityFailure)
        {
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<TargetInvocationException>();
            await Assert.That(exception).IsSameReferenceAs(state.Failure);
        }
        else
        {
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsSameReferenceAs(state.Failure);
        }

        await Assert.That(state.InvokerCalls).IsEqualTo(1);
        await Assert.That(state.SetterCalls).IsEqualTo(0);
    }

    /// <summary>Starts a member-test root using its explicit state argument.</summary>
    /// <param name="writer">The writer receiving nodes.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The root's per-test state.</param>
    private static void StartStickyMemberRoot(XamlObjectWriter writer, XamlSchemaContext schema, StickyMemberState state)
    {
        StartStickyConstructor(writer, schema.GetXamlType(typeof(StickyMemberRoot)), [state]);
    }

    /// <summary>Observes restricted setter attempts without shared state.</summary>
    public sealed class StickyRestrictedMemberState
    {
        /// <summary>Gets the failure used to request elevated accessor invocation.</summary>
        public MethodAccessException AccessFailure { get; } = new("restricted setter access");

        /// <summary>Gets or sets the custom invoker entry count.</summary>
        public int InvokerCalls { get; set; }

        /// <summary>Gets or sets the number of successful setter entries.</summary>
        public int SetterCalls { get; set; }

        /// <summary>Gets or sets the accepted numeric value.</summary>
        public long Number { get; set; }
    }

    /// <summary>Provides public, private and internal setters for access validation.</summary>
    public sealed class StickyRestrictedMemberRoot
    {
        /// <summary>Initializes a new instance of the <see cref="StickyRestrictedMemberRoot"/> class.</summary>
        /// <param name="state">The per-test accessor state.</param>
        public StickyRestrictedMemberRoot(StickyRestrictedMemberState state) => State = state;

        /// <summary>Gets the per-test accessor state.</summary>
        public StickyRestrictedMemberState State { get; }

        /// <summary>Gets or sets the value exposed by the public setter.</summary>
        public long PublicValue
        {
            get => State.Number;
            set
            {
                State.SetterCalls++;
                State.Number = value;
            }
        }

        /// <summary>Gets the value exposed by the internal setter.</summary>
        public long InternalValue
        {
            get => PublicValue;
            internal set => PublicValue = value;
        }

        /// <summary>Gets the value exposed by the private setter.</summary>
        public long PrivateValue
        {
            get => InternalValue;
            private set => InternalValue = value;
        }
    }

    /// <summary>Holds the observations and exception identities for one member test.</summary>
    public sealed class StickyMemberState
    {
        /// <summary>Initializes a new instance of the <see cref="StickyMemberState"/> class.</summary>
        /// <param name="behavior">The custom invoker behavior.</param>
        public StickyMemberState(int behavior)
        {
            Failure = behavior switch
            {
                StickyMemberAccessFailure => new MethodAccessException("member access"),
                StickyMemberSecurityFailure => new SecurityException("member security"),
                StickyMemberWrappedSecurityFailure => new TargetInvocationException(new SecurityException("wrapped member security")),
                StickyMemberMissingFailure => new MissingMethodException("member missing"),
                _ => null,
            };
            GetterWrapper = new(GetterInner);
        }

        /// <summary>Gets the exception returned by the selected invoker behavior.</summary>
        public Exception? Failure { get; }

        /// <summary>Gets the inner exception thrown by the property getter.</summary>
        public InvalidOperationException GetterInner { get; } = new("getter inner failure");

        /// <summary>Gets the wrapper thrown by the property getter.</summary>
        public TargetInvocationException GetterWrapper { get; }

        /// <summary>Gets or sets the custom invoker entry count.</summary>
        public int InvokerCalls { get; set; }

        /// <summary>Gets or sets the reflected setter entry count.</summary>
        public int SetterCalls { get; set; }

        /// <summary>Gets or sets the reflected getter entry count.</summary>
        public int GetterCalls { get; set; }

        /// <summary>Gets or sets the value accepted by the setter.</summary>
        public long Number { get; set; }
    }

    /// <summary>Provides a public reflected property and a throwing collection getter.</summary>
    public sealed class StickyMemberRoot
    {
        /// <summary>Initializes a new instance of the <see cref="StickyMemberRoot"/> class.</summary>
        /// <param name="state">The per-test member state.</param>
        public StickyMemberRoot(StickyMemberState state) => State = state;

        /// <summary>Gets the per-test member state.</summary>
        public StickyMemberState State { get; }

        /// <summary>Gets or sets the observed long value.</summary>
        public long Value
        {
            get => State.Number;
            set
            {
                State.SetterCalls++;
                State.Number = value;
            }
        }

        /// <summary>Gets a collection through a getter that exposes invocation wrapping.</summary>
        public List<object> Items
        {
            get
            {
                State.GetterCalls++;
                throw State.GetterWrapper;
            }
        }
    }

    /// <summary>Uses a custom invoker to request fallback for a reflected setter.</summary>
    /// <param name="property">The reflected property.</param>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-test accessor state.</param>
    private sealed class StickyRestrictedMember(PropertyInfo property, XamlSchemaContext schema, StickyRestrictedMemberState state)
        : XamlMember(property, schema)
    {
        /// <summary>The lazily created custom invoker.</summary>
        private StickyRestrictedInvoker? _invoker;

        /// <inheritdoc/>
        protected override XamlMemberInvoker LookupInvoker() => _invoker ??= new(this, state);
    }

    /// <summary>Requests accessor fallback before any setter body is entered.</summary>
    /// <param name="member">The reflected member.</param>
    /// <param name="state">The per-test accessor state.</param>
    private sealed class StickyRestrictedInvoker(XamlMember member, StickyRestrictedMemberState state) : XamlMemberInvoker(member)
    {
        /// <inheritdoc/>
        public override void SetValue(object instance, object value)
        {
            state.InvokerCalls++;
            throw state.AccessFailure;
        }
    }

    /// <summary>Maps a reflected setter to controlled schema metadata and optional custom invocation.</summary>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="state">The per-test member state.</param>
    /// <param name="publicMember">Whether the schema reports the setter public.</param>
    /// <param name="behavior">The selected custom invoker behavior.</param>
    private sealed class StickySetterMember(XamlSchemaContext schema, StickyMemberState state, bool publicMember, int behavior)
        : XamlMember(typeof(StickyMemberRoot).GetProperty(nameof(StickyMemberRoot.Value))!, schema)
    {
        /// <summary>The optional custom member invoker.</summary>
        private StickySetterInvoker? _invoker;

        /// <inheritdoc/>
        protected override bool LookupIsWritePublic() => publicMember;

        /// <inheritdoc/>
        protected override XamlType LookupType() => XamlLanguage.Object;

        /// <inheritdoc/>
        protected override XamlMemberInvoker LookupInvoker() => behavior == StickyMemberDefaultInvoker
            ? base.LookupInvoker()
            : (_invoker ??= new(this, state, behavior));
    }

    /// <summary>Invokes or fails before reaching the reflected setter.</summary>
    /// <param name="member">The underlying member.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="behavior">The selected invoker behavior.</param>
    private sealed class StickySetterInvoker(XamlMember member, StickyMemberState state, int behavior) : XamlMemberInvoker(member)
    {
        /// <inheritdoc/>
        public override void SetValue(object instance, object value)
        {
            state.InvokerCalls++;
            if (behavior != StickyMemberCustomInvoker)
            {
                throw state.Failure!;
            }

            base.SetValue(instance, value);
        }
    }

    /// <summary>Maps a reflected getter to controlled schema visibility.</summary>
    /// <param name="schema">The writer's schema context.</param>
    /// <param name="publicMember">Whether the schema reports the getter public.</param>
    private sealed class StickyGetterMember(XamlSchemaContext schema, bool publicMember)
        : XamlMember(typeof(StickyMemberRoot).GetProperty(nameof(StickyMemberRoot.Items))!, schema)
    {
        /// <inheritdoc/>
        protected override bool LookupIsReadPublic() => publicMember;
    }
}
