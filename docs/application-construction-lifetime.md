# Application construction and optional startup lifetime

An `Application` inherits its creating dispatcher from `DispatcherObject`, validates that live owner and rejects construction when a current application exists. It does not publish itself from its constructor. `PresentationRuntime.ActivateApplication(app)` publishes the completed instance using compare-and-exchange on its owner dispatcher. A separately constructed candidate cannot replace `Application.Current`; repeated activation of the same instance is idempotent, including resource-notification reentry and a previous notification failure. Current remains the domain's instance after shutdown; there is no production singleton reset API. The [dispatcher ownership guide](application-dispatcher-ownership.md) describes inherited access checks and owner-bound properties.

Current is unavailable during derived construction and after construction until activation. A custom entry point constructs its application, calls `PresentationRuntime.ActivateApplication(app)`, then initializes its compiled markup and starts Run. The generated entry point follows the same order, publishing before `InitializeComponent`. Run also activates a completed application. An optional wrapper that owns factory construction can use the admitted construction token described below.

The public WindowsDesktop reference XML documents one Application per AppDomain and Current as that domain's application object. It does not specify every constructor execution-order detail. After-construction publication is RPF's selected startup contract and does not establish complete WPF Application behavior parity.

A startup wrapper that owns construction captures `PresentationRuntime.BeginApplicationConstruction()` **before** initializing its providers or a host. The returned `ApplicationConstruction` exposes:

```csharp
Application Create(Func<Application> create);
Application? Application { get; }
Exception? CleanupFailure { get; }
```

Admission requires no current application and a live owner dispatcher. `Create` rechecks those conditions and permits one genuine synchronous factory invocation. It accepts only a completed non-null result on that dispatcher, activates it, and captures that exact published instance before returning. If another current application appears, the result is rejected without adoption, including a competing publication that wins the activation compare-and-exchange. An application activated before admission or appearing before Create is rejected without invoking the factory. A foreign-dispatcher result is neither adopted nor closed.

If construction or factory code throws before returning a result, the token remains unowned. It cannot recover an unconstructed application or adopt an application explicitly activated inside a factory that then throws. `Application` returns only the accepted completed result and never discovers ownership through Current. A caller application activated later on the same dispatcher is neither adopted nor closed by the failed token. If activation of an accepted result throws, the token attempts its Shutdown, preserves the first exception instance and stack, and records the first later shutdown error in CleanupFailure. This ownership boundary does not reset Current.

Windows shown after activation register with the current application. Mandatory Shutdown independently closes every registered window, preserving its first exception while attempting later releases. Windows shown during derived construction precede publication and are owned by their dispatcher shutdown registrations. Both Run overloads retain their owner preflights: a foreign call rejects before caller-dispatcher creation, MainWindow mutation or host work.

The token closes registered application windows; it does not dispose providers or stop a dispatcher by itself. The SDK must use only construction.Application for application cleanup and independently clean up its admitted owned providers/dispatcher, preserving the first startup exception. Dispatcher shutdown is gated by successful token admission and the exact initialized dispatcher identity. A rejected admission must not tear down a caller's existing runtime. Provider and platform host ownership remain documented and validated separately.

Derived field initializers can execute before the Application base constructor. Whether failure occurs there or in the derived constructor body, no completed factory result exists to capture. Owner-dispatcher Window shutdown registrations release shown hosts when the SDK shuts down its admitted owned dispatcher, attempting all releases even when an earlier close callback fails. Arbitrary resources allocated by application code outside registered windows/providers remain that code's responsibility.

The construction probe defines seven scenarios, each requiring its own fresh process: `current-in-derived-constructor`, `constructor-show-throw`, `duplicate-owner`, `foreign-factory-publication`, `caller-before-factory`, `failed-before-base-then-caller`, and `factory-throw-after-activation`. The first scenario retains its name while checking Current is unavailable until the completed factory result is activated. The probe uses genuine application constructors and Window.Show with an injected host boundary that allocates and frees real unmanaged memory. Constructor failures leave the token unowned; shown hosts survive until owner-dispatcher cleanup, which must release both hosts despite later cleanup errors. The factory-throw case verifies that explicitly activated but unreturned results remain outside token ownership. Builds and executions are recorded separately by the executor; source staging alone establishes no runtime result.

Install the repository-selected SDK and the .NET 8–11 runtimes before reproducing the probe. From the repository root in Bash, build its real source-project dependencies, then run all seven cases in separate processes for each target. Supply a fresh output directory whose parent exists:

```sh
dotnet build tests/RPF.Application.Construction.Probe/RPF.Application.Construction.Probe.csproj -c Release
probe_output=/absolute/path/to/fresh-application-construction-output
mkdir "$probe_output"
for framework in net8.0 net9.0 net10.0 net11.0; do
  for scenario in current-in-derived-constructor constructor-show-throw duplicate-owner foreign-factory-publication caller-before-factory failed-before-base-then-caller factory-throw-after-activation; do
    dotnet "tests/RPF.Application.Construction.Probe/bin/Release/$framework/RPF.Application.Construction.Probe.dll" "$scenario" \
      > "$probe_output/$framework-$scenario.json" \
      2> "$probe_output/$framework-$scenario.error.json" || exit "$?"
  done
done
```

Each successful invocation reports its actual requirement booleans to standard output; an observed failure returns a nonzero exit code. The process boundary preserves the genuine domain singleton contract. The cases exercise Current visibility, completed-result capture, constructor failure release, same/foreign owner rejection and failed-before-return nonadoption. Do not combine the scenarios in one process or introduce singleton resets to make reruns possible.

The [validation destination](validation/application-construction/README.md), later [Current compatibility validation](validation/application-current-compatibility/README.md) and [dispatcher ancestry validation](validation/application-dispatcher-ancestry/README.md) preserve their historical source and executions unchanged. Their early-publication results do not validate this source revision's selected after-construction contract. New source/build identities, managed probe results and SDK generated-entry-point checks must be recorded separately. Managed probe allocation/release through the injected boundary does not establish physical desktop behavior or Windows/macOS execution, and no full native WPF constructor parity is asserted.

The reusable [Application.Current measurement benchmark](../benchmarks/ApplicationCurrentMeasurements/README.md) separates dispatcher/retention setup, one genuine singleton construction, explicit activation, 1,000 warm reads and 1,000,000 retained reference-checked reads. Identical benchmark bytes can be used with independently frozen old/new runtime bundles. Its raw managed-byte and elapsed observations include the authored loop and storage work, and its singleton/JIT/startup limits remain part of the measurement definition; the linked validation record preserves three actual old/new pairs without claiming a stable speed ranking.
