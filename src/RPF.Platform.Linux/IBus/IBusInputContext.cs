// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;
using ProtocolBus = Tmds.DBus.Protocol.DBusConnection;

namespace RPF.Platform.Linux;

/// <summary>
/// Talks to one input context of the IBus daemon over its private bus: creates it, sends the requests of the <c>org.freedesktop.IBus.InputContext</c>
/// interface and decodes its signals, and the global engine changes of the bus, for an <see cref="IIBusContextSink"/>.
/// </summary>
/// <remarks>The signals and the answers to <c>ProcessKeyEvent</c> are decoded on the receive loop of the connection in the order they arrive.</remarks>
internal sealed class IBusInputContext : IDisposable
{
    /// <summary>The well-known name of the daemon.</summary>
    internal const string Service = "org.freedesktop.IBus";

    /// <summary>The object path of the daemon.</summary>
    internal const string BusPath = "/org/freedesktop/IBus";

    /// <summary>The interface of the daemon.</summary>
    internal const string BusInterface = "org.freedesktop.IBus";

    /// <summary>The interface of an input context.</summary>
    internal const string ContextInterface = "org.freedesktop.IBus.InputContext";

    /// <summary>The capability of a client that draws the preedit text itself.</summary>
    internal const uint PreeditTextCapability = 1;

    /// <summary>The capability of a client that has focus events.</summary>
    internal const uint FocusCapability = 8;

    /// <summary>The capability of a client that reports the text around the cursor.</summary>
    internal const uint SurroundingTextCapability = 32;

    /// <summary>The modifier bit of a key release in the state of <c>ProcessKeyEvent</c>.</summary>
    internal const uint ReleaseMask = 1U << 30;

    /// <summary>The properties interface of D-Bus.</summary>
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    /// <summary>The match rule of the global engine changes, with the quoted values that IBus requires.</summary>
    private const string EngineRule = $"type='signal',path='{BusPath}',interface='{BusInterface}',member='GlobalEngineChanged'";

    /// <summary>The connection, which this object owns.</summary>
    private readonly OwnedBus _bus;

    /// <summary>The protocol connection of <see cref="_bus"/>.</summary>
    private readonly ProtocolBus _protocol;

    /// <summary>Receives the decoded signals and answers.</summary>
    private readonly IIBusContextSink _sink;

    /// <summary>The subscriptions to the signals.</summary>
    private readonly List<IDisposable> _subscriptions = [with(capacity: 2)];

    /// <summary>Whether the context was destroyed.</summary>
    private int _disposed;

    /// <summary>Initializes a new instance of the <see cref="IBusInputContext"/> class.</summary>
    /// <param name="bus">The connection, which the context takes over.</param>
    /// <param name="path">The object path of the context.</param>
    /// <param name="sink">Receives the signals.</param>
    private IBusInputContext(OwnedBus bus, string path, IIBusContextSink sink)
    {
        _bus = bus;
        _protocol = bus.ProtocolConnection;
        Path = path;
        _sink = sink;
    }

    /// <summary>Gets the object path of the context.</summary>
    internal string Path { get; }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
        {
            return;
        }

        for (var index = 0; index < _subscriptions.Count; index++)
        {
            _subscriptions[index].Dispose();
        }

