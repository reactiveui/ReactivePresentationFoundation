# RPF.Linux.DBus

This package connects to D-Bus, the message system that Linux programs use to talk to each other. It is built on Tmds.DBus.Protocol.

## When you need it

Set `RPFBackend` to `Portable` and `RPFEnableLinuxDbus` to `true`, and `ReactiveUI.RPF.Sdk` adds it. A Linux service without a UI can add the package by hand.

## List the names on the session bus

```csharp
using RPF.Linux.DBus;

using var bus = await DBusConnection.ConnectSessionAsync();
string[] names = await bus.ListNamesAsync();
bool present = await bus.NameHasOwnerAsync("org.freedesktop.DBus");
```

`ConnectSystemAsync` connects to the system bus. `ConnectAsync` takes an address. `ProtocolConnection` gives the underlying Tmds connection for other calls.

## Limits

- Linux only.
- `ConnectSessionAsync` fails when `DBUS_SESSION_BUS_ADDRESS` is not set.
- It does not reconnect by itself.
- Canceling a call stops the wait. The other program may still finish the work.
- Handlers do not run on the UI thread. Use the `Dispatcher` before you touch a control.

## Documentation

- [Linux](https://github.com/reactiveui/ReactivePresentationFoundation/blob/main/docs/platform/linux.md)

## License

MIT license. External libraries keep their own licenses.
Tmds.DBus.Protocol is MIT licensed.
