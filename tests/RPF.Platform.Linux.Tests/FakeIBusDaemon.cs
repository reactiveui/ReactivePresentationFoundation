// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux.Tests;

/// <summary>
/// Serves <c>org.freedesktop.IBus</c> on a private bus in process: creates one input context, records the requests it gets and answers
/// <c>ProcessKeyEvent</c> with a scripted engine that can send signals before its answer, as a real engine does.
/// </summary>
internal sealed class FakeIBusDaemon : IDisposable
{
    /// <summary>The object path of the input context that the daemon creates.</summary>
    internal const string ContextPath = "/org/freedesktop/IBus/InputContext_1";

    /// <summary>The connection that owns the name.</summary>
    private readonly OwnedBus _service;

    /// <summary>The method handler.</summary>
    private readonly Handler _handler;

    /// <summary>Initializes a new instance of the <see cref="FakeIBusDaemon"/> class.</summary>
    /// <param name="service">The connection that owns the name.</param>
    /// <param name="handler">The method handler.</param>
    private FakeIBusDaemon(OwnedBus service, Handler handler)
    {
        _service = service;
        _handler = handler;
    }

    /// <summary>Answers a key: whether the engine used it, after the signals that the engine sends for it.</summary>
    /// <param name="keySym">The keysym.</param>
    /// <param name="keyCode">The key code.</param>
    /// <param name="state">The modifier state.</param>
    /// <returns>Whether the engine used the key, or null to answer with an error.</returns>
    internal delegate bool? Engine(uint keySym, uint keyCode, uint state);

    /// <summary>Gets or sets the scripted engine; by default it uses no key.</summary>
    internal Engine KeyEngine
    {
        get => _handler.KeyEngine;
        set => _handler.KeyEngine = value;
    }

    /// <summary>Gets or sets the name of the global engine, or null for a daemon without one.</summary>
    internal string? GlobalEngine
    {
        get => _handler.GlobalEngine;
        set => _handler.GlobalEngine = value;
    }

    /// <summary>Gets or sets the delay before the answer to <c>ProcessKeyEvent</c>.</summary>
    internal TimeSpan AnswerDelay
    {
        get => _handler.AnswerDelay;
        set => _handler.AnswerDelay = value;
    }

    /// <inheritdoc />
    public void Dispose() => _service.Dispose();

    /// <summary>Starts the daemon on a bus.</summary>
    /// <param name="address">The address of the bus.</param>
    /// <returns>The daemon.</returns>
    internal static async Task<FakeIBusDaemon> StartAsync(string address)
    {
        var service = await OwnedBus.ConnectAsync(address);
        var handler = new Handler { Connection = service.ProtocolConnection };
        service.ProtocolConnection.AddMethodHandler(handler);
        await service.ProtocolConnection.RequestNameAsync("org.freedesktop.IBus", RequestNameOptions.None);
        return new(service, handler);
    }

    /// <summary>Takes a snapshot of the requests, as member names with their arguments.</summary>
    /// <returns>The requests in their order.</returns>
    internal string[] Requests()
    {
        lock (_handler.Requests)
        {
            return [.. _handler.Requests];
        }
    }

    /// <summary>Waits until a request arrived.</summary>
    /// <param name="request">The request text.</param>
    /// <returns>A task that completes when the request arrived.</returns>
    internal async Task WaitForRequestAsync(string request)
    {
        if (!await IBusTestWait.UntilAsync(() => Array.IndexOf(Requests(), request) >= 0))
        {
            throw new TimeoutException($"The request {request} did not arrive; got {string.Join(", ", Requests())}.");
        }
    }

    /// <summary>Sends <c>UpdatePreeditText</c>.</summary>
    /// <param name="text">The preedit text.</param>
    /// <param name="cursor">The cursor in Unicode scalars.</param>
    /// <param name="visible">Whether the preedit is shown.</param>
    /// <param name="attributes">The attributes as type, value, start and end.</param>
    internal void SendPreedit(string text, uint cursor, bool visible, params (uint Type, uint Value, uint Start, uint End)[] attributes) =>
        _handler.SendPreedit(text, cursor, visible, attributes);

