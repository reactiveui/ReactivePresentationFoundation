# Linux D-Bus transport validation

The optional `RPF.Linux.DBus` package uses Tmds.DBus.Protocol 0.95.1 (MIT) for the wire protocol. It opens an explicitly owned Linux session, system or arbitrary-address connection, provides three daemon queries and name-owner signals, and exposes its borrowed `ProtocolConnection` for other calls and service export. Loading the assembly does not open a bus. This is transport support, not an AT-SPI2 tree or completed accessibility implementation.

The source baseline is published `20f768d05d2fa47a8aedf68c5510c0e435a82cbd`. The normal product targets .NET 8, 9, 10 and 11. The local validation package is `0.1.0-dbus.1`; its net10 assembly SHA-256 is `85f6a9704f9a52157afba1ff90c5612ccd78b815cfa9787453271e6fb51490f2`. The package was built with the ordinary repository analyzers and documentation checks enabled. Version override affects this local test package only.

Four permanent tests run against private owned daemons on each installed runtime: typed daemon replies, canceled wait preserving the transport, idempotent disposal rejecting typed/raw access, and pre-canceled establishment. Other operating systems explicitly skip these Linux transport tests. The daemon helper uses a unique owned socket path, finite startup/retirement waits and deletes its socket after killing only its own subprocess. All four runtime runs have four Passed outcomes, no skipped/failed outcomes and numeric exit 0; `records/full-xml.json` records the complete XML/counter check.

The independent [functional probes](../linux-dbus-functional/README.md) exercise actual private-bus service export with Unicode replies and named errors, explicit owner-context posting, signal payloads/removal/cancellation, fresh session/system environment overrides, establishment cancellation during stalled authentication, disposal and daemon loss. The final packaged assembly passes eight cases and 37 assertions. The [SDK proof](../linux-dbus-sdk/README.md) selects the package through `RPFEnableLinuxDbus=true`, builds ridless/Linux-RID/central-version consumers and runs the same sample in five fresh private-bus processes. Performance and lifetime results are recorded separately in [the independent transport measurements](../linux-dbus-performance/README.md).

Connection-establishment cancellation releases the still-owned transport before handoff. Method/disconnect cancellation stops waiting and observes eventual faults; it does not cancel the remote operation or unrelated calls. A signal token controls registration and subscription lifetime. Callback context is explicit (null means protocol dispatch), handlers must not throw, and already running callbacks can finish after removal. Raw service handlers must explicitly marshal GUI operations to their owner. No automatic reconnect, global connection cache or real user/system-bus mutation was used in validation.

Initial normal attempts retained obsolete/redundant enum and analyzer diagnostics. The final source removes the redundant flag (both upstream enum names have value 1), uses Lock on .NET 9+ and object on .NET 8, and documents narrow optional-default/late-fault cleanup suppressions. Test retries corrected assertion nullability, member ordering, asynchronous cancellation and owned socket cleanup; one edit attempt had a retained interpolation syntax failure. These are preserved as historical setup/compiler failures, not successful runs. No transport logic was changed after the final package was handed to the independent probes.

Reproduce from the repository with an installed Linux `dbus-daemon`:

```sh
dotnet build src/RPF.Linux.DBus/RPF.Linux.DBus.csproj -c Release -p:UseSharedCompilation=false
dotnet build tests/RPF.Linux.DBus.Tests/RPF.Linux.DBus.Tests.csproj -c Release -p:UseSharedCompilation=false
dotnet tests/RPF.Linux.DBus.Tests/bin/Release/net10.0/RPF.Linux.DBus.Tests.dll --report-trx
```

See [the usage guide](../../linux-dbus.md) for the SDK opt-in and connection/signal ownership policies. The .NET 11 result uses the installed RC runtime; no native Windows/macOS or screen-reader result is claimed.
