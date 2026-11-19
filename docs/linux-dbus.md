# Linux D-Bus

`RPF.Linux.DBus` provides an optional managed transport for Linux session, system and explicit-address D-Bus connections. It uses the MIT-licensed `Tmds.DBus.Protocol` library. It supplies the transport needed for later desktop integrations such as AT-SPI2; it does not publish an accessibility object tree by itself. The separate [`RPF.Linux.AtSpi`](linux-atspi.md) package builds on it to serve the automation tree to screen readers.

## Select the package

With the matching `RPF.Sdk` and package feed configured, add:

```xml
<PropertyGroup>
  <RPFBackend>Portable</RPFBackend>
  <RPFEnableLinuxDbus>true</RPFEnableLinuxDbus>
</PropertyGroup>
```

The option defaults off. It works in applications and libraries, with or without WPF. It selects the matching `RPF.Linux.DBus` package version under both ordinary and central package management. Selection is independent of the build host and deployment RID, so a Windows or macOS host can publish for `linux-x64` or `linux-arm64`, and Linux applications can build without specifying a RID. The API checks Linux at runtime; opting in neither opens a bus nor loads a native window host. Explicit `WindowsWpf` backend selection with this option fails with `RPF0007`.

A standalone .NET application can reference `RPF.Linux.DBus` directly at the exact version supplied by its RPF release artifact or local feed. RPF preview packages require a matching feed; the SDK is an MSBuild SDK rather than an ordinary runtime PackageReference.

## Open an owned connection

```csharp
using RPF.Linux.DBus;

using var bus = await DBusConnection.ConnectSessionAsync(cancellationToken);
var names = await bus.ListNamesAsync(cancellationToken);
var busId = await bus.GetIdAsync(cancellationToken);
bool daemonPresent = await bus.NameHasOwnerAsync(
    "org.freedesktop.DBus", cancellationToken);
```

`ConnectSessionAsync` reads `DBUS_SESSION_BUS_ADDRESS` on each call. An absent or blank value produces an explicit error; it does not launch a daemon or search X11 for a session address. Use `ConnectSystemAsync` for the system bus or `ConnectAsync(address, cancellationToken)` for an explicit address. A missing daemon, connection failure or policy rejection is reported to the caller. System-bus access does not grant extra privileges. Dispose the owned connection when its lifetime ends; do not dispose a borrowed raw connection independently.

`ProtocolConnection` exposes the underlying `Tmds.DBus.Protocol.DBusConnection` for real method messages, custom services and signals beyond the convenience methods. The caller supplies each service's protocol and lifecycle. No framework-wide connection or service cache is installed.

Connection-factory cancellation closes an incomplete connection. Method cancellation cancels the caller's wait; a message already sent may still complete remotely, and the connection remains usable. It does not cancel a remote service operation.

## Signals and UI lifetime

`WatchNameOwnerChangedAsync` returns a disposable subscription and accepts an explicit `SynchronizationContext`. Its cancellation token controls registration and the resulting subscription's lifetime. Inspect each notification's value/completion state, retain the subscription while interested, and dispose it before releasing the connection or its owning view. Handlers must not throw. Disposal prevents later delivery through the subscription, while a callback already in flight may finish. A UI callback can use the UI synchronization context explicitly; connecting to D-Bus alone does not attach callbacks to the WPF dispatcher. Avoid synchronous waits in UI event handlers and observe asynchronous failures.

The [showcase](../samples/OperationsDashboard/README.md) exercises the actual API against a session, system or explicit-address bus. The [LinuxDbusProbe validation consumer](../validation/LinuxDbusProbe/README.md) retains a command-line check. `dbus-run-session` starts a private daemon for repeatable session-bus checks without changing the user's session or system daemon.
