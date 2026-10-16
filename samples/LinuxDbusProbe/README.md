# Linux D-Bus probe

A console consumer of the optional `RPF.Linux.DBus` transport selected by `RPF.Sdk`. It lists names on the session bus; `--system` selects the system bus, and `--address ADDRESS` connects to an explicit bus.

Acquire a matching RPF package set and configure the SDK/feed as described in the repository getting-started guide. From the repository root, run:

```sh
dotnet run --project samples/LinuxDbusProbe
```

For an isolated bus without a desktop session:

```sh
dbus-run-session -- dotnet run --project samples/LinuxDbusProbe
```

No desktop, native rendering, browser or system-bus privileges are needed for the isolated session test. The supplied address may name a privileged bus; its normal authentication and policy still apply. The sample opens one owned connection and disposes it before exit. Bus operations have a ten-second cancellation budget.

See [Linux D-Bus guidance](../../docs/linux-dbus.md) for package selection, raw protocol access, signal lifetime and the accessibility scope.
