// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
namespace RPF.Linux.AtSpi;

/// <summary>The bus names, object paths, interface names and signal names of the AT-SPI2 protocol the server speaks.</summary>
internal static class AtSpiNames
{
    /// <summary>The session bus service that gives out the address of the accessibility bus.</summary>
    internal const string BusService = "org.a11y.Bus";

    /// <summary>The session bus object that gives out the address of the accessibility bus.</summary>
    internal const string BusPath = "/org/a11y/bus";

    /// <summary>The interface of the accessibility bus object.</summary>
    internal const string BusInterface = "org.a11y.Bus";

    /// <summary>The method that returns the accessibility bus address.</summary>
    internal const string GetAddressMethod = "GetAddress";

    /// <summary>The interface with the switches that say a screen reader is in use.</summary>
    internal const string StatusInterface = "org.a11y.Status";

    /// <summary>The property that is true when assistive technologies are enabled.</summary>
    internal const string IsEnabledProperty = "IsEnabled";

    /// <summary>The property that is true when a screen reader is running.</summary>
    internal const string ScreenReaderEnabledProperty = "ScreenReaderEnabled";

    /// <summary>The well known name of the registry daemon on the accessibility bus.</summary>
    internal const string RegistryService = "org.a11y.atspi.Registry";

    /// <summary>The prefix of every accessible object's path.</summary>
    internal const string ObjectPrefix = "/org/a11y/atspi/accessible";

    /// <summary>The path of the application object, the root of the tree.</summary>
    internal const string RootPath = "/org/a11y/atspi/accessible/root";

    /// <summary>The path that stands for no object.</summary>
    internal const string NullPath = "/org/a11y/atspi/null";

    /// <summary>The interface that lets an application attach itself to the registry's tree.</summary>
    internal const string SocketInterface = "org.a11y.atspi.Socket";

    /// <summary>The method that attaches an application.</summary>
    internal const string EmbedMethod = "Embed";

    /// <summary>The standard properties interface.</summary>
    internal const string PropertiesInterface = "org.freedesktop.DBus.Properties";

    /// <summary>The signal that reports a changed property.</summary>
    internal const string PropertiesChangedSignal = "PropertiesChanged";

    /// <summary>The Accessible interface.</summary>
    internal const string AccessibleInterface = "org.a11y.atspi.Accessible";

    /// <summary>The Application interface.</summary>
    internal const string ApplicationInterface = "org.a11y.atspi.Application";

    /// <summary>The Component interface.</summary>
    internal const string ComponentInterface = "org.a11y.atspi.Component";

    /// <summary>The Action interface.</summary>
    internal const string ActionInterface = "org.a11y.atspi.Action";

    /// <summary>The Text interface.</summary>
    internal const string TextInterface = "org.a11y.atspi.Text";

    /// <summary>The EditableText interface.</summary>
    internal const string EditableTextInterface = "org.a11y.atspi.EditableText";

    /// <summary>The Value interface.</summary>
    internal const string ValueInterface = "org.a11y.atspi.Value";

    /// <summary>The Selection interface.</summary>
    internal const string SelectionInterface = "org.a11y.atspi.Selection";

    /// <summary>The signal interface for object events.</summary>
    internal const string ObjectEventInterface = "org.a11y.atspi.Event.Object";

    /// <summary>The signal interface for window events.</summary>
    internal const string WindowEventInterface = "org.a11y.atspi.Event.Window";

    /// <summary>The signal interface for focus events.</summary>
    internal const string FocusEventInterface = "org.a11y.atspi.Event.Focus";

    /// <summary>The signature of an event signal: detail, two numbers, a value and a dictionary of properties.</summary>
    internal const string EventSignature = "siiva{sv}";

    /// <summary>The toolkit name the application reports.</summary>
    internal const string ToolkitName = "RPF";

    /// <summary>The version of the AT-SPI protocol the server follows.</summary>
    internal const string ProtocolVersion = "2.1";

    /// <summary>Gets the prefix of every accessible object path as UTF-8, with the trailing slash.</summary>
    internal static ReadOnlySpan<byte> ObjectPrefixSlashUtf8 => "/org/a11y/atspi/accessible/"u8;

    /// <summary>Gets the last segment of the root path as UTF-8.</summary>
    internal static ReadOnlySpan<byte> RootSegmentUtf8 => "root"u8;
}
