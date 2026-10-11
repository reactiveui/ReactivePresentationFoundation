// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;
using RPF.Accessibility.Mirror;
using RPF.Presentation.Automation;
using TUnit.Core.Enums;
using Tmds.DBus.Protocol;

namespace RPF.Linux.AtSpi.Tests;

/// <summary>Runs the whole bridge against a private D-Bus daemon, with a stand-in registry and a client that asks what a screen reader asks.</summary>
[NotInParallel]
public sealed class BridgeTests
{
    /// <summary>The service name of the server the handler measurement talks to.</summary>
    private const string ServerName = "test.rpf.Measured";

    /// <summary>The Accessible method that returns a role's name.</summary>
    private const string RoleNameMember = "GetRoleName";

    /// <summary>The number of controls in the test window.</summary>
    private const int ControlCount = 2;

    /// <summary>The time allowed for an automation click to reach the UI thread.</summary>
    private const int ClickTimeoutSeconds = 2;

    /// <summary>An offset inside the second word of the text box.</summary>
    private const int WordOffset = 7;

    /// <summary>How many calls the allocation measurement makes to warm up.</summary>
    private const int CallCount = 500;

    /// <summary>How many rounds of calls the allocation measurement makes for each request.</summary>
    private const int Rounds = 5;

    /// <summary>How many calls are in each round.</summary>
    private const int RoundCalls = 100;

    /// <summary>The AT-SPI code for a word stretch.</summary>
    private const uint WordGranularity = 1;

    /// <summary>A screen reader walks the tree, reads properties and text, and acts on a control.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task ClientCanWalkReadAndActOnTheTree()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        using var ui = await UiThread.StartAsync();
        using var registry = await FakeRegistry.StartAsync(daemon.Address);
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
        await Assert.That(await StringCallAsync(client, target, windowPath, AtSpiNames.AccessibleInterface, RoleNameMember)).IsEqualTo("frame");
        var controls = await ChildrenAsync(client, target, windowPath);
        await Assert.That(controls.Count).IsEqualTo(ControlCount);

        var buttonPath = controls[0];
        await Assert.That(await PropertyStringAsync(client, target, buttonPath, "Name")).IsEqualTo("Save");
        await Assert.That(await StringCallAsync(client, target, buttonPath, AtSpiNames.AccessibleInterface, RoleNameMember)).IsEqualTo("push button");
        await Assert.That(await DoActionAsync(client, target, buttonPath, 0)).IsTrue();
        await Eventually.HoldsAsync(() => clicks[0] == 1);
        await Assert.That(clicks[0]).IsEqualTo(1);

