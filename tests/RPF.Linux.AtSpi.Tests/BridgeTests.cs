// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation.Peers;
using RPF.Accessibility.Mirror;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Runs the whole bridge against a private D-Bus daemon, with a stand-in registry and a client that asks what a screen reader asks.</summary>
public sealed class BridgeTests
{
    /// <summary>The service name of the stand-in registry.</summary>
    private const string Registry = "org.a11y.atspi.Registry";

    /// <summary>The number of controls in the test window.</summary>
    private const int ControlCount = 2;

    /// <summary>An offset inside the second word of the text box.</summary>
    private const int WordOffset = 7;

    /// <summary>How often the wait checks its condition, in milliseconds.</summary>
    private const int PollMilliseconds = 25;

    /// <summary>How long the wait gives up after, in seconds.</summary>
    private const int TimeoutSeconds = 10;

    /// <summary>The AT-SPI code for a word stretch.</summary>
    private const uint WordGranularity = 1;

    /// <summary>A screen reader walks the tree, reads properties and text, and acts on a control.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task ClientCanWalkReadAndActOnTheTree()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        using var ui = await UiThread.StartAsync();
        using var registry = await StartRegistryAsync(daemon.Address);
        var clicks = new int[1];
        var parts = await ui.InvokeAsync(static () => new Parts());
        await ui.InvokeAsync(() => parts.Button.Click += (_, _) => clicks[0]++);
        var options = new AtSpiBridgeOptions { BusAddress = daemon.Address, ApplicationName = "Bridge test" };
        using var bridge = await AtSpiBridge.StartAsync(new FixedRoots(parts.Window), ui.Dispatcher, options, CancellationToken.None);
        await Assert.That(bridge).IsNotNull();

        using var client = new DBusConnection(daemon.Address);
        await client.ConnectAsync();
        var target = bridge!.BusName;

        var rootChildren = await ChildrenAsync(client, target, AtSpiNames.RootPath);
        await Assert.That(rootChildren.Count).IsEqualTo(1);
        await Assert.That(await PropertyStringAsync(client, target, AtSpiNames.RootPath, "Name")).IsEqualTo("Bridge test");

        var windowPath = rootChildren[0];
        await Assert.That(await StringCallAsync(client, target, windowPath, AtSpiNames.AccessibleInterface, "GetRoleName")).IsEqualTo("frame");
        var controls = await ChildrenAsync(client, target, windowPath);
        await Assert.That(controls.Count).IsEqualTo(ControlCount);

        var buttonPath = controls[0];
        await Assert.That(await PropertyStringAsync(client, target, buttonPath, "Name")).IsEqualTo("Save");
        await Assert.That(await StringCallAsync(client, target, buttonPath, AtSpiNames.AccessibleInterface, "GetRoleName")).IsEqualTo("push button");
        await Assert.That(await DoActionAsync(client, target, buttonPath, 0)).IsTrue();
        await WaitForAsync(() => clicks[0] == 1);
        await Assert.That(clicks[0]).IsEqualTo(1);

