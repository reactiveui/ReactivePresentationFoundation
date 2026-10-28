# RPF Linux D-Bus

Optional, managed Linux D-Bus transport for RPF applications. Uses **Tmds.DBus.Protocol 0.95.2 (MIT)** for authentication, framing, encoding, matching and service export; RPF does not implement a wire protocol.

```csharp
using RPF.Linux.DBus;

using var bus = await DBusConnection.ConnectSessionAsync();
string id = await bus.GetIdAsync();
string[] names = await bus.ListNamesAsync();
bool present = await bus.NameHasOwnerAsync("org.freedesktop.DBus");
```

`ConnectSessionAsync` reads `DBUS_SESSION_BUS_ADDRESS` each time and fails explicitly when unset. `ConnectSystemAsync` reads `DBUS_SYSTEM_BUS_ADDRESS` each time or uses `/run/dbus/system_bus_socket`. `ConnectAsync(address)` also permits dedicated application/accessibility buses. No global connection/address cache, auto-launch or auto-reconnect is used. Connections are explicitly owned and disposed; no bus is opened by package import. A connection failure or D-Bus error propagates from the mature library.

`ProtocolConnection` exposes the actual explicit Tmds connection for arbitrary methods, signals and exported services. Its lifetime belongs to the wrapper. Raw service handlers do not automatically marshal to an RPF Dispatcher; applications must post GUI reads/actions to their actual owner. D-Bus support does not by itself implement an AT-SPI2 accessible tree or screen-reader integration.

All internal awaits avoid synchronization-context capture. `WatchNameOwnerChangedAsync` accepts an explicit `SynchronizationContext`; null means protocol dispatch, not the current GUI context. The handler receives Tmds `Notification<DBusNameOwnerChange>` values or connection-completion notifications and must not throw (the library may disconnect). Dispose or cancel the returned subscription to detach it. Its cancellation token also controls the subscription's lifetime; already in-flight callbacks may finish. A registration canceled before its token arrives suppresses further callback starts and releases that token when registration completes or the connection closes.

Connection-establishment cancellation closes the newly owned transport before ownership is returned. Cancellation of a method/disconnect **wait** leaves the connection and other calls open; D-Bus has no per-call cancellation protocol, so a remote operation may still finish. Eventual failures of abandoned waits are observed. No synchronous waits on a GUI context are required.

The package targets the RPF .NET 8â€“11 runtime matrix and opens transports only on Linux. Test with isolated `dbus-run-session` or a private daemon; this component does not change WPF public namespaces or platform rendering. Desktop bus policies and remote service permissions still apply.
