// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using Tmds.DBus.Protocol;
using ProtocolBus = Tmds.DBus.Protocol.DBusConnection;

namespace RPF.Platform.Linux;

/// <summary>Writes the <c>Update</c> signal of the <c>com.canonical.Unity.LauncherEntry</c> interface, which GNOME Dash to Dock, KDE Plasma and Unity listen to.</summary>
internal static class LauncherEntryMessages
{
    /// <summary>The name of the interface.</summary>
    internal const string InterfaceName = "com.canonical.Unity.LauncherEntry";

    /// <summary>The name of the signal.</summary>
    internal const string UpdateMember = "Update";

    /// <summary>The prefix of the object path that the signal is sent from.</summary>
    internal const string PathPrefix = "/com/canonical/unity/launcherentry/";

    /// <summary>The signature of the signal: the application URI and its properties.</summary>
    private const string UpdateSignature = "sa{sv}";

    /// <summary>Writes the signal that tells the launcher the properties of an application.</summary>
    /// <param name="connection">The connection that sends the signal.</param>
    /// <param name="path">The object path the signal comes from.</param>
    /// <param name="applicationUri">The URI of the application, such as <c>application://app.desktop</c>.</param>
    /// <param name="properties">The properties to set.</param>
    /// <returns>The message.</returns>
    internal static MessageBuffer Update(ProtocolBus connection, string path, string applicationUri, in LauncherEntryProperties properties)
    {
        var writer = connection.GetMessageWriter();
        try
        {
            writer.WriteSignalHeader(null, path, InterfaceName, UpdateMember, UpdateSignature);
            writer.WriteString(applicationUri);
            var start = writer.WriteDictionaryStart();
            WriteEntry(ref writer, "progress-visible", properties.ProgressVisible);
            WriteEntry(ref writer, "progress", properties.Progress);
            WriteEntry(ref writer, "urgent", properties.Urgent);
            WriteEntry(ref writer, "count-visible", false);
            WriteEntry(ref writer, "count", 0L);
            if (properties.Quicklist is not null)
            {
                writer.WriteDictionaryEntryStart();
                writer.WriteString("quicklist");
                writer.WriteVariantString(properties.Quicklist);
            }

            writer.WriteDictionaryEnd(start);
            return writer.CreateMessage();
        }
        finally
        {
            writer.Dispose();
        }
    }

    /// <summary>Writes a boolean entry of the property dictionary.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="value">The value.</param>
    private static void WriteEntry(ref MessageWriter writer, string propertyName, bool value)
    {
        writer.WriteDictionaryEntryStart();
        writer.WriteString(propertyName);
        writer.WriteVariantBool(value);
    }

    /// <summary>Writes a floating point entry of the property dictionary.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="value">The value.</param>
    private static void WriteEntry(ref MessageWriter writer, string propertyName, double value)
    {
        writer.WriteDictionaryEntryStart();
        writer.WriteString(propertyName);
        writer.WriteVariantDouble(value);
    }

    /// <summary>Writes a 64-bit integer entry of the property dictionary.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="propertyName">The name of the property.</param>
    /// <param name="value">The value.</param>
    private static void WriteEntry(ref MessageWriter writer, string propertyName, long value)
    {
        writer.WriteDictionaryEntryStart();
        writer.WriteString(propertyName);
        writer.WriteVariantInt64(value);
    }
}