    /// <summary>Sends <c>CommitText</c>.</summary>
    /// <param name="text">The text.</param>
    internal void SendCommit(string text) => _handler.SendText("CommitText", text);

    /// <summary>Sends a signal of the context without arguments.</summary>
    /// <param name="member">The signal.</param>
    internal void SendSignal(string member) => _handler.SendEmpty(member);

    /// <summary>Sends <c>DeleteSurroundingText</c>.</summary>
    /// <param name="offset">The offset in scalars.</param>
    /// <param name="count">The number of scalars.</param>
    internal void SendDeleteSurroundingText(int offset, uint count) => _handler.SendDelete(offset, count);

    /// <summary>Sends <c>ForwardKeyEvent</c>.</summary>
    /// <param name="keySym">The keysym.</param>
    /// <param name="keyCode">The key code.</param>
    /// <param name="state">The state.</param>
    internal void SendForwardKey(uint keySym, uint keyCode, uint state) => _handler.SendForwardKey(keySym, keyCode, state);

    /// <summary>Sends <c>GlobalEngineChanged</c>.</summary>
    /// <param name="name">The engine.</param>
    internal void SendGlobalEngineChanged(string name) => _handler.SendEngineChanged(name);

    /// <summary>Handles the methods of the daemon and of its context.</summary>
    private sealed class Handler : IPathMethodHandler
    {
        /// <summary>The interface of the input context.</summary>
        private const string ContextInterface = "org.freedesktop.IBus.InputContext";

        /// <inheritdoc />
        public string Path => "/org/freedesktop/IBus";

        /// <inheritdoc />
        public bool HandlesChildPaths => true;

        /// <summary>Gets or sets the connection.</summary>
        internal DBusConnection Connection { get; set; } = null!;

        /// <summary>Gets the requests.</summary>
        internal List<string> Requests { get; } = [];

        /// <summary>Gets or sets the scripted engine.</summary>
        internal Engine KeyEngine { get; set; } = static (_, _, _) => false;

        /// <summary>Gets or sets the global engine.</summary>
        internal string? GlobalEngine { get; set; } = "xkb:us::eng";

        /// <summary>Gets or sets the answer delay.</summary>
        internal TimeSpan AnswerDelay { get; set; }

        /// <inheritdoc />
        public async ValueTask HandleMethodAsync(MethodContext context)
        {
            var request = context.Request;
            var member = request.MemberAsString ?? string.Empty;
            var reader = request.GetBodyReader();
            if (request.PathAsString == Path)
            {
                HandleDaemon(context, member, ref reader);
                return;
            }

            if (member == "ProcessKeyEvent")
            {
                var keySym = reader.ReadUInt32();
                var keyCode = reader.ReadUInt32();
                var state = reader.ReadUInt32();
                Record($"ProcessKeyEvent {keySym:x} {keyCode} {state:x}");
                var handled = KeyEngine(keySym, keyCode, state);
                if (AnswerDelay > TimeSpan.Zero)
                {
                    await Task.Delay(AnswerDelay);
                }

                if (handled is not { } used)
                {
                    context.ReplyError("org.freedesktop.DBus.Error.Failed", "The engine failed.");
                    return;
                }

                using var writer = context.CreateReplyWriter("b");
                writer.WriteBool(used);
                context.Reply(writer.CreateMessage());
                return;
            }

            Record(member switch
            {
                "SetCapabilities" => $"SetCapabilities {reader.ReadUInt32()}",
                "SetCursorLocation" or "SetCursorLocationRelative" => $"{member} {reader.ReadInt32()} {reader.ReadInt32()} {reader.ReadInt32()} {reader.ReadInt32()}",
                "SetSurroundingText" => SurroundingText(ref reader),
                "Set" => ContentType(ref reader),
                _ => member,
            });
            if ((request.MessageFlags & MessageFlags.NoReplyExpected) == 0)
            {
                using var writer = context.CreateReplyWriter(null);
                context.Reply(writer.CreateMessage());
            }
        }