        var entryPath = controls[1];
        await Assert.That(await TextAtOffsetAsync(client, target, entryPath, WordOffset)).IsEqualTo("world. ");
    }

    /// <summary>A failed registry attachment unregisters the mirror created during startup.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task FailedRegistryAttachmentUnregistersMirror()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        using var ui = await UiThread.StartAsync();
        var parts = await ui.InvokeAsync(static () => new Parts());
        var options = new AtSpiBridgeOptions { BusAddress = daemon.Address };
        await Assert.That(AutomationPeerObservers.HasObservers).IsFalse();

        await Assert.That(async () => await AtSpiBridge.StartAsync(new FixedRoots(parts.Window), ui.Dispatcher, options, CancellationToken.None))
            .Throws<DBusErrorReplyException>();

        await Assert.That(AutomationPeerObservers.HasObservers).IsFalse();
    }

    /// <summary>An enabled button can be invoked even when its window is not visible.</summary>
    /// <param name="visibility">The containing window's visibility.</param>
    /// <param name="repeat">Whether to use a repeat button.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(Visibility.Hidden, false)]
    [Arguments(Visibility.Collapsed, false)]
    [Arguments(Visibility.Hidden, true)]
    [Arguments(Visibility.Collapsed, true)]
    public async Task InvokeEnabledButtonInInvisibleWindowRaisesClick(Visibility visibility, bool repeat)
    {
        using var ui = await UiThread.StartAsync();
        var clicked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await ui.InvokeAsync(() =>
        {
            ButtonBase button = repeat ? new RepeatButton() : new Button();
            _ = new Window { Content = button, Visibility = visibility };
            button.Click += (_, _) => clicked.TrySetResult();
            IInvokeProvider provider = repeat ? new RepeatButtonAutomationPeer((RepeatButton)button) : new ButtonAutomationPeer((Button)button);
            provider.Invoke();
        });

        await clicked.Task.WaitAsync(TimeSpan.FromSeconds(ClickTimeoutSeconds));
        await Assert.That(clicked.Task.IsCompletedSuccessfully).IsTrue();
    }

    /// <summary>A disabled button rejects automation invocation.</summary>
    /// <param name="repeat">Whether to use a repeat button.</param>
    /// <returns>The assertion task.</returns>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvokeDisabledButtonThrows(bool repeat)
    {
        using var ui = await UiThread.StartAsync();
        await Assert.That(async () => await ui.InvokeAsync(() =>
        {
            ButtonBase button = repeat ? new RepeatButton() : new Button();
            button.IsEnabled = false;
            IInvokeProvider provider = repeat ? new RepeatButtonAutomationPeer((RepeatButton)button) : new ButtonAutomationPeer((Button)button);
            provider.Invoke();
        })).Throws<ElementNotEnabledException>();
    }

    /// <summary>Routing and answering a request allocates nothing on the thread that serves it.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task AnsweringARequestAllocatesNothingOnTheServingThread()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        using var ui = await UiThread.StartAsync();
        using var server = new DBusConnection(daemon.Address);
        await server.ConnectAsync();
        var backend = new AtSpiBackend(server);
        var (fixture, paths) = await ui.InvokeAsync(() =>
        {
            var created = MirrorFixture.Create(backend);
            return (created, new Paths(
                PathOf(created, AutomationControlType.Button),
                PathOf(created, AutomationControlType.Window),
                PathOf(created, AutomationControlType.Edit),
                PathOf(created, AutomationControlType.Slider)));
        });
        using var mirrorOwner = fixture;
        var buttonPath = paths.Button;
        var measuring = new MeasuringHandler(new AtSpiRequestHandler(fixture.Mirror));
        server.AddMethodHandler(measuring);
        await server.RequestNameAsync(ServerName, RequestNameOptions.Default);
        using var client = new DBusConnection(daemon.Address);
        await client.ConnectAsync();

        var requests = new (string Name, Func<Task> Call)[]
        {
            ("GetRoleName", async () => _ = await StringCallAsync(client, ServerName, buttonPath, AtSpiNames.AccessibleInterface, RoleNameMember)),
            ("Name", async () => _ = await PropertyStringAsync(client, ServerName, buttonPath, "Name")),
            ("GetChildren", async () => _ = await ChildrenAsync(client, ServerName, paths.Window)),
            ("GetStringAtOffset", async () => _ = await TextAtOffsetAsync(client, ServerName, paths.Edit, WordOffset)),
            ("GetState", async () => _ = await CallIgnoringReplyAsync(client, ServerName, buttonPath, AtSpiNames.AccessibleInterface, "GetState")),
            ("GetIndexInParent", async () => _ = await CallIgnoringReplyAsync(client, ServerName, buttonPath, AtSpiNames.AccessibleInterface, "GetIndexInParent")),
            ("GetAttributes", async () => _ = await CallIgnoringReplyAsync(client, ServerName, buttonPath, AtSpiNames.AccessibleInterface, "GetAttributes")),
            ("GetInterfaces", async () => _ = await CallIgnoringReplyAsync(client, ServerName, buttonPath, AtSpiNames.AccessibleInterface, "GetInterfaces")),
            ("Parent", async () => _ = await PropertyIgnoringValueAsync(client, ServerName, buttonPath, AtSpiNames.AccessibleInterface, "Parent")),
            ("ChildCount", async () => _ = await PropertyIgnoringValueAsync(client, ServerName, paths.Window, AtSpiNames.AccessibleInterface, "ChildCount")),
            ("NActions", async () => _ = await PropertyIgnoringValueAsync(client, ServerName, buttonPath, AtSpiNames.ActionInterface, "NActions")),
            ("CharacterCount", async () => _ = await PropertyIgnoringValueAsync(client, ServerName, paths.Edit, AtSpiNames.TextInterface, "CharacterCount")),
            ("CurrentValue", async () => _ = await PropertyIgnoringValueAsync(client, ServerName, paths.Slider, AtSpiNames.ValueInterface, "CurrentValue")),
        };
        var report = new List<string>();
        foreach (var (name, call) in requests)
        {
            var least = await LeastBytesAsync(measuring, call);
            if (least != 0)
            {
                report.Add($"{name}={least / RoundCalls}");
            }
        }

        await Assert.That(string.Join(' ', report)).IsEqualTo(string.Empty).Because("each of these requests allocated bytes (per call) on the serving thread");
    }

    /// <summary>A request for a node that is gone gets the unknown object error instead of another node.</summary>
    /// <returns>The assertion task.</returns>
    [Test]
    [RunOn(OS.Linux)]
    public async Task UnknownPathGetsAnError()
    {
        using var daemon = await PrivateDaemon.StartAsync();
        using var ui = await UiThread.StartAsync();
        using var registry = await FakeRegistry.StartAsync(daemon.Address);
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

    /// <summary>Measures the fewest bytes the handler allocates in a round of calls.</summary>
    /// <remarks>
    /// A request that allocates does so in every round. The runtime itself can add a few bytes to one round (tiered compilation, for
    /// example), so the least of several rounds is the cost of the request.
    /// </remarks>
    /// <param name="measuring">The handler wrapper that counts bytes.</param>
    /// <param name="call">The request to make.</param>
    /// <returns>The fewest bytes allocated in any round.</returns>
    private static async Task<long> LeastBytesAsync(MeasuringHandler measuring, Func<Task> call)
    {
        for (var warm = 0; warm < CallCount; warm++)
        {
            await call();
        }

        var least = long.MaxValue;
        for (var round = 0; round < Rounds; round++)
        {
            measuring.Reset();
            for (var run = 0; run < RoundCalls; run++)
            {
                await call();
            }

            least = Math.Min(least, measuring.Bytes);
        }

        return least;
    }

    /// <summary>Builds the object path of the first node with a control type.</summary>
    /// <param name="fixture">The mirrored window.</param>
    /// <param name="type">The control type.</param>
    /// <returns>The object path.</returns>
    private static string PathOf(MirrorFixture fixture, AutomationControlType type) => $"{AtSpiNames.ObjectPrefix}/{fixture.Store.IdOf(fixture.Find(type))}";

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

    /// <summary>Calls a method with no arguments and ignores the reply.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge's bus name.</param>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface.</param>
    /// <param name="member">The method.</param>
    /// <returns>A task that finishes when the reply arrives.</returns>
    private static Task<bool> CallIgnoringReplyAsync(DBusConnection client, string target, string path, string interfaceName, string member)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, path, interfaceName, member);
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (_, _) => true);
    }

    /// <summary>Reads a property of any interface and ignores its value.</summary>
    /// <param name="client">The client connection.</param>
    /// <param name="target">The bridge's bus name.</param>
    /// <param name="path">The object path.</param>
    /// <param name="interfaceName">The interface the property belongs to.</param>
    /// <param name="property">The property.</param>
    /// <returns>A task that finishes when the reply arrives.</returns>
    private static Task<bool> PropertyIgnoringValueAsync(DBusConnection client, string target, string path, string interfaceName, string property)
    {
        MessageBuffer message;
        using (var writer = client.GetMessageWriter())
        {
            writer.WriteMethodCallHeader(target, path, AtSpiNames.PropertiesInterface, "Get", "ss");
            writer.WriteString(interfaceName);
            writer.WriteString(property);
            message = writer.CreateMessage();
        }

        return client.CallMethodAsync(message, static (_, _) => true);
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

    /// <summary>The object paths of three nodes in the fixture.</summary>
    /// <param name="Button">The button.</param>
    /// <param name="Window">The window.</param>
    /// <param name="Edit">The text box.</param>
    /// <param name="Slider">The slider.</param>
    private readonly record struct Paths(string Button, string Window, string Edit, string Slider);

    /// <summary>Passes each request to another handler and adds up the bytes that handler allocates on the serving thread.</summary>
    private sealed class MeasuringHandler : IPathMethodHandler
    {
        /// <summary>The handler being measured.</summary>
        private readonly AtSpiRequestHandler _inner;

        /// <summary>Initializes a new instance of the <see cref="MeasuringHandler"/> class.</summary>
        /// <param name="inner">The handler to measure.</param>
        internal MeasuringHandler(AtSpiRequestHandler inner) => _inner = inner;

        /// <inheritdoc/>
        public string Path => _inner.Path;

        /// <inheritdoc/>
        public bool HandlesChildPaths => _inner.HandlesChildPaths;

        /// <summary>Gets the bytes allocated inside the handler since the last reset.</summary>
        internal long Bytes { get; private set; }

        /// <summary>Gets the number of requests since the last reset.</summary>
        internal int Calls { get; private set; }

        /// <inheritdoc/>
        public ValueTask HandleMethodAsync(MethodContext context)
        {
            var before = GC.GetAllocatedBytesForCurrentThread();
            var result = _inner.HandleMethodAsync(context);
            Bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            Calls++;
            return result;
        }

        /// <summary>Starts counting again from zero.</summary>
        internal void Reset()
        {
            Bytes = 0;
            Calls = 0;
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
