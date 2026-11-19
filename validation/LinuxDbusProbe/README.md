# Linux D-Bus probe

A validation console consumer of the optional `RPF.Linux.DBus` transport selected by `RPF.Sdk`. It lists names on the session bus; `--system` selects the system bus, and `--address ADDRESS` connects to an explicit bus. The interactive [showcase workspace](../../samples/OperationsDashboard/README.md) exposes the same queries.

Acquire a matching RPF package set and configure the SDK/feed as described in the repository getting-started guide. From the repository root, run:

```sh
dotnet run --project validation/LinuxDbusProbe
```

For an isolated bus without a desktop session:

```sh
dbus-run-session -- dotnet run --project validation/LinuxDbusProbe
```

No desktop, native rendering, browser or system-bus privileges are needed for the isolated session test. The supplied address may name a privileged bus; its normal authentication and policy still apply. The probe opens one owned connection and disposes it before exit. Bus operations have a ten-second cancellation budget.

On 2026-11-19 the relocated consumer built with zero warnings and errors and passed all three modes on Fedora 45 using one private daemon, with the system-bus address overridden to that daemon. This does not verify a real system bus or Windows execution.

See [Linux D-Bus guidance](../../docs/linux-dbus.md) for package selection, raw protocol access, signal lifetime and the accessibility scope.
