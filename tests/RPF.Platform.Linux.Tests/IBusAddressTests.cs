// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace RPF.Platform.Linux.Tests;

/// <summary>Checks how the IBus client finds the daemon and when the windows use it.</summary>
public sealed class IBusAddressTests
{
    /// <summary>The machine id of the checks.</summary>
    private const string MachineId = "0123456789abcdef0123456789abcdef";

    /// <summary>The address of the checks.</summary>
    private const string Address = "unix:path=/tmp/ibus-test,guid=42";

    /// <summary>The home folder of the checks.</summary>
    private const string Home = "/home/u";

    /// <summary>The variable that names the X11 display.</summary>
    private const string DisplayVariable = "DISPLAY";

    /// <summary>The variable that selects the input method module of GTK.</summary>
    private const string GtkVariable = "GTK_IM_MODULE";

    /// <summary>IBUS_ADDRESS wins over the address file.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AddressVariableWins()
    {
        var found = IBusAddress.Find(static name => name == "IBUS_ADDRESS" ? "unix:path=/run/ibus" : null, static _ => throw new InvalidOperationException("The file is not read."));
        await Assert.That(found).IsEqualTo("unix:path=/run/ibus");
    }

    /// <summary>The address file is named after the machine id and the Wayland display, and its address line is read.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AddressFileOfAWaylandDisplay()
    {
        var environment = Environment(("XDG_CONFIG_HOME", Path.Join(Home, ".config")), ("WAYLAND_DISPLAY", "wayland-1"), (DisplayVariable, ":0"));
        var path = AddressFile("unix-wayland-1");
        var found = IBusAddress.Find(environment, file => file switch
        {
            "/etc/machine-id" => $"{MachineId}\n",
            _ when file == path => $"# comment\nIBUS_ADDRESS={Address}\nIBUS_DAEMON_PID=12\n",
            _ => null,
        });
        await Assert.That(found).IsEqualTo(Address);
    }

    /// <summary>An X11 display names the file with its host and display number, and HOME stands in for XDG_CONFIG_HOME.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task AddressFileOfAnX11Display()
    {
        var readMachine = static (string file) => file == "/var/lib/dbus/machine-id" ? MachineId : null;
        await Assert.That(IBusAddress.FilePath(Environment(("HOME", Home), (DisplayVariable, ":1.0")), readMachine)).IsEqualTo(AddressFile("unix-1"));
        await Assert.That(IBusAddress.FilePath(Environment(("HOME", Home), (DisplayVariable, "remote:2")), readMachine)).IsEqualTo(AddressFile("remote-2"));
        await Assert.That(IBusAddress.FilePath(Environment(("HOME", Home)), readMachine)).IsEqualTo(AddressFile("unix-0"));
        await Assert.That(IBusAddress.FilePath(Environment(("IBUS_ADDRESS_FILE", "/tmp/a")), readMachine)).IsEqualTo("/tmp/a");
        await Assert.That(IBusAddress.FilePath(Environment(("HOME", Home)), static _ => null)).IsNull();
        await Assert.That(IBusAddress.Parse("IBUS_DAEMON_PID=1\n")).IsNull();
    }

    /// <summary>RPF_IM_MODULE decides; otherwise GTK_IM_MODULE=ibus selects IBus, and IBus stands in when the compositor has no input method.</summary>
    /// <returns>The asynchronous test.</returns>
    [Test]
    public async Task ChoiceFollowsTheEnvironmentAndTheCompositor()
    {
        static bool Unexpected() => throw new InvalidOperationException("The compositor is not asked.");
        await Assert.That(LinuxInputMethodChoice.UsesIBus(Environment(("RPF_IM_MODULE", "ibus")), Unexpected)).IsTrue();
        await Assert.That(LinuxInputMethodChoice.UsesIBus(Environment(("RPF_IM_MODULE", "wayland"), (GtkVariable, "ibus")), Unexpected)).IsFalse();
        await Assert.That(LinuxInputMethodChoice.UsesIBus(Environment((GtkVariable, "ibus")), Unexpected)).IsTrue();
        await Assert.That(LinuxInputMethodChoice.UsesIBus(Environment(), static () => true)).IsFalse();
        await Assert.That(LinuxInputMethodChoice.UsesIBus(Environment((GtkVariable, "fcitx")), static () => false)).IsTrue();
    }

    /// <summary>Gets the path of an address file with the separators of the host.</summary>
    /// <param name="display">The display part of the file name.</param>
    /// <returns>The path.</returns>
    private static string AddressFile(string display) => Path.Join(Path.Join(Home, ".config"), "ibus", "bus", $"{MachineId}-{display}");

    /// <summary>Creates an environment.</summary>
    /// <param name="variables">The variables.</param>
    /// <returns>A function that reads them.</returns>
    private static Func<string, string?> Environment(params (string Name, string Value)[] variables) => name =>
    {
        for (var index = 0; index < variables.Length; index++)
        {
            if (variables[index].Name == name)
            {
                return variables[index].Value;
            }
        }

        return null;
    };
}
