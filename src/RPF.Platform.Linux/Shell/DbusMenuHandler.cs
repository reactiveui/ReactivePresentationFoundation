// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Tmds.DBus.Protocol;
using OwnedBus = RPF.Linux.DBus.DBusConnection;

namespace RPF.Platform.Linux;

/// <summary>Serves a <see cref="DbusMenuModel"/> as a <c>com.canonical.dbusmenu</c> object, which launchers show as the quicklist of an application.</summary>
internal sealed class DbusMenuHandler : IPathMethodHandler
{
    /// <summary>The object path the menu is served at.</summary>
    internal const string MenuPath = "/com/rpf/jumplist";

    /// <summary>The name of the menu interface.</summary>
    internal const string InterfaceName = "com.canonical.dbusmenu";

    /// <summary>The reply type of <c>GetLayout</c>: the revision and the root with its children.</summary>
    private const string LayoutSignature = "u(ia{sv}av)";

    /// <summary>The type of an item with its properties and children, as it appears in a variant.</summary>
    private const string ItemSignature = "(ia{sv}av)";

    /// <summary>The version of the menu protocol that is served.</summary>
    private const uint ProtocolVersion = 3;

    /// <summary>The name of the standard properties interface.</summary>
    private const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    /// <summary>The error name for a call that names an unknown item or property.</summary>
    private const string InvalidArgs = "org.freedesktop.DBus.Error.InvalidArgs";

    /// <summary>The error returned when an activation does not come from the desktop shell.</summary>
    private const string AccessDenied = "org.freedesktop.DBus.Error.AccessDenied";

    /// <summary>The name of the status property of the menu interface.</summary>
    private const string StatusProperty = "Status";

    /// <summary>The model that is currently served.</summary>
    private DbusMenuModel _model = DbusMenuModel.Empty;

    /// <summary>The bus and well-known shell name whose current unique owner may activate entries.</summary>
    private EventAuthority? _eventAuthority;

    /// <inheritdoc/>
    public string Path => MenuPath;

    /// <inheritdoc/>
    public bool HandlesChildPaths => false;

    /// <summary>Gets the model that is served.</summary>
    internal DbusMenuModel Model => Volatile.Read(ref _model);

    /// <inheritdoc/>
    public async ValueTask HandleMethodAsync(MethodContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        try
        {
            if (IsActivationCall(context.Request) && !await IsEventSenderAuthorizedAsync(context.Request).ConfigureAwait(false))
            {
                context.ReplyError(AccessDenied, "Only the active desktop shell may activate menu items.");
                return;
            }

            Handle(context);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // A call that goes wrong must not close the connection the whole application uses for the launcher.
            if (!context.ReplySent)
            {
                context.ReplyError("org.freedesktop.DBus.Error.Failed", ex.Message);
            }
        }
    }

    /// <summary>Replaces the model that is served.</summary>
    /// <param name="model">The new model.</param>
    internal void SetModel(DbusMenuModel model) => Volatile.Write(ref _model, model);

    /// <summary>Sets the well-known desktop shell name whose unique owner may activate entries.</summary>
    /// <param name="connection">The session bus that authenticates sender and owner names.</param>
    /// <param name="service">The desktop shell's well-known name, or null when the desktop is unsupported.</param>
    internal void SetEventAuthority(OwnedBus connection, string? service)
    {
        ArgumentNullException.ThrowIfNull(connection);
        Volatile.Write(ref _eventAuthority, service is null ? null : new(connection, service));
    }

    /// <summary>Gets whether a call can invoke an application callback.</summary>
    /// <param name="request">The incoming call.</param>
    /// <returns>Whether the routed member is an activation method.</returns>
    private static bool IsActivationCall(Message request) =>
        request.InterfaceAsString != PropertiesInterface && request.MemberAsString is "Event" or "EventGroup";

    /// <summary>Compares the daemon-authenticated sender with the current owner of the configured shell name.</summary>
    /// <param name="request">The incoming activation call.</param>
    /// <returns>Whether the active desktop shell sent the call.</returns>
    private async ValueTask<bool> IsEventSenderAuthorizedAsync(Message request)
    {
        var authority = Volatile.Read(ref _eventAuthority);
        var sender = request.SenderAsString;
        if (authority is null || string.IsNullOrEmpty(sender))
        {
            return false;
        }

        var owner = await authority.Connection.GetNameOwnerAsync(authority.Service).ConfigureAwait(false);
        return string.Equals(sender, owner, StringComparison.Ordinal);
    }

    /// <summary>Writes the properties of an item.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="entry">The item, or null for the root.</param>
    private static void WriteProperties(ref MessageWriter writer, DbusMenuEntry? entry)
    {
        var start = writer.WriteDictionaryStart();
        if (entry is null)
        {
            writer.WriteDictionaryEntryStart();
            writer.WriteString("children-display");
            writer.WriteVariantString("submenu");
        }
        else if (entry.IsSeparator)
        {
            writer.WriteDictionaryEntryStart();
            writer.WriteString("type");
            writer.WriteVariantString("separator");
        }
        else
        {
            writer.WriteDictionaryEntryStart();
            writer.WriteString("label");
            writer.WriteVariantString(entry.Label);
            writer.WriteDictionaryEntryStart();
            writer.WriteString("enabled");
            writer.WriteVariantBool(entry.IsEnabled);
        }

        writer.WriteDictionaryEnd(start);
    }