        var entryPath = controls[1];
        await Assert.That(await TextAtOffsetAsync(client, target, entryPath, WordOffset)).IsEqualTo("world. ");
    }

    /// <summary>A request for a node that is gone gets the unknown object error instead of another node.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    public async Task UnknownPathGetsAnError()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        using var ui = await UiThread.StartAsync();
        using var registry = await StartRegistryAsync(daemon.Address);
        var parts = await ui.InvokeAsync(static () => new Parts());
        var options = new AtSpiBridgeOptions { BusAddress = daemon.Address };
        using var bridge = await AtSpiBridge.StartAsync(new FixedRoots(parts.Window), ui.Dispatcher, options, CancellationToken.None);
        using var client = new DBusConnection(daemon.Address);
        await client.ConnectAsync();
        var failed = false;
        try
        {
            _ = await PropertyStringAsync(client, bridge!.BusName, $"{AtSpiNames.ObjectPrefix}/999999", "Name");
        }
        catch (DBusErrorReplyException ex)
        {
            failed = ex.ErrorName == AtSpiCall.UnknownObjectError;
        }

        await Assert.That(failed).IsTrue();
    }

    /// <summary>Starts a connection that owns the registry name and accepts the embed call.</summary>
    /// <param name="address">The bus address.</param>
    /// <returns>The connection, to dispose at the end of the test.</returns>
    private static async Task<DBusConnection> StartRegistryAsync(string address)
    {
        var connection = new DBusConnection(address);
        await connection.ConnectAsync();
        connection.AddMethodHandler(new EmbedHandler());
        await connection.RequestNameAsync(Registry, RequestNameOptions.Default);
        return connection;
    }

    /// <summary>Waits until a condition holds, up to a deadline.</summary>
    /// <param name="condition">The condition.</param>
    /// <returns>A task that finishes when the condition holds.</returns>
    private static async Task WaitForAsync(Func<bool> condition)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(PollMilliseconds));
        using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
        while (!condition())
        {
            _ = await timer.WaitForNextTickAsync(cancellation.Token);
        }
    }

    /// <summary>Calls a method with no arguments that returns a string.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge's bus name.</param>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The method.</param>
    /// <returns>The string.</returns>
    private static Task<string> StringCallAsync(DBusConnection client, string target, string path, string interfaceName, string member)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, path, interfaceName, member);
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadString());
    }

    /// <summary>Reads a string property of the Accessible interface.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge's bus name.</param>
    /// <param name="path">The object path.</param>
    /// <param name="property">The property.</param>
    /// <returns>The string.</returns>
    private static Task<string> PropertyStringAsync(DBusConnection client, string target, string path, string property)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, path, AtSpiNames.PropertiesInterface, "Get", "ss");
            writer.WriteString(AtSpiNames.AccessibleInterface);
            writer.WriteString(property);
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadVariantValue().GetString());
    }

    /// <summary>Lists the object paths of a node's children.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge's bus name.</param>
    /// <param name="path">The object path.</param>
    /// <returns>The children's paths.</returns>
    private static Task<List<string>> ChildrenAsync(DBusConnection client, string target, string path)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, path, AtSpiNames.AccessibleInterface, "GetChildren");
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (reply, _) => ReadReferences(reply));
    }

    /// <summary>Reads an array of references.</summary>
    /// <param name="reply">The reply.</param>
    /// <returns>The paths.</returns>
    private static List<string> ReadReferences(Message reply)
    {
        var reader = reply.GetBodyReader();
        var end = reader.ReadArrayStart(DBusType.Struct);
        var paths = new List<string>();
        while (reader.HasNext(end))
        {
            reader.AlignStruct();
            _ = reader.ReadString();
            paths.Add(reader.ReadObjectPathAsString());
        }

        return paths;
    }

    /// <summary>Starts an action.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge's bus name.</param>
    /// <param name="path">The object path.</param>
    /// <param name="index">The action's number.</param>
    /// <returns>Whether the action was started.</returns>
    private static Task<bool> DoActionAsync(DBusConnection client, string target, string path, int index)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, path, AtSpiNames.ActionInterface, "DoAction", "i");
            writer.WriteInt32(index);
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadBool());
    }

    /// <summary>Asks for the word stretch at an offset.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge's bus name.</param>
    /// <param name="path">The object path.</param>
    /// <param name="offset">The offset.</param>
    /// <returns>The text of the stretch.</returns>
    private static Task<string> TextAtOffsetAsync(DBusConnection client, string target, string path, int offset)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, path, AtSpiNames.TextInterface, "GetStringAtOffset", "iu");
            writer.WriteInt32(offset);
            writer.WriteUInt32(WordGranularity);
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (reply, _) => reply.GetBodyReader().ReadString());
    }

    /// <summary>Accepts the embed call and answers nothing else.</summary>
    private sealed class EmbedHandler : IPathMethodHandler
    {
        /// <inheritdoc/>
        public string Path => AtSpiNames.RootPath;

        /// <inheritdoc/>
        public bool HandlesChildPaths => false;

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            using var writer = context.CreateReplyWriter("(so)");
            writer.WriteStructureStart();
            writer.WriteString(string.Empty);
            writer.WriteObjectPath(AtSpiNames.NullPath);
            context.Reply(writer.CreateMessage());
            return ValueTask.CompletedTask;
        }
    }

    /// <summary>Gives the bridge one window as the top of the tree.</summary>
    private sealed class FixedRoots : IPeerRootSource
    {
        /// <summary>The window.</summary>
        private readonly Window _window;

        /// <summary>Initializes a new instance of the <see cref="FixedRoots"/> class.</summary>
        /// <param name="window">The window.</param>
        internal FixedRoots(Window window) => _window = window;

        /// <inheritdoc/>
        public void CollectRoots(List<AutomationPeer> roots) => roots.Add(UIElementAutomationPeer.CreatePeerForElement(_window)!);
    }

    /// <summary>A window with a button and a text box.</summary>
    private sealed class Parts
    {
        /// <summary>Initializes a new instance of the <see cref="Parts"/> class. It must run on the UI thread.</summary>
        internal Parts()
        {
            Button = new Button { Content = "Save" };
            var panel = new StackPanel();
            _ = panel.Children.Add(Button);
            _ = panel.Children.Add(new TextBox { Text = "Hello world. Second sentence." });
            Window = new Window { Title = "Main", Content = panel };
        }

        /// <summary>Gets the button.</summary>
        internal Button Button { get; }

        /// <summary>Gets the window.</summary>
        internal Window Window { get; }
    }
}
