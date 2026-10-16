using RPF.Linux.DBus;

if (!OperatingSystem.IsLinux())
{
    Console.Error.WriteLine("This sample uses a Linux D-Bus daemon.");
    return 1;
}

const int TimeoutSeconds = 10;
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(TimeoutSeconds));
using var bus = args switch
{
    [] => await DBusConnection.ConnectSessionAsync(timeout.Token),
    ["--system"] => await DBusConnection.ConnectSystemAsync(timeout.Token),
    ["--address", var address] => await DBusConnection.ConnectAsync(address, timeout.Token),
    _ => throw new ArgumentException("Use no arguments, --system, or --address ADDRESS."),
};

var id = await bus.GetIdAsync(timeout.Token);
var names = await bus.ListNamesAsync(timeout.Token);
var daemonHasOwner = await bus.NameHasOwnerAsync("org.freedesktop.DBus", timeout.Token);
Console.WriteLine($"Bus ID: {id}");
Console.WriteLine($"Connection name: {bus.ProtocolConnection.UniqueName}");
Console.WriteLine($"Daemon has owner: {daemonHasOwner}");
foreach (var name in names.Order(StringComparer.Ordinal))
{
    Console.WriteLine(name);
}

return 0;