        _subscriptions.Clear();
        SendCall("Destroy", null);
        _bus.Dispose();
    }

    /// <summary>Creates an input context on a connection to the IBus bus, subscribes to its signals and asks for the capabilities RPF uses.</summary>
    /// <param name="bus">The connection, which the context owns from then on, also when creating it fails.</param>
    /// <param name="clientName">The client name that the daemon shows.</param>
    /// <param name="sink">Receives the signals.</param>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The context.</returns>
    internal static async Task<IBusInputContext> CreateAsync(OwnedBus bus, string clientName, IIBusContextSink sink, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(bus);
        ArgumentNullException.ThrowIfNull(sink);
        IBusInputContext? context = null;
        try
        {
            var protocol = bus.ProtocolConnection;
            var path = await protocol.CallMethodAsync(CreateContextMessage(protocol, clientName), static (message, _) => message.GetBodyReader().ReadObjectPathAsString())
                .WaitAsync(cancellationToken).ConfigureAwait(false);
            context = new(bus, path, sink);
            await context.SubscribeAsync(cancellationToken).ConfigureAwait(false);
            context.SendUInt32("SetCapabilities", PreeditTextCapability | FocusCapability | SurroundingTextCapability);
            sink.OnEngine(await context.ReadGlobalEngineAsync(cancellationToken).ConfigureAwait(false));
            return context;
        }
        catch
        {
            if (context is null)
            {
                bus.Dispose();
            }
            else
            {
                context.Dispose();
            }

            throw;
        }
    }

    /// <summary>Tells the context that the client got the focus.</summary>
    internal void FocusIn() => Send("FocusIn");

    /// <summary>Tells the context that the client lost the focus.</summary>
    internal void FocusOut() => Send("FocusOut");

    /// <summary>Tells the engine to forget its composition.</summary>
    internal void Reset() => Send("Reset");

    /// <summary>Reports the caret rectangle in the pixels of the window, with both the absolute and the window-relative request.</summary>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    internal void SetCursorLocation(int x, int y, int width, int height)
    {
        SendRectangle("SetCursorLocation", x, y, width, height);
        SendRectangle("SetCursorLocationRelative", x, y, width, height);
    }

    /// <summary>Reports the text around the cursor.</summary>
    /// <param name="text">The text.</param>
    /// <param name="cursor">The cursor, in Unicode scalars.</param>
    /// <param name="anchor">The other end of the selection, in Unicode scalars.</param>
    internal void SetSurroundingText(string text, uint cursor, uint anchor)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        var writer = _protocol.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(Service, Path, ContextInterface, "SetSurroundingText", "vuu", MessageFlags.NoReplyExpected);
            IBusText.Write(ref writer, text);
            writer.WriteUInt32(cursor);
            writer.WriteUInt32(anchor);
            _ = _protocol.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Sets the content type of the context, in the purpose and hint values of IBus.</summary>
    /// <param name="purpose">The purpose.</param>
    /// <param name="hints">The hints.</param>
    internal void SetContentType(uint purpose, uint hints)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        var writer = _protocol.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(Service, Path, PropertiesInterface, "Set", "ssv", MessageFlags.NoReplyExpected);
            writer.WriteString(ContextInterface);
            writer.WriteString("ContentType");
            writer.WriteSignature("(uu)");
            writer.WriteStructureStart();
            writer.WriteUInt32(purpose);
            writer.WriteUInt32(hints);
            _ = _protocol.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Asks the engine whether it uses a key. The answer reaches <see cref="IBusKeyCall.Answer"/> on the receive loop, before the returned call completes.</summary>
    /// <param name="keySym">The keysym.</param>
    /// <param name="keyCode">The Linux key code.</param>
    /// <param name="state">The X11 modifier mask, with <see cref="ReleaseMask"/> for a release.</param>
    /// <param name="call">The call that the answer reaches.</param>
    /// <returns>The call, which fails when the request fails.</returns>
    internal Task<bool> ProcessKeyEvent(uint keySym, uint keyCode, uint state, IBusKeyCall call)
    {
        MessageBuffer message;
        var writer = _protocol.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(Service, Path, ContextInterface, "ProcessKeyEvent", "uuu");
            writer.WriteUInt32(keySym);
            writer.WriteUInt32(keyCode);
            writer.WriteUInt32(state);
            message = writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }

        return _protocol.CallMethodAsync(message, static (reply, target) => ((IBusKeyCall)target!).Answer(reply.GetBodyReader().ReadBool()), call);
    }

    /// <summary>Starts the call that creates the context.</summary>
    /// <param name="protocol">The connection.</param>
    /// <param name="clientName">The client name.</param>
    /// <returns>The message.</returns>
    private static MessageBuffer CreateContextMessage(ProtocolBus protocol, string clientName)
    {
        var writer = protocol.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(Service, BusPath, BusInterface, "CreateInputContext", "s");
            writer.WriteString(clientName);
            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Reads the name of an engine description, the third member of <c>IBusEngineDesc</c> <c>(sa{sv}ss...)</c>, from a variant that may be nested.</summary>
    /// <param name="reader">The reader, positioned at the variant.</param>
    /// <returns>The name, or an empty string when the variant holds no engine description.</returns>
    private static string ReadEngineName(ref Reader reader)
    {
        var signature = reader.ReadSignatureAsSpan();
        if (signature.SequenceEqual("v"u8))
        {
            return ReadEngineName(ref reader);
        }

        if (!signature.StartsWith("(sa{sv}s"u8))
        {
            return string.Empty;
        }

        reader.AlignStruct();
        _ = reader.ReadStringAsSpan();
        reader.SkipTo(reader.ReadDictionaryStart());
        return reader.ReadString();
    }

    /// <summary>Subscribes to the signals of the context and to the global engine changes of the bus.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The subscription.</returns>
    private async Task SubscribeAsync(CancellationToken cancellationToken)
    {
        // IBus parses match rules itself and rejects the unquoted values that Tmds.DBus sends, so the observers are registered without a rule and the
        // quoted rules are added here.
        var context = new MatchRule { Type = MessageType.Signal, Path = Path, Interface = ContextInterface };
        _subscriptions.Add(await _protocol.AddMatchAsync(
            context,
            static (message, state) => ((IBusInputContext)state!).Dispatch(message),
            static _ => { },
            emitOnCapturedContext: false,
            ObserverFlags.NoSubscribe,
            this)
            .AsTask().WaitAsync(cancellationToken).ConfigureAwait(false));
        var engine = new MatchRule { Type = MessageType.Signal, Path = BusPath, Interface = BusInterface, Member = "GlobalEngineChanged" };
        _subscriptions.Add(await _protocol.AddMatchAsync(
            engine,
            static (message, state) => ((IBusInputContext)state!).DispatchEngine(message),
            static _ => { },
            emitOnCapturedContext: false,
            ObserverFlags.NoSubscribe,
            this)
            .AsTask().WaitAsync(cancellationToken).ConfigureAwait(false));
        await AddRuleAsync($"type='signal',path='{Path}',interface='{ContextInterface}'").WaitAsync(cancellationToken).ConfigureAwait(false);
        await AddRuleAsync(EngineRule).WaitAsync(cancellationToken).ConfigureAwait(false);
    }

    /// <summary>Asks the bus to route the signals that match a rule to this connection.</summary>
    /// <param name="rule">The match rule, with quoted values.</param>
    /// <returns>A task that completes when the bus accepted the rule.</returns>
    private Task AddRuleAsync(string rule)
    {
        MessageBuffer message;
        var writer = _protocol.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader("org.freedesktop.DBus", "/org/freedesktop/DBus", "org.freedesktop.DBus", "AddMatch", "s");
            writer.WriteString(rule);
            message = writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }

        return _protocol.CallMethodAsync(message);
    }

    /// <summary>Reads the global engine of the daemon.</summary>
    /// <param name="cancellationToken">Cancels the wait.</param>
    /// <returns>The name of the engine, or an empty string when there is none.</returns>
    private async Task<string> ReadGlobalEngineAsync(CancellationToken cancellationToken)
    {
        MessageBuffer message;
        var writer = _protocol.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(Service, BusPath, PropertiesInterface, "Get", "ss");
            writer.WriteString(BusInterface);
            writer.WriteString("GlobalEngine");
            message = writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }

        try
        {
            return await _protocol.CallMethodAsync(message, static (reply, _) =>
            {
                var reader = reply.GetBodyReader();
                return ReadEngineName(ref reader);
            }).WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DBusErrorReplyException)
        {
            // A daemon without an engine answers with an error.
            return string.Empty;
        }
    }

    /// <summary>Decodes a signal of the context for the sink.</summary>
    /// <param name="message">The signal.</param>
    /// <returns>Whether the signal was one that RPF uses.</returns>
    private bool Dispatch(Message message)
    {
        var reader = message.GetBodyReader();
        var member = message.Member;
        if (member.SequenceEqual("UpdatePreeditText"u8) || member.SequenceEqual("UpdatePreeditTextWithMode"u8))
        {
            var text = IBusText.Read(ref reader, out var runs);
            var cursor = reader.ReadUInt32();
            var visible = reader.ReadBool();
            _sink.OnPreedit(text, IBusText.Utf16Index(text, cursor), runs, visible);
        }
        else if (member.SequenceEqual("CommitText"u8))
        {
            _sink.OnCommit(IBusText.Read(ref reader, out _));
        }
        else if (member.SequenceEqual("ShowPreeditText"u8))
        {
            _sink.OnPreeditVisible(true);
        }
        else if (member.SequenceEqual("HidePreeditText"u8))
        {
            _sink.OnPreeditVisible(false);
        }
        else if (member.SequenceEqual("DeleteSurroundingText"u8))
        {
            var offset = reader.ReadInt32();
            _sink.OnDeleteSurroundingText(offset, reader.ReadUInt32());
        }
        else if (member.SequenceEqual("ForwardKeyEvent"u8))
        {
            var keySym = reader.ReadUInt32();
            var keyCode = reader.ReadUInt32();
            _sink.OnForwardKey(keySym, keyCode, reader.ReadUInt32());
        }
        else
        {
            return false;
        }

        return true;
    }

    /// <summary>Decodes a global engine change for the sink.</summary>
    /// <param name="message">The signal.</param>
    /// <returns>Always true.</returns>
    private bool DispatchEngine(Message message)
    {
        _sink.OnEngine(message.GetBodyReader().ReadString());
        return true;
    }

    /// <summary>Sends a request without arguments that expects no answer.</summary>
    /// <param name="member">The method.</param>
    private void Send(string member)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        SendCall(member, null);
    }

    /// <summary>Sends a request with one unsigned argument that expects no answer.</summary>
    /// <param name="member">The method.</param>
    /// <param name="value">The argument.</param>
    private void SendUInt32(string member, uint value) => SendCall(member, value);

    /// <summary>Sends a request to the context that expects no answer.</summary>
    /// <param name="member">The method.</param>
    /// <param name="value">The unsigned argument, or null for none.</param>
    private void SendCall(string member, uint? value)
    {
        var writer = _protocol.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(Service, Path, ContextInterface, member, value is null ? null : "u", MessageFlags.NoReplyExpected);
            if (value is { } argument)
            {
                writer.WriteUInt32(argument);
            }

            _ = _protocol.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Sends a rectangle request.</summary>
    /// <param name="member">The method.</param>
    /// <param name="x">The left edge.</param>
    /// <param name="y">The top edge.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    private void SendRectangle(string member, int x, int y, int width, int height)
    {
        if (Volatile.Read(ref _disposed) != 0)
        {
            return;
        }

        var writer = _protocol.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(Service, Path, ContextInterface, member, "iiii", MessageFlags.NoReplyExpected);
            writer.WriteInt32(x);
            writer.WriteInt32(y);
            writer.WriteInt32(width);
            writer.WriteInt32(height);
            _ = _protocol.TrySendMessage(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }
}