    /// <summary>Writes an item without children.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="entry">The item.</param>
    private static void WriteLeaf(ref MessageWriter writer, DbusMenuEntry entry)
    {
        writer.WriteStructureStart();
        writer.WriteInt32(entry.Id);
        WriteProperties(ref writer, entry);
        var children = writer.WriteArrayStart(DBusType.Variant);
        writer.WriteArrayEnd(children);
    }

    /// <summary>Writes the root with its children.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="model">The menu.</param>
    /// <param name="withChildren">Whether the children are written.</param>
    private static void WriteRoot(ref MessageWriter writer, DbusMenuModel model, bool withChildren)
    {
        writer.WriteStructureStart();
        writer.WriteInt32(0);
        WriteProperties(ref writer, null);
        var children = writer.WriteArrayStart(DBusType.Variant);
        if (withChildren)
        {
            foreach (var entry in model.Entries)
            {
                writer.WriteSignature(ItemSignature);
                WriteLeaf(ref writer, entry);
            }
        }

        writer.WriteArrayEnd(children);
    }

    /// <summary>Writes an item with its properties for <c>GetGroupProperties</c>.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="entry">The item.</param>
    private static void WriteGroupItem(ref MessageWriter writer, DbusMenuEntry entry)
    {
        writer.WriteStructureStart();
        writer.WriteInt32(entry.Id);
        WriteProperties(ref writer, entry);
    }

    /// <summary>Reads a string property of an item.</summary>
    /// <param name="entry">The item, or null for the root.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The value, or null when the item has no such string property.</returns>
    private static string? PropertyValue(DbusMenuEntry? entry, string name) => (entry, name) switch
    {
        (null, "children-display") => "submenu",
        ({ IsSeparator: true }, "type") => "separator",
        ({ IsSeparator: false } item, "label") => item.Label,
        _ => null,
    };