        /// <summary>Sends <c>UpdatePreeditText</c>.</summary>
        /// <param name="text">The preedit text.</param>
        /// <param name="cursor">The cursor.</param>
        /// <param name="visible">Whether it is shown.</param>
        /// <param name="attributes">The attributes.</param>
        internal void SendPreedit(string text, uint cursor, bool visible, (uint Type, uint Value, uint Start, uint End)[] attributes)
        {
            var writer = Connection.GetMessageWriter();
            try
            {
                writer.WriteSignalHeader(null, ContextPath, ContextInterface, "UpdatePreeditText", "vub");
                WriteText(ref writer, text, attributes);
                writer.WriteUInt32(cursor);
                writer.WriteBool(visible);
                _ = Connection.TrySendMessage(writer.CreateMessage());
            }
            finally
            {
                writer.Dispose();
            }
        }

        /// <summary>Sends a signal with one text.</summary>
        /// <param name="member">The signal.</param>
        /// <param name="text">The text.</param>
        internal void SendText(string member, string text)
        {
            var writer = Connection.GetMessageWriter();
            try
            {
                writer.WriteSignalHeader(null, ContextPath, ContextInterface, member, "v");
                WriteText(ref writer, text, []);
                _ = Connection.TrySendMessage(writer.CreateMessage());
            }
            finally
            {
                writer.Dispose();
            }
        }

        /// <summary>Sends a signal without arguments.</summary>
        /// <param name="member">The signal.</param>
        internal void SendEmpty(string member)
        {
            using var writer = Connection.GetMessageWriter();
            writer.WriteSignalHeader(null, ContextPath, ContextInterface, member);
            _ = Connection.TrySendMessage(writer.CreateMessage());
        }

        /// <summary>Sends <c>DeleteSurroundingText</c>.</summary>
        /// <param name="offset">The offset.</param>
        /// <param name="count">The count.</param>
        internal void SendDelete(int offset, uint count)
        {
            using var writer = Connection.GetMessageWriter();
            writer.WriteSignalHeader(null, ContextPath, ContextInterface, "DeleteSurroundingText", "iu");
            writer.WriteInt32(offset);
            writer.WriteUInt32(count);
            _ = Connection.TrySendMessage(writer.CreateMessage());
        }

        /// <summary>Sends <c>ForwardKeyEvent</c>.</summary>
        /// <param name="keySym">The keysym.</param>
        /// <param name="keyCode">The key code.</param>
        /// <param name="state">The state.</param>
        internal void SendForwardKey(uint keySym, uint keyCode, uint state)
        {
            using var writer = Connection.GetMessageWriter();
            writer.WriteSignalHeader(null, ContextPath, ContextInterface, "ForwardKeyEvent", "uuu");
            writer.WriteUInt32(keySym);
            writer.WriteUInt32(keyCode);
            writer.WriteUInt32(state);
            _ = Connection.TrySendMessage(writer.CreateMessage());
        }

        /// <summary>Sends <c>GlobalEngineChanged</c>.</summary>
        /// <param name="name">The engine.</param>
        internal void SendEngineChanged(string name)
        {
            using var writer = Connection.GetMessageWriter();
            writer.WriteSignalHeader(null, "/org/freedesktop/IBus", "org.freedesktop.IBus", "GlobalEngineChanged", "s");
            writer.WriteString(name);
            _ = Connection.TrySendMessage(writer.CreateMessage());
        }

