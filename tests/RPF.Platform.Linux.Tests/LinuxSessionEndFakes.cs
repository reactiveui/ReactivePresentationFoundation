// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.IO.Pipes;
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux.Tests;

/// <summary>The login manager and the session manager of a desktop, served on a private bus for the checks of the session ending integration.</summary>
internal sealed class LinuxSessionEndFakes : IDisposable
{
    /// <summary>The object path of the client that the fake session manager hands out.</summary>
    internal const string ClientPath = "/org/gnome/SessionManager/Client1";

    /// <summary>The connection that owns the names of the two services.</summary>
    private readonly OwnedBus _service;

    /// <summary>The login manager, or null when the check has none.</summary>
    private readonly FakeLogin? _login;

    /// <summary>The session manager, or null when the check has none.</summary>
    private readonly FakeSession? _session;

    /// <summary>Initializes a new instance of the <see cref="LinuxSessionEndFakes"/> class.</summary>
    /// <param name="service">The connection that owns the names.</param>
    /// <param name="login">The login manager.</param>
    /// <param name="session">The session manager.</param>
    private LinuxSessionEndFakes(OwnedBus service, FakeLogin? login, FakeSession? session)
    {
        _service = service;
        _login = login;
        _session = session;
    }

    /// <summary>Gets the arguments of the inhibitor calls that the login manager received.</summary>
    internal List<string> Inhibits => _login!.Inhibits;

    /// <summary>Gets the read end of the pipe whose write end the login manager handed out as an inhibitor; it reports the end of the file when the application let go.</summary>
    internal AnonymousPipeServerStream InhibitorPipe => _login!.Pipe;

    /// <summary>Gets the application identifier and the startup identifier of the registration, or null before it.</summary>
    internal List<string> Registrations => _session!.Registrations;

    /// <summary>Gets the answers the session manager received, as the readiness and the reason.</summary>
    internal List<(bool Ready, string Reason)> Responses => _session!.Responses;

    /// <summary>Gets the object paths that were unregistered.</summary>
    internal List<string> Unregistrations => _session!.Unregistrations;

    /// <inheritdoc/>
    public void Dispose()
    {
        _login?.Dispose();
        _service.Dispose();
    }

    /// <summary>Starts the fakes on a bus.</summary>
    /// <param name="address">The address of the bus.</param>
    /// <param name="login">Whether the login manager is there.</param>
    /// <param name="session">Whether the session manager is there.</param>
    /// <returns>The fakes.</returns>
    internal static async Task<LinuxSessionEndFakes> StartAsync(string address, bool login, bool session)
    {
        var service = await OwnedBus.ConnectAsync(address);
        var protocol = service.ProtocolConnection;
        FakeLogin? fakeLogin = null;
        FakeSession? fakeSession = null;
        if (login)
        {
            fakeLogin = new();
            protocol.AddMethodHandler(fakeLogin);
            await protocol.RequestNameAsync(LinuxSessionEndMessages.LoginService, RequestNameOptions.None);
        }

        if (session)
        {
            fakeSession = new();
            protocol.AddMethodHandler(fakeSession);
            protocol.AddMethodHandler(new FakeClient(fakeSession));
            await protocol.RequestNameAsync(LinuxSessionEndMessages.SessionService, RequestNameOptions.None);
        }

        return new(service, fakeLogin, fakeSession);
    }

    /// <summary>Sends <c>PrepareForShutdown</c> as the login manager.</summary>
    /// <param name="starting">The value of the signal.</param>
    internal void SendPrepareForShutdown(bool starting)
    {
        var protocol = _service.ProtocolConnection;
        using var writer = protocol.GetMessageWriter();
        writer.WriteSignalHeader(null, LinuxSessionEndMessages.LoginPath, LinuxSessionEndMessages.LoginInterface, LinuxSessionEndMessages.PrepareForShutdown, "b");
        writer.WriteBool(starting);
        _ = protocol.TrySendMessage(writer.CreateMessage());
    }

    /// <summary>Sends a signal of the client object as the session manager.</summary>
    /// <param name="member">The signal.</param>
    /// <param name="withFlags">Whether the signal carries the flags argument.</param>
    internal void SendClientSignal(string member, bool withFlags)
    {
        var protocol = _service.ProtocolConnection;
        using var writer = protocol.GetMessageWriter();
        writer.WriteSignalHeader(null, ClientPath, LinuxSessionEndMessages.ClientInterface, member, withFlags ? "u" : null);
        if (withFlags)
        {
            writer.WriteUInt32(0);
        }

        _ = protocol.TrySendMessage(writer.CreateMessage());
    }

