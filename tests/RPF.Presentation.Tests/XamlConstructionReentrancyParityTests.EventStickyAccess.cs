// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Reflection;
using System.Xaml;
using System.Xaml.Schema;

namespace RPF.Presentation.Tests;

/// <summary>Checks event-adder access against pinned WPF source.</summary>
/// <remarks>
/// Dispatch follows XamlMemberInvoker, PartialTrustTolerantRuntime and DynamicMethodRuntime
/// at dotnet/wpf commit 4726a1a94599e1c2aa090f5326e2ca930f016c7d. Grant expectations are
/// bounded access-model tests, not native WPF or Native AOT receipts.
/// </remarks>
public sealed partial class XamlConstructionReentrancyParityTests
{
    /// <summary>Selects the public event adder.</summary>
    private const int EventPublicAdder = 0;

    /// <summary>Selects the internal event adder.</summary>
    private const int EventInternalAdder = 1;

    /// <summary>Selects the private event adder.</summary>
    private const int EventPrivateAdder = 2;

    /// <summary>Selects a writer without an access grant.</summary>
    private const int EventNoGrant = 4;

    /// <summary>Checks instance and attached event adders under the selected grant.</summary>
    /// <param name="attached">Whether the event uses a static attached adder.</param>
    /// <param name="visibility">The adder visibility.</param>
    /// <param name="grant">The configured access grant.</param>
    /// <param name="allowed">Whether the adder is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, EventPublicAdder, HiddenAssemblyGrant, true)]
    [Arguments(false, EventPublicAdder, HiddenOtherAssemblyGrant, true)]
    [Arguments(false, EventInternalAdder, HiddenAssemblyGrant, true)]
    [Arguments(false, EventInternalAdder, HiddenOtherAssemblyGrant, false)]
    [Arguments(false, EventPrivateAdder, HiddenAssemblyGrant, false)]
    [Arguments(false, EventPrivateAdder, HiddenWrongTypeGrant, false)]
    [Arguments(false, EventPrivateAdder, HiddenExactGrant, true)]
    [Arguments(true, EventPublicAdder, HiddenAssemblyGrant, true)]
    [Arguments(true, EventPublicAdder, HiddenOtherAssemblyGrant, true)]
    [Arguments(true, EventInternalAdder, HiddenAssemblyGrant, true)]
    [Arguments(true, EventInternalAdder, HiddenOtherAssemblyGrant, false)]
    [Arguments(true, EventPrivateAdder, HiddenAssemblyGrant, false)]
    [Arguments(true, EventPrivateAdder, HiddenWrongTypeGrant, false)]
    [Arguments(true, EventPrivateAdder, HiddenExactGrant, true)]
    public async Task EventAddersHonorGrant(bool attached, int visibility, int grant, bool allowed)
    {
        var schema = new XamlSchemaContext();
        var owner = attached ? typeof(AttachedEventAccessors) : typeof(EventTarget);
        var settings = await CreateHiddenConverterSettings(owner, grant);
        var state = new EventAccessState(failAfterAdd: false);
        var receiver = new EventReceiver();
        EventHandler handler = receiver.Receive;
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            await SeedHiddenConverterAccess(writer, schema);
            StartStickyConstructor(writer, schema.GetXamlType(typeof(EventTarget)), [state]);
            var member = CreateEventMember(schema, state, attached, visibility, custom: false, reportedPublic: false);
            await Assert.That(member.IsEvent).IsTrue();
            await Assert.That(member.IsAttachable).IsEqualTo(attached);
            writer.WriteStartMember(member);
            writer.WriteValue(handler);
            if (!allowed)
            {
                var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsTypeOf<MethodAccessException>();
                await AssertEventDenied(state, receiver);
                return;
            }

            writer.WriteEndMember();
            writer.WriteEndObject();
            await AssertEventAdded(writer, state, receiver, handler, expectedAdds: 1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A custom invoker fails before the event adder and is retried only with a grant.</summary>
    /// <param name="attached">Whether the event uses a static attached adder.</param>
    /// <param name="grant">The configured access grant or no grant.</param>
    /// <param name="seed">Whether prior access denial is already sticky.</param>
    /// <param name="allowed">Whether elevated retry is authorized.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false, HiddenExactGrant, false, true)]
    [Arguments(false, HiddenExactGrant, true, true)]
    [Arguments(false, EventNoGrant, false, false)]
    [Arguments(true, HiddenExactGrant, false, true)]
    [Arguments(true, HiddenExactGrant, true, true)]
    [Arguments(true, EventNoGrant, false, false)]
    public async Task EventCustomInvokerRetriesOnlyWithGrant(bool attached, int grant, bool seed, bool allowed)
    {
        var schema = new XamlSchemaContext();
        var owner = attached ? typeof(AttachedEventAccessors) : typeof(EventTarget);
        var settings = grant == EventNoGrant ? new XamlObjectWriterSettings() : await CreateHiddenConverterSettings(owner, grant);
        var state = new EventAccessState(failAfterAdd: false);
        var receiver = new EventReceiver();
        EventHandler handler = receiver.Receive;
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            if (seed)
            {
                await SeedHiddenConverterAccess(writer, schema);
            }

            StartStickyConstructor(writer, schema.GetXamlType(typeof(EventTarget)), [state]);
            writer.WriteStartMember(CreateEventMember(schema, state, attached, EventPrivateAdder, custom: true, reportedPublic: false));
            writer.WriteValue(handler);
            if (!allowed)
            {
                var exception = await Assert.That(() => writer.WriteEndMember()).Throws<XamlObjectWriterException>();
                await Assert.That(exception!.InnerException).IsSameReferenceAs(state.Failure);
                await Assert.That(state.InvokerCalls).IsEqualTo(1);
                await AssertEventDenied(state, receiver);
                return;
            }

            writer.WriteEndMember();
            writer.WriteEndObject();
            await Assert.That(state.InvokerCalls).IsEqualTo(1);
            await AssertEventAdded(writer, state, receiver, handler, expectedAdds: 1);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>A body that subscribes before an access error can be retried without rollback.</summary>
    /// <param name="attached">Whether the event uses a static attached adder.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task EventAdderSideEffectBeforeAccessFailureIsRetried(bool attached)
    {
        var schema = new XamlSchemaContext();
        var owner = attached ? typeof(AttachedEventAccessors) : typeof(EventTarget);
        var settings = await CreateHiddenConverterSettings(owner, HiddenAssemblyGrant);
        var state = new EventAccessState(failAfterAdd: true);
        var receiver = new EventReceiver();
        EventHandler handler = receiver.Receive;
        using var writer = new XamlObjectWriter(schema, settings);
        try
        {
            StartStickyConstructor(writer, schema.GetXamlType(typeof(EventTarget)), [state]);
            writer.WriteStartMember(CreateEventMember(schema, state, attached, EventPublicAdder, custom: false, reportedPublic: true));
            writer.WriteValue(handler);
            writer.WriteEndMember();
            writer.WriteEndObject();
            await AssertEventAdded(writer, state, receiver, handler, expectedAdds: 2);
        }
        finally
        {
            writer.Clear();
        }
    }

    /// <summary>Builds a real instance-event or attached-event descriptor.</summary>
    /// <param name="schema">The schema context.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="attached">Whether the adder is static and attachable.</param>
    /// <param name="visibility">The adder visibility.</param>
    /// <param name="custom">Whether the invoker fails before the adder.</param>
    /// <param name="reportedPublic">Whether the schema reports the adder public.</param>
    /// <returns>The reflected event member.</returns>
    private static XamlMember CreateEventMember(
        XamlSchemaContext schema,
        EventAccessState state,
        bool attached,
        int visibility,
        bool custom,
        bool reportedPublic)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        if (attached)
        {
            var name = visibility switch
            {
                EventInternalAdder => nameof(AttachedEventAccessors.AddInternal),
                EventPrivateAdder => "AddPrivate",
                _ => nameof(AttachedEventAccessors.AddPublic),
            };
            return new AttachedEventMember(typeof(AttachedEventAccessors).GetMethod(name, flags)!, schema, state, custom, reportedPublic);
        }

        var eventName = visibility switch
        {
            EventInternalAdder => nameof(EventTarget.InternalEvent),
            EventPrivateAdder => "PrivateEvent",
            _ => nameof(EventTarget.PublicEvent),
        };
        return new InstanceEventMember(typeof(EventTarget).GetEvent(eventName, flags)!, schema, state, custom, reportedPublic);
    }

    /// <summary>Checks an add that was denied before the underlying body.</summary>
    /// <param name="state">The per-test observations.</param>
    /// <param name="receiver">The event receiver.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertEventDenied(EventAccessState state, EventReceiver receiver)
    {
        await Assert.That(state.AddCalls).IsEqualTo(0);
        await Assert.That(state.LastHandler).IsNull();
        await Assert.That(state.Handlers).IsNull();
        state.Raise();
        await Assert.That(receiver.Calls).IsEqualTo(0);
    }

    /// <summary>Checks event target, handler identity and actual callback count.</summary>
    /// <param name="writer">The completed writer.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="receiver">The event receiver.</param>
    /// <param name="handler">The original handler.</param>
    /// <param name="expectedAdds">The expected add and callback count.</param>
    /// <returns>The assertion task.</returns>
    private static async Task AssertEventAdded(
        XamlObjectWriter writer,
        EventAccessState state,
        EventReceiver receiver,
        EventHandler handler,
        int expectedAdds)
    {
        await Assert.That(state.AddCalls).IsEqualTo(expectedAdds);
        await Assert.That(state.Target).IsSameReferenceAs(writer.Result);
        await Assert.That(state.LastHandler).IsSameReferenceAs(handler);
        await Assert.That(state.Handlers).IsNotNull();
        await Assert.That(state.Handlers!.GetInvocationList().Length).IsEqualTo(expectedAdds);
        state.Raise();
        await Assert.That(receiver.Calls).IsEqualTo(expectedAdds);
    }

    /// <summary>Provides visible static attached event adders.</summary>
    public static class AttachedEventAccessors
    {
        /// <summary>Adds a handler through a public static adder.</summary>
        /// <param name="target">The target instance.</param>
        /// <param name="handler">The original handler.</param>
        public static void AddPublic(EventTarget target, EventHandler handler) => target.State.Add(target, handler);

        /// <summary>Adds a handler through an internal static adder.</summary>
        /// <param name="target">The target instance.</param>
        /// <param name="handler">The original handler.</param>
        internal static void AddInternal(EventTarget target, EventHandler handler) => AddPrivate(target, handler);

        /// <summary>Adds a handler through a private static adder.</summary>
        /// <param name="target">The target instance.</param>
        /// <param name="handler">The original handler.</param>
        private static void AddPrivate(EventTarget target, EventHandler handler) => AddPublic(target, handler);
    }

    /// <summary>Stores one test's event add and invocation observations.</summary>
    public sealed class EventAccessState
    {
        /// <summary>Initializes a new instance of the <see cref="EventAccessState"/> class.</summary>
        /// <param name="failAfterAdd">Whether the first add throws after subscribing.</param>
        public EventAccessState(bool failAfterAdd) => FailAfterAdd = failAfterAdd;

        /// <summary>Gets whether the first add fails after its side effect.</summary>
        public bool FailAfterAdd { get; }

        /// <summary>Gets the exact access failure.</summary>
        public MethodAccessException Failure { get; } = new("event access");

        /// <summary>Gets or sets the number of custom invoker calls.</summary>
        public int InvokerCalls { get; set; }

        /// <summary>Gets or sets the number of adder body entries.</summary>
        public int AddCalls { get; set; }

        /// <summary>Gets or sets the original target.</summary>
        public object? Target { get; set; }

        /// <summary>Gets or sets the last original handler.</summary>
        public EventHandler? LastHandler { get; set; }

        /// <summary>Gets or sets subscribed handlers.</summary>
        public EventHandler? Handlers { get; set; }

        /// <summary>Records a subscription and optionally fails after the side effect.</summary>
        /// <param name="target">The original target.</param>
        /// <param name="handler">The original handler.</param>
        public void Add(object target, EventHandler? handler)
        {
            AddCalls++;
            Target = target;
            LastHandler = handler;
            Handlers += handler;
            if (!FailAfterAdd || AddCalls != 1)
            {
                return;
            }

            throw Failure;
        }

        /// <summary>Removes one handler.</summary>
        /// <param name="handler">The original handler.</param>
        public void Remove(EventHandler? handler) => Handlers -= handler;

        /// <summary>Raises the recorded handlers.</summary>
        public void Raise() => Handlers?.Invoke(Target, EventArgs.Empty);
    }

    /// <summary>Receives event callbacks for one test.</summary>
    public sealed class EventReceiver
    {
        /// <summary>Gets the callback count.</summary>
        public int Calls { get; private set; }

        /// <summary>Records an event callback.</summary>
        /// <param name="sender">The event sender.</param>
        /// <param name="args">The event arguments.</param>
        public void Receive(object? sender, EventArgs args) => Calls++;
    }

    /// <summary>Provides real instance events backed by per-test state.</summary>
    /// <param name="state">The per-test observations.</param>
    public sealed class EventTarget(EventAccessState state)
    {
        /// <summary>Occurs through the public event adder.</summary>
        public event EventHandler? PublicEvent
        {
            add => State.Add(this, value);
            remove => State.Remove(value);
        }

        /// <summary>Occurs through the internal event adder.</summary>
        internal event EventHandler? InternalEvent
        {
            add => PrivateEvent += value;
            remove => PrivateEvent -= value;
        }

        /// <summary>Occurs through the private event adder.</summary>
        private event EventHandler? PrivateEvent
        {
            add => PublicEvent += value;
            remove => PublicEvent -= value;
        }

        /// <summary>Gets the per-test observations.</summary>
        public EventAccessState State { get; } = state;
    }

    /// <summary>Provides an instance-event descriptor with controlled visibility and invoker.</summary>
    /// <param name="eventInfo">The reflected event.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="custom">Whether to use a failing invoker.</param>
    /// <param name="reportedPublic">The reported adder visibility.</param>
    private sealed class InstanceEventMember(EventInfo eventInfo, XamlSchemaContext schema, EventAccessState state, bool custom, bool reportedPublic)
        : XamlMember(eventInfo, schema)
    {
        /// <inheritdoc/>
        protected override bool LookupIsWritePublic() => reportedPublic;

        /// <inheritdoc/>
        protected override XamlMemberInvoker LookupInvoker() => custom ? new EventFailingInvoker(this, state) : base.LookupInvoker();
    }

    /// <summary>Provides an attached-event descriptor with controlled visibility and invoker.</summary>
    /// <param name="adder">The reflected static adder.</param>
    /// <param name="schema">The schema context.</param>
    /// <param name="state">The per-test observations.</param>
    /// <param name="custom">Whether to use a failing invoker.</param>
    /// <param name="reportedPublic">The reported adder visibility.</param>
    private sealed class AttachedEventMember(MethodInfo adder, XamlSchemaContext schema, EventAccessState state, bool custom, bool reportedPublic)
        : XamlMember("AttachedEvent", adder, schema)
    {
        /// <inheritdoc/>
        protected override bool LookupIsWritePublic() => reportedPublic;

        /// <inheritdoc/>
        protected override XamlMemberInvoker LookupInvoker() => custom ? new EventFailingInvoker(this, state) : base.LookupInvoker();
    }

    /// <summary>Fails before entering a real event adder.</summary>
    /// <param name="member">The reflected event member.</param>
    /// <param name="state">The per-test observations.</param>
    private sealed class EventFailingInvoker(XamlMember member, EventAccessState state) : XamlMemberInvoker(member)
    {
        /// <inheritdoc/>
        public override void SetValue(object instance, object value)
        {
            state.InvokerCalls++;
            throw state.Failure;
        }
    }
}