        /// <summary>Writes a serialized IBus text.</summary>
        /// <param name="writer">The writer.</param>
        /// <param name="text">The text.</param>
        /// <param name="attributes">The attributes.</param>
        private static void WriteText(ref MessageWriter writer, string text, (uint Type, uint Value, uint Start, uint End)[] attributes)
        {
            writer.WriteSignature("(sa{sv}sv)");
            writer.WriteStructureStart();
            writer.WriteString("IBusText");
            writer.WriteDictionaryEnd(writer.WriteDictionaryStart());
            writer.WriteString(text);
            writer.WriteSignature("(sa{sv}av)");
            writer.WriteStructureStart();
            writer.WriteString("IBusAttrList");
            writer.WriteDictionaryEnd(writer.WriteDictionaryStart());
            var array = writer.WriteArrayStart(DBusType.Variant);
            for (var index = 0; index < attributes.Length; index++)
            {
                writer.WriteSignature("(sa{sv}uuuu)");
                writer.WriteStructureStart();
                writer.WriteString("IBusAttribute");
                writer.WriteDictionaryEnd(writer.WriteDictionaryStart());
                writer.WriteUInt32(attributes[index].Type);
                writer.WriteUInt32(attributes[index].Value);
                writer.WriteUInt32(attributes[index].Start);
                writer.WriteUInt32(attributes[index].End);
            }

            writer.WriteArrayEnd(array);
        }

        /// <summary>Reads the arguments of <c>SetSurroundingText</c>.</summary>
        /// <param name="reader">The reader.</param>
        /// <returns>The request text.</returns>
        private static string SurroundingText(ref Reader reader)
        {
            _ = reader.ReadSignatureAsSpan();
            reader.AlignStruct();
            _ = reader.ReadStringAsSpan();
            reader.SkipTo(reader.ReadDictionaryStart());
            var text = reader.ReadString();
            _ = reader.ReadSignatureAsSpan();
            reader.AlignStruct();
            _ = reader.ReadStringAsSpan();
            reader.SkipTo(reader.ReadDictionaryStart());
            reader.SkipTo(reader.ReadArrayStart(DBusType.Variant));
            return $"SetSurroundingText {text} {reader.ReadUInt32()} {reader.ReadUInt32()}";
        }

        /// <summary>Reads the arguments of a property write.</summary>
        /// <param name="reader">The reader.</param>
        /// <returns>The request text.</returns>
        private static string ContentType(ref Reader reader)
        {
            var name = $"{reader.ReadString()}.{reader.ReadString()}";
            _ = reader.ReadSignatureAsSpan();
            reader.AlignStruct();
            return $"Set {name} {reader.ReadUInt32()} {reader.ReadUInt32()}";
        }

        /// <summary>Handles a method of the daemon object.</summary>
        /// <param name="context">The call.</param>
        /// <param name="member">The method.</param>
        /// <param name="reader">The arguments.</param>
        private void HandleDaemon(MethodContext context, string member, ref Reader reader)
        {
            if (member == "CreateInputContext")
            {
                Record($"CreateInputContext {reader.ReadString()}");
                using var writer = context.CreateReplyWriter("o");
                writer.WriteObjectPath(ContextPath);
                context.Reply(writer.CreateMessage());
            }
            else if (member == "Get" && GlobalEngine is { } engine)
            {
                var replyWriter = context.CreateReplyWriter("v");
                try
                {
                    replyWriter.WriteSignature("v");
                    replyWriter.WriteSignature("(sa{sv}ssss)");
                    replyWriter.WriteStructureStart();
                    replyWriter.WriteString("IBusEngineDesc");
                    replyWriter.WriteDictionaryEnd(replyWriter.WriteDictionaryStart());
                    replyWriter.WriteString(engine);
                    replyWriter.WriteString("Long name");
                    replyWriter.WriteString("Description");
                    replyWriter.WriteString("ja");
                    context.Reply(replyWriter.CreateMessage());
                }
                finally
                {
                    replyWriter.Dispose();
                }
            }
            else if (member == "Get")
            {
                context.ReplyError("org.freedesktop.DBus.Error.Failed", "No global engine.");
            }
            else
            {
                context.ReplyUnknownMethodError();
            }
        }

        /// <summary>Records a request.</summary>
        /// <param name="request">The request.</param>
        private void Record(string request)
        {
            lock (Requests)
            {
                Requests.Add(request);
            }
        }
    }
}
