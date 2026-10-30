// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks attachable member access against pinned WPF source.</summary>
/// <remarks>
/// Dispatch and target-before-value validation follow PartialTrustTolerantRuntime and
/// DynamicMethodRuntime at dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d.
/// Grant expectations are bounded access-model tests, not native WPF or AOT receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Selects public attachable accessors.</summary>
    private const int AttachedPublic = 0;

    /// <summary>Selects internal attachable accessors.</summary>
    private const int AttachedInternal = 1;

    /// <summary>Selects private attachable accessors.</summary>
    private const int AttachedPrivate = 2;

    /// <summary>Selects the absence of an access grant.</summary>
    private const int AttachedNoGrant = 4;

    /// <summary>Selects a null value for unboxing.</summary>
    private const int AttachedNullValue = 0;

    /// <summary>Selects an incompatible boxed long value.</summary>
    private const int AttachedLongValue = 1;

    /// <summary>Selects a compatible boxed integer value.</summary>
    private const int AttachedIntegerValue = 2;

    /// <summary>Checks elevated attachable setter and getter access under each grant.</summary>
    /// <param name="getter">Whether to invoke the collection getter.</param>
    /// <param name="visibility">The accessor visibility.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, AttachedPublic, HiddenAssemblyGrant, true)]
    [Arguments(false, AttachedPublic, HiddenOtherAssemblyGrant, true)]
    [Arguments(false, AttachedInternal, HiddenAssemblyGrant, true)]
    [Arguments(false, AttachedInternal, HiddenOtherAssemblyGrant, false)]
    [Arguments(false, AttachedPrivate, HiddenAssemblyGrant, false)]
    [Arguments(false, AttachedPrivate, HiddenWrongTypeGrant, false)]
    [Arguments(false, AttachedPrivate, HiddenExactGrant, true)]
    [Arguments(true, AttachedPublic, HiddenAssemblyGrant, true)]
    [Arguments(true, AttachedPublic, HiddenOtherAssemblyGrant, true)]
    [Arguments(true, AttachedInternal, HiddenAssemblyGrant, true)]
    [Arguments(true, AttachedInternal, HiddenOtherAssemblyGrant, false)]
    [Arguments(true, AttachedPrivate, HiddenAssemblyGrant, false)]
    [Arguments(true, AttachedPrivate, HiddenWrongTypeGrant, false)]
    [Arguments(true, AttachedPrivate, HiddenExactGrant, true)]
    public async Task AttachableAccessorsHonorGrant(bool getter, int visibility, int grant, bool allowed)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(typeof(AttachedAccessors), grant);
        var state = new AttachedAccessState(missing: false);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            StartStickyConstructor(writer, schema.GetXamlType(typeof(AttachedTarget)), [state]);
            var member = CreateAttachedMember(schema, state, getter, visibility, custom: false);
            writer.WriteStartMember(member);
            if (getter)
            {
                await AssertAttachedGetter(writer, state, allowed);
                return;
            }

            await AssertAttachedSetter(writer, state, allowed);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A custom attachable invoker is tried before an authorized retry.</summary>
    /// <param name="grant">The configured access grant or no grant.</param>
    /// <param name="seed">Whether a prior access failure already made the state sticky.</param>
    /// <param name="allowed">Whether fallback is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(HiddenExactGrant, false, true)]
    [Arguments(HiddenExactGrant, true, true)]
    [Arguments(AttachedNoGrant, false, false)]
    public async Task AttachableCustomInvokerRetriesOnlyWithGrant(int grant, bool seed, bool allowed)
    {
        var schema = new XamlSchemaContext();
        var settings = grant == AttachedNoGrant
            ? new XamlObjectWriterSettings()
            : await CreateHiddenConverterSettings(typeof(AttachedAccessors), grant);
        var state = new AttachedAccessState(missing: false);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            if (seed)
            {
                await SeedHiddenConverterAccess(writer, schema);
            }

            StartStickyConstructor(writer, schema.GetXamlType(typeof(AttachedTarget)), [state]);
            writer.WriteStartMember(CreateAttachedMember(schema, state, getter: false, visibility: AttachedPrivate, custom: true));
            var value = new object();
            writer.WriteValue(value);
            if (!allowed)
            {
                var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsSameReferenceAs(state.Failure);
                await Assert.That(state.InvokerCalls).IsEqualTo(1);
                await Assert.That(state.SetterCalls).IsEqualTo(0);
                return;
            }

            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(state.InvokerCalls).IsEqualTo(1);
            await Assert.That(state.SetterCalls).IsEqualTo(1);
            await Assert.That(state.Value).IsSameReferenceAs(value);
            await Assert.That(state.Target).IsSameReferenceAs(writer.Result);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A missing-method invoker error is not retried and does not seed sticky access.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task AttachableMissingInvokerDoesNotRetryOrSetStickyState()
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(typeof(AttachedAccessors), HiddenAssemblyGrant);
        var state = new AttachedAccessState(missing: true);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            StartStickyConstructor(writer, schema.GetXamlType(typeof(AttachedTarget)), [state]);
            writer.WriteStartMember(CreateAttachedMember(schema, state, getter: false, visibility: AttachedPublic, custom: true));
            writer.WriteValue(new());
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsSameReferenceAs(state.Failure);
            await Assert.That(state.InvokerCalls).IsEqualTo(1);
            await Assert.That(state.SetterCalls).IsEqualTo(0);
            writer.Clear();
            await AssertFactoryAfterStickyConstructor(writer, schema, expectInvalidCast: false);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Elevated attachable setters validate target before unboxing their value.</summary>
    /// <param name="wrongTarget">Whether the target is incompatible with the setter.</param>
    /// <param name="valueKind">The supplied value shape.</param>
    /// <param name="expected">The expected failure type or null for success.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(true, AttachedNullValue, typeof(InvalidCastException))]
    [Arguments(false, AttachedNullValue, typeof(NullReferenceException))]
    [Arguments(false, AttachedLongValue, typeof(InvalidCastException))]
    [Arguments(false, AttachedIntegerValue, null)]
    public async Task AttachableSetterValidatesTargetBeforeValue(bool wrongTarget, int valueKind, Type? expected)
    {
        var schema = new XamlSchemaContext();
        var settings = await CreateHiddenConverterSettings(typeof(AttachedAccessors), HiddenAssemblyGrant);
        var state = new AttachedAccessState(missing: false);
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            var rootType = wrongTarget ? typeof(AttachedWrongTarget) : typeof(AttachedTarget);
            StartStickyConstructor(writer, schema.GetXamlType(rootType), [state]);
            var method = GetAttachedMethod(nameof(AttachedAccessors.SetNumber));
            writer.WriteStartMember(new AttachedMember("Number", null, method, schema, state, custom: false));
            object? value = valueKind switch
            {
                AttachedNullValue => null,
                AttachedLongValue => (long)StickyFactoryArgument,
                _ => StickyFactoryArgument,
            };
            writer.WriteValue(value!);
            if (expected == typeof(NullReferenceException))
            {
                await Assert.That(() => writer.WriteEndMember()).Throws<NullReferenceException>();
                await Assert.That(state.NumberCalls).IsEqualTo(0);
                return;
            }

            if (expected is not null)
            {
                var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException!.GetType()).IsEqualTo(expected);
                await Assert.That(state.NumberCalls).IsEqualTo(0);
                return;
            }

            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(state.NumberCalls).IsEqualTo(1);
            await Assert.That(state.Number).IsEqualTo(StickyFactoryArgument);
            await Assert.That(state.Target).IsSameReferenceAs(writer.Result);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Creates a reflected static attachable getter or setter.</summary>
    /// <param name="schema">The schema context.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="getter">Whether to create a getter.</param>
    /// <param name="visibility">The accessor visibility.</param>
    /// <param name="custom">Whether to use a throwing custom invoker.</param>
    /// <returns>The attachable member.</returns>
    private static AttachedMember CreateAttachedMember(XamlSchemaContext schema, AttachedAccessState state, bool getter, int visibility, bool custom)
    {
        var name = (getter, visibility) switch
        {
            (true, AttachedPrivate) => "GetPrivate",
            (true, AttachedInternal) => nameof(AttachedAccessors.GetInternal),
            (true, _) => nameof(AttachedAccessors.GetPublic),
            (false, AttachedPrivate) => "SetPrivate",
            (false, AttachedInternal) => nameof(AttachedAccessors.SetInternal),
            _ => nameof(AttachedAccessors.SetPublic),
        };
        var method = GetAttachedMethod(name);
        return new("Value", getter ? method : null, getter ? null : method, schema, state, custom);
    }

    /// <summary>Finds one reflected static attachable method.</summary>
    /// <param name="name">The method name.</param>
    /// <returns>The selected method.</returns>
    private static MethodInfo GetAttachedMethod(string name) =>
        typeof(AttachedAccessors).GetMethod(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)!;

    /// <summary>Checks attachable setter success or denial.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertAttachedSetter(XamlObjectWriter writer, AttachedAccessState state, bool allowed)
    {
        var value = new object();
        writer.WriteValue(value);
        if (!allowed)
        {
            var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.SetterCalls).IsEqualTo(0);
            await Assert.That(state.Value).IsNull();
            return;
        }

        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(state.SetterCalls).IsEqualTo(1);
        await Assert.That(state.Value).IsSameReferenceAs(value);
        await Assert.That(state.Target).IsSameReferenceAs(writer.Result);
    }

    /// <summary>Checks attachable getter success or denial.</summary>
    /// <param name="writer">The active writer.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="allowed">Whether invocation is authorized.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertAttachedGetter(XamlObjectWriter writer, AttachedAccessState state, bool allowed)
    {
        if (!allowed)
        {
            var exception = await Assert.That(() => writer.WriteGetObject()).Throws<XamlObjectWriterException>();
            await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
            await Assert.That(state.GetterCalls).IsEqualTo(0);
            await Assert.That(state.Items.Count).IsEqualTo(0);
            return;
        }

        writer.WriteGetObject();
        var value = new object();
        writer.WriteStartMember(XamlLanguage.Items);
        writer.WriteValue(value);
        writer.WriteEndMember();
        writer.WriteEndObject();
        writer.WriteEndMember();
        writer.WriteEndObject();
        await Assert.That(state.GetterCalls).IsEqualTo(1);
        await Assert.That(state.GetterResult).IsSameReferenceAs(state.Items);
        await Assert.That(state.Items.Count).IsEqualTo(1);
        await Assert.That(state.Items[0]).IsSameReferenceAs(value);
        await Assert.That(state.Target).IsSameReferenceAs(writer.Result);
    }

    /// <summary>Provides visible static attachable accessors of different visibility.</summary>
    public static class AttachedAccessors
    {
        /// <summary>Gets the target's existing collection.</summary>
        /// <param name="target">The target instance.</param>
        /// <returns>The existing collection.</returns>
        public static List<object> GetPublic(AttachedTarget target)
        {
            target.State.GetterCalls++;
            target.State.Target = target;
            target.State.GetterResult = target.State.Items;
            return target.State.Items;
        }

        /// <summary>Sets the target's object value.</summary>
        /// <param name="target">The target instance.</param>
        /// <param name="value">The input value.</param>
        public static void SetPublic(AttachedTarget target, object value)
        {
            target.State.SetterCalls++;
            target.State.Target = target;
            target.State.Value = value;
        }

        /// <summary>Sets the target's numeric value.</summary>
        /// <param name="target">The target instance.</param>
        /// <param name="value">The numeric input.</param>
        public static void SetNumber(AttachedTarget target, int value)
        {
            target.State.NumberCalls++;
            target.State.Target = target;
            target.State.Number = value;
        }

        /// <summary>Gets the collection using an internal accessor.</summary>
        /// <param name="target">The target instance.</param>
        /// <returns>The existing collection.</returns>
        internal static List<object> GetInternal(AttachedTarget target) => GetPrivate(target);

        /// <summary>Sets the value using an internal accessor.</summary>
        /// <param name="target">The target instance.</param>
        /// <param name="value">The input value.</param>
        internal static void SetInternal(AttachedTarget target, object value) => SetPrivate(target, value);

        /// <summary>Gets the collection using a private accessor.</summary>
        /// <param name="target">The target instance.</param>
        /// <returns>The existing collection.</returns>
        private static List<object> GetPrivate(AttachedTarget target) => GetPublic(target);

        /// <summary>Sets the value using a private accessor.</summary>
        /// <param name="target">The target instance.</param>
        /// <param name="value">The input value.</param>
        private static void SetPrivate(AttachedTarget target, object value) => SetPublic(target, value);
    }

    /// <summary>Stores observations for one attachable member operation.</summary>
    public sealed class AttachedAccessState
    {
        /// <summary>Initializes a new instance of the <see cref="AttachedAccessState"/> class.</summary>
        /// <param name="missing">Whether the custom invoker throws missing method.</param>
        public AttachedAccessState(bool missing) => Failure = missing
            ? new MissingMethodException("attached missing")
            : new MethodAccessException("attached access");

        /// <summary>Gets the exact custom invoker failure.</summary>
        public Exception Failure { get; }

        /// <summary>Gets the collection returned by the attachable getter.</summary>
        public List<object> Items { get; } = new();

        /// <summary>Gets or sets the returned collection reference.</summary>
        public object? GetterResult { get; set; }

        /// <summary>Gets or sets the target received by the accessor.</summary>
        public object? Target { get; set; }

        /// <summary>Gets or sets the setter input.</summary>
        public object? Value { get; set; }

        /// <summary>Gets or sets the custom invoker call count.</summary>
        public int InvokerCalls { get; set; }

        /// <summary>Gets or sets the static setter call count.</summary>
        public int SetterCalls { get; set; }

        /// <summary>Gets or sets the static getter call count.</summary>
        public int GetterCalls { get; set; }

        /// <summary>Gets or sets the numeric setter call count.</summary>
        public int NumberCalls { get; set; }

        /// <summary>Gets or sets the numeric setter value.</summary>
        public int Number { get; set; }
    }

    /// <summary>Provides the visible attachable target.</summary>
    /// <param name="state">The per-test observations.</param>
    public sealed class AttachedTarget(AttachedAccessState state)
    {
        /// <summary>Gets the per-test observations.</summary>
        public AttachedAccessState State { get; } = state;
    }

    /// <summary>Provides an incompatible target for cast-order validation.</summary>
    /// <param name="state">The per-test observations.</param>
    public sealed class AttachedWrongTarget(AttachedAccessState state)
    {
        /// <summary>Gets the per-test observations.</summary>
        public AttachedAccessState State { get; } = state;
    }

    /// <summary>Reports attachable accessors nonpublic and can supply a custom invoker.</summary>
    private sealed class AttachedMember : XamlMember
    {
        /// <summary>Whether the member has a getter.</summary>
        private readonly bool _hasGetter;

        /// <summary>The per-test observations.</summary>
        private readonly AttachedAccessState _state;

        /// <summary>Whether to use a throwing invoker.</summary>
        private readonly bool _custom;

        /// <summary>Initializes a new instance of the <see cref="AttachedMember"/> class.</summary>
        /// <param name="name">The member name.</param>
        /// <param name="getter">The reflected getter.</param>
        /// <param name="setter">The reflected setter.</param>
        /// <param name="schema">The schema context.</param>
        /// <param name="state">The per-test observations.</param>
        /// <param name="custom">Whether to use a throwing invoker.</param>
        public AttachedMember(string name, MethodInfo? getter, MethodInfo? setter, XamlSchemaContext schema, AttachedAccessState state, bool custom)
            : base(name, getter, setter, schema)
        {
            _hasGetter = getter is not null;
            _state = state;
            _custom = custom;
        }

        /// <inheritdoc/>
        protected override bool LookupIsReadPublic() => false;

        /// <inheritdoc/>
        protected override bool LookupIsWritePublic() => false;

        /// <inheritdoc/>
        protected override XamlType LookupType() => _hasGetter ? base.LookupType() : XamlLanguage.Object;

        /// <inheritdoc/>
        protected override XamlMemberInvoker LookupInvoker() => _custom ? new AttachedThrowingInvoker(this, _state) : base.LookupInvoker();
    }

    /// <summary>Throws a per-test failure before reaching a static attachable setter.</summary>
    /// <param name="member">The reflected attachable member.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class AttachedThrowingInvoker(XamlMember member, AttachedAccessState state) : XamlMemberInvoker(member)
    {
        /// <inheritdoc/>
        public override void SetValue(object instance, object value)
        {
            state.InvokerCalls++;
            throw state.Failure;
        }
    }
}