    /// <summary>Replies with one boolean.</summary>
    /// <param name="context">The call.</param>
    /// <param name="signature">The signature of the reply.</param>
    /// <param name="value">The value.</param>
    private static void ReplyBool(MethodContext context, string signature, bool value)
    {
        var writer = context.CreateReplyWriter(signature);
        try
        {
            writer.WriteBool(value);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Answers <c>AboutToShowGroup</c>: nothing needs an update and every item is known.</summary>
    /// <param name="context">The call.</param>
    private static void ReplyAboutToShowGroup(MethodContext context)
    {
        var writer = context.CreateReplyWriter("aiai");
        try
        {
            ReadOnlySpan<int> none = [];
            writer.WriteArray(none);
            writer.WriteArray(none);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Answers <c>Properties.Get</c> for the properties of the menu interface.</summary>
    /// <param name="context">The call.</param>
    private static void ReplyPropertyGet(MethodContext context)
    {
        var reader = context.Request.GetBodyReader();
        _ = reader.ReadString();
        var name = reader.ReadString();
        var writer = context.CreateReplyWriter("v");
        try
        {
            if (name == "Version")
            {
                writer.WriteVariantUInt32(ProtocolVersion);
            }
            else if (name is "TextDirection" or StatusProperty)
            {
                writer.WriteVariantString(name == StatusProperty ? "normal" : "ltr");
            }
            else
            {
                context.ReplyError(InvalidArgs, "There is no such property.");
                return;
            }

            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Answers the standard property calls with the properties of the menu interface.</summary>
    /// <param name="context">The call.</param>
    /// <param name="member">The member that was called.</param>
    private static void HandleProperties(MethodContext context, string member)
    {
        if (member == "Get")
        {
            ReplyPropertyGet(context);
            return;
        }

        if (member != "GetAll")
        {
            context.ReplyUnknownMethodError();
            return;
        }

        var writer = context.CreateReplyWriter("a{sv}");
        try
        {
            var start = writer.WriteDictionaryStart();
            writer.WriteDictionaryEntryStart();
            writer.WriteString("Version");
            writer.WriteVariantUInt32(ProtocolVersion);
            writer.WriteDictionaryEntryStart();
            writer.WriteString("TextDirection");
            writer.WriteVariantString("ltr");
            writer.WriteDictionaryEntryStart();
            writer.WriteString(StatusProperty);
            writer.WriteVariantString("normal");
            writer.WriteDictionaryEnd(start);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Handles <c>Event</c>: a click runs the item.</summary>
    /// <param name="context">The call.</param>
    private void HandleEvent(MethodContext context)
    {
        var reader = context.Request.GetBodyReader();
        var id = reader.ReadInt32();
        var type = reader.ReadString();
        _ = Activate(id, type);
        using var writer = context.CreateReplyWriter(null);
        context.Reply(writer.CreateMessage());
    }

    /// <summary>Routes a call.</summary>
    /// <param name="context">The call.</param>
    private void Handle(MethodContext context)
    {
        var request = context.Request;
        var member = request.MemberAsString;
        if (request.InterfaceAsString == PropertiesInterface)
        {
            HandleProperties(context, member ?? string.Empty);
            return;
        }

        Action<DbusMenuHandler, MethodContext>? action = member switch
        {
            "GetLayout" => static (handler, call) => handler.ReplyLayout(call),
            "GetGroupProperties" => static (handler, call) => handler.ReplyGroupProperties(call),
            "GetProperty" => static (handler, call) => handler.ReplyProperty(call),
            "Event" => static (handler, call) => handler.HandleEvent(call),
            "EventGroup" => static (handler, call) => handler.HandleEventGroup(call),
            "AboutToShow" => static (_, call) => ReplyBool(call, "b", false),
            "AboutToShowGroup" => static (_, call) => ReplyAboutToShowGroup(call),
            _ => null,
        };
        if (action is null)
        {
            context.ReplyUnknownMethodError();
            return;
        }

        action(this, context);
    }

    /// <summary>Answers <c>GetLayout</c> with the revision and the layout below the requested parent.</summary>
    /// <param name="context">The call.</param>
    private void ReplyLayout(MethodContext context)
    {
        var reader = context.Request.GetBodyReader();
        var parent = reader.ReadInt32();
        var depth = reader.ReadInt32();
        var model = Model;
        var leaf = parent == 0 ? null : model.Find(parent);
        if (parent != 0 && leaf is null)
        {
            context.ReplyError(InvalidArgs, "There is no such menu item.");
            return;
        }

        var writer = context.CreateReplyWriter(LayoutSignature);
        try
        {
            writer.WriteUInt32(model.Revision);
            if (parent == 0)
            {
                WriteRoot(ref writer, model, depth != 0);
            }
            else
            {
                WriteLeaf(ref writer, leaf!);
            }

            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Answers <c>GetGroupProperties</c> with the properties of the requested items, or of all items when none are requested.</summary>
    /// <param name="context">The call.</param>
    private void ReplyGroupProperties(MethodContext context)
    {
        var reader = context.Request.GetBodyReader();
        var requested = reader.ReadArrayOfInt32();
        var model = Model;
        var writer = context.CreateReplyWriter("a(ia{sv})");
        try
        {
            var start = writer.WriteArrayStart(DBusType.Struct);
            if (requested.Length == 0)
            {
                foreach (var entry in model.Entries)
                {
                    WriteGroupItem(ref writer, entry);
                }
            }

            foreach (var id in requested)
            {
                if (model.Find(id) is { } found)
                {
                    WriteGroupItem(ref writer, found);
                }
            }

            writer.WriteArrayEnd(start);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Answers <c>GetProperty</c> with one property of an item.</summary>
    /// <param name="context">The call.</param>
    private void ReplyProperty(MethodContext context)
    {
        var reader = context.Request.GetBodyReader();
        var id = reader.ReadInt32();
        var name = reader.ReadString();
        var entry = id == 0 ? null : Model.Find(id);
        if (id != 0 && entry is null)
        {
            context.ReplyError(InvalidArgs, "There is no such menu item.");
            return;
        }

        var writer = context.CreateReplyWriter("v");
        try
        {
            if (name == "enabled" && entry is { IsSeparator: false })
            {
                writer.WriteVariantBool(entry.IsEnabled);
                context.Reply(writer.CreateMessage());
                return;
            }

            var value = PropertyValue(entry, name);
            if (value is null)
            {
                context.ReplyError(InvalidArgs, "There is no such property.");
                return;
            }

            writer.WriteVariantString(value);
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Handles <c>EventGroup</c>: the events of several items.</summary>
    /// <param name="context">The call.</param>
    private void HandleEventGroup(MethodContext context)
    {
        var reader = context.Request.GetBodyReader();
        var end = reader.ReadArrayStart(DBusType.Struct);
        var unknown = new List<int>();
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            var id = reader.ReadInt32();
            var type = reader.ReadString();
            _ = reader.ReadVariantValue();
            _ = reader.ReadUInt32();
            if (!Activate(id, type))
            {
                unknown.Add(id);
            }
        }

        var writer = context.CreateReplyWriter("ai");
        try
        {
            writer.WriteArray(unknown.ToArray());
            context.Reply(writer.CreateMessage());
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Runs the item that an event names when the event is a click.</summary>
    /// <param name="id">The identifier of the item.</param>
    /// <param name="type">The type of the event.</param>
    /// <returns>Whether the item exists.</returns>
    private bool Activate(int id, string type)
    {
        var entry = Model.Find(id);
        if (entry is null)
        {
            return false;
        }

        if (type != "clicked" || !entry.IsEnabled)
        {
            return true;
        }

        entry.Activate?.Invoke();
        return true;
    }

    /// <summary>The session bus authority used to validate activation senders.</summary>
    /// <param name="Connection">The connection to the authenticating bus daemon.</param>
    /// <param name="Service">The expected desktop shell's well-known name.</param>
    private sealed record EventAuthority(OwnedBus Connection, string Service);
}
