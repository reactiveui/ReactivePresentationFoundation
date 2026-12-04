// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Tmds.DBus.Protocol;
using ProtocolBus = Tmds.DBus.Protocol.DBusConnection;

namespace RPF.Platform.Linux;

/// <summary>Writes the calls to the login manager (<c>org.freedesktop.login1</c>) and to the GNOME session manager that session ending needs.</summary>
internal static class LinuxSessionEndMessages
{
    /// <summary>The bus name of the login manager on the system bus.</summary>
    internal const string LoginService = "org.freedesktop.login1";

    /// <summary>The object path of the login manager.</summary>
    internal const string LoginPath = "/org/freedesktop/login1";

    /// <summary>The interface of the login manager.</summary>
    internal const string LoginInterface = "org.freedesktop.login1.Manager";

    /// <summary>The signal that announces a shutdown or restart.</summary>
    internal const string PrepareForShutdown = "PrepareForShutdown";

    /// <summary>The bus name of the GNOME session manager on the session bus.</summary>
    internal const string SessionService = "org.gnome.SessionManager";

    /// <summary>The object path of the session manager.</summary>
    internal const string SessionPath = "/org/gnome/SessionManager";

    /// <summary>The interface of the session manager.</summary>
    internal const string SessionInterface = "org.gnome.SessionManager";

    /// <summary>The interface of a client that the session manager asks.</summary>
    internal const string ClientInterface = "org.gnome.SessionManager.ClientPrivate";

    /// <summary>The signal that asks the client whether the session may end.</summary>
    internal const string QueryEndSession = "QueryEndSession";

    /// <summary>The signal that tells the client the session ends now.</summary>
    internal const string EndSession = "EndSession";

    /// <summary>The signal that tells the client the end of the session was canceled.</summary>
    internal const string CancelEndSession = "CancelEndSession";

    /// <summary>The what argument of the inhibitor: a delay inhibitor holds the shutdown back only for a bounded time.</summary>
    internal const string InhibitWhat = "shutdown";

    /// <summary>The mode argument of the inhibitor.</summary>
    internal const string InhibitMode = "delay";

    /// <summary>Why the application holds the inhibitor, which the login manager shows to the user.</summary>
    internal const string InhibitReason = "Letting the application handle the end of the session";

    /// <summary>The text with which a canceling application tells the session manager why.</summary>
    internal const string CancelReason = "The application canceled the end of the session";

    /// <summary>Writes the arguments of a call.</summary>
    /// <param name="writer">The writer.</param>
    private delegate void WriteArguments(ref MessageWriter writer);

    /// <summary>Writes the call that takes a delay inhibitor.</summary>
    /// <param name="connection">The system bus connection.</param>
    /// <param name="who">The name of the application that the login manager shows.</param>
    /// <returns>The message; its reply holds the file descriptor of the inhibitor.</returns>
    internal static MessageBuffer Inhibit(ProtocolBus connection, string who) =>
        Call(connection, LoginService, LoginPath, LoginInterface, "Inhibit", "ssss", (ref MessageWriter writer) =>
        {
            writer.WriteString(InhibitWhat);
            writer.WriteString(who);
            writer.WriteString(InhibitReason);
            writer.WriteString(InhibitMode);
        });

    /// <summary>Writes the call that registers the application as a client of the session manager.</summary>
    /// <param name="connection">The session bus connection.</param>
    /// <param name="applicationId">The identifier of the application, such as the name of its desktop file.</param>
    /// <param name="startupId">The startup identifier that the session manager handed to the application, or an empty string.</param>
    /// <returns>The message; its reply holds the object path of the client.</returns>
    internal static MessageBuffer RegisterClient(ProtocolBus connection, string applicationId, string startupId) =>
        Call(connection, SessionService, SessionPath, SessionInterface, "RegisterClient", "ss", (ref MessageWriter writer) =>
        {
            writer.WriteString(applicationId);
            writer.WriteString(startupId);
        });

    /// <summary>Writes the call that removes the application from the clients of the session manager.</summary>
    /// <param name="connection">The session bus connection.</param>
    /// <param name="clientPath">The object path that <c>RegisterClient</c> returned.</param>
    /// <returns>The message.</returns>
    internal static MessageBuffer UnregisterClient(ProtocolBus connection, string clientPath) =>
        Call(connection, SessionService, SessionPath, SessionInterface, "UnregisterClient", "o", (ref MessageWriter writer) => writer.WriteObjectPath(clientPath));

    /// <summary>Writes the answer to a query or to the end of the session.</summary>
    /// <param name="connection">The session bus connection.</param>
    /// <param name="clientPath">The object path of the client.</param>
    /// <param name="ready">True when the session may end.</param>
    /// <returns>The message.</returns>
    internal static MessageBuffer EndSessionResponse(ProtocolBus connection, string clientPath, bool ready) =>
        Call(connection, SessionService, clientPath, ClientInterface, "EndSessionResponse", "bs", (ref MessageWriter writer) =>
        {
            writer.WriteBool(ready);
            writer.WriteString(ready ? string.Empty : CancelReason);
        });

    /// <summary>Writes a method call.</summary>
    /// <param name="connection">The connection.</param>
    /// <param name="destination">The bus name of the service.</param>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The method.</param>
    /// <param name="signature">The signature of the arguments.</param>
    /// <param name="writeArguments">Writes the arguments.</param>
    /// <returns>The message.</returns>
    private static MessageBuffer Call(ProtocolBus connection, string destination, string path, string interfaceName, string member, string signature, WriteArguments writeArguments)
    {
        var writer = connection.GetMessageWriter();
        try
        {
            writer.WriteMethodCallHeader(destination, path, interfaceName, member, signature);
            writeArguments(ref writer);
            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }
}