    /// <summary>The login manager.</summary>
    private sealed class FakeLogin : IPathMethodHandler, IDisposable
    {
        /// <summary>The pipes of the inhibitors that were handed out; every call gets its own.</summary>
        private readonly List<AnonymousPipeServerStream> _pipes = [new(PipeDirection.In, HandleInheritability.None)];

        /// <summary>Tells whether the first pipe was handed out.</summary>
        private bool _used;

        /// <inheritdoc/>
        public string Path => LinuxSessionEndMessages.LoginPath;

        /// <inheritdoc/>
        public bool HandlesChildPaths => false;

        /// <summary>Gets the arguments of the inhibitor calls.</summary>
        internal List<string> Inhibits { get; } = [];

        /// <summary>Gets the read end of the pipe of the latest inhibitor.</summary>
        internal AnonymousPipeServerStream Pipe => _pipes[^1];

        /// <inheritdoc/>
        public void Dispose()
        {
            for (var index = 0; index < _pipes.Count; index++)
            {
                _pipes[index].Dispose();
            }
        }

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            if (context.Request.MemberAsString != "Inhibit")
            {
                context.ReplyUnknownMethodError();
                return ValueTask.CompletedTask;
            }

            var reader = context.Request.GetBodyReader();
            Inhibits.Add($"{reader.ReadString()}|{reader.ReadString()}|{reader.ReadString()}|{reader.ReadString()}");
            if (_used)
            {
                _pipes.Add(new(PipeDirection.In, HandleInheritability.None));
            }

            _used = true;
            using var writer = context.CreateReplyWriter("h");
            writer.WriteHandle(Pipe.ClientSafePipeHandle);
            context.Reply(writer.CreateMessage());

            // The application now holds the only open write end; ours must be closed for the read end to see the end of the file.
            Pipe.DisposeLocalCopyOfClientHandle();
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>The session manager.</summary>
    private sealed class FakeSession : IPathMethodHandler
    {
        /// <inheritdoc/>
        public string Path => LinuxSessionEndMessages.SessionPath;

        /// <inheritdoc/>
        public bool HandlesChildPaths => false;

        /// <summary>Gets the registrations.</summary>
        internal List<string> Registrations { get; } = [];

        /// <summary>Gets the answers.</summary>
        internal List<(bool Ready, string Reason)> Responses { get; } = [];

        /// <summary>Gets the object paths that were unregistered.</summary>
        internal List<string> Unregistrations { get; } = [];

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            var reader = context.Request.GetBodyReader();
            var member = context.Request.MemberAsString;
            if (member == "RegisterClient")
            {
                Registrations.Add(reader.ReadString());
                Registrations.Add(reader.ReadString());
                using var writer = context.CreateReplyWriter("o");
                writer.WriteObjectPath(ClientPath);
                context.Reply(writer.CreateMessage());
            }
            else if (member == "UnregisterClient")
            {
                Unregistrations.Add(reader.ReadObjectPathAsString());
                using var writer = context.CreateReplyWriter(null);
                context.Reply(writer.CreateMessage());
            }
            else
            {
                context.ReplyUnknownMethodError();
            }

            return ValueTask.CompletedTask;
        }
    }

    /// <summary>The client object of the session manager.</summary>
    /// <param name="owner">The session manager that records the answers.</param>
    private sealed class FakeClient(FakeSession owner) : IPathMethodHandler
    {
        /// <inheritdoc/>
        public string Path => ClientPath;

        /// <inheritdoc/>
        public bool HandlesChildPaths => false;

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            if (context.Request.MemberAsString != "EndSessionResponse")
            {
                context.ReplyUnknownMethodError();
                return ValueTask.CompletedTask;
            }

            var reader = context.Request.GetBodyReader();
            owner.Responses.Add((reader.ReadBool(), reader.ReadString()));
            using var writer = context.CreateReplyWriter(null);
            context.Reply(writer.CreateMessage());
            return ValueTask.CompletedTask;
        }
    }
}
