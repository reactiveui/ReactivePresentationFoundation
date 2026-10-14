# Application construction and optional startup lifetime

An `Application` publishes its genuine instance from its base constructor before the derived constructor body runs. Publication uses compare-and-exchange: another constructor on the same or another dispatcher cannot replace `Application.Current`. The owner dispatcher must be live. `PresentationRuntime.ActivateApplication` verifies the actual current instance and its owner; repeated activation of that instance remains supported. Current remains the domain's instance after shutdown; there is no production singleton reset API.

This early availability is deliberate: the base fields and property initializers are ready when Current is published, while derived members and the derived constructor body may still be initializing. Observing Current during construction therefore does not establish that derived initialization or `InitializeComponent` has completed. A custom entry point can construct its application, call `PresentationRuntime.ActivateApplication(app)` to verify that same instance and owner, then initialize its compiled markup and start Run. An optional wrapper that owns factory construction can use the admitted construction token described below.

The public WindowsDesktop reference XML documents one Application per AppDomain and Current as that domain's application object. It does not specify every constructor execution-order detail. Base-constructor publication here is an independently implemented startup lifetime choice, covered by genuine derived-constructor observations; this is not a claim of complete WPF Application behavior parity.

A startup wrapper that owns construction captures `PresentationRuntime.BeginApplicationConstruction()` **before** initializing its providers or a host. The returned `ApplicationConstruction` exposes:

```csharp
Application Create(Func<Application> create);
Application? Application { get; }
Exception? CleanupFailure { get; }
```

Admission requires no current application and a live owner dispatcher. `Create` rechecks those conditions and permits one genuine synchronous factory invocation. Its result must be the actual newly published application on that same dispatcher. If construction/factory code throws, the token calls Shutdown on only that owned application, preserves the original thrown instance and stack, and retains the first later shutdown error as CleanupFailure. An application existing before admission or appearing before Create is rejected without invoking the factory. A foreign-dispatcher application appearing during the factory is neither adopted nor closed.

The token records the exact owned application only while that synchronous factory attempt is active. After the attempt returns or throws, `Application` returns only the captured instance. If construction fails before base publication, the completed token remains unowned: a caller application constructed later on the same dispatcher is neither adopted nor closed by token cleanup. This ownership boundary does not reset Current or permit another application after one has been published.

Windows shown in a derived constructor body register with the already published application. Mandatory Shutdown uses the existing independent cleanup of every registered window, preserving its first exception while attempting later releases. Both Run overloads retain their published owner preflights: a foreign call rejects before caller-dispatcher creation, MainWindow mutation or host work.

The token closes registered application windows; it does not dispose providers or stop a dispatcher by itself. The SDK must use only construction.Application for application cleanup and independently clean up its admitted owned providers/dispatcher, preserving the first startup exception. Dispatcher shutdown is gated by successful token admission and the exact initialized dispatcher identity. A rejected admission must not tear down a caller's existing runtime. Provider and platform host ownership remain documented and validated separately.

Derived field initializers can execute before the Application base constructor. If one shows a window then throws before base publication, there is no token-owned Application to recover. The separately implemented owner-dispatcher Window shutdown registration can release such shown hosts when the SDK finally shuts down its owned dispatcher; that composed case needs the SDK's genuine generated constructor probe. Arbitrary resources allocated by application code outside registered windows/providers remain that code's responsibility.

The construction probe defines six scenarios, each requiring its own fresh process: `current-in-derived-constructor`, `constructor-show-throw`, `duplicate-owner`, `foreign-factory-publication`, `caller-before-factory`, and `failed-before-base-then-caller`. It uses genuine application constructors and Window.Show with an injected host boundary that allocates and frees real unmanaged memory. The pre-base failure case verifies that a later caller's actual host stays open until caller cleanup; the after-base failure case verifies exact token-owned identity and release of both constructor-shown hosts despite later cleanup errors. These observations cover managed ownership and mandatory release, not physical desktop/GPU behavior. Builds and executions are recorded separately by the executor; source staging alone establishes no runtime result.

Install the repository-selected SDK and the .NET 8–11 runtimes before reproducing the probe. From the repository root in Bash, build its real source-project dependencies, then run all six cases in separate processes for each target. Supply a fresh output directory whose parent exists:

```sh
dotnet build tests/RPF.Application.Construction.Probe/RPF.Application.Construction.Probe.csproj -c Release
probe_output=/absolute/path/to/fresh-application-construction-output
mkdir "$probe_output"
for framework in net8.0 net9.0 net10.0 net11.0; do
  for scenario in current-in-derived-constructor constructor-show-throw duplicate-owner foreign-factory-publication caller-before-factory failed-before-base-then-caller; do
    dotnet "tests/RPF.Application.Construction.Probe/bin/Release/$framework/RPF.Application.Construction.Probe.dll" "$scenario" \
      > "$probe_output/$framework-$scenario.json" \
      2> "$probe_output/$framework-$scenario.error.json" || exit "$?"
  done
done
```

Each successful invocation reports its actual requirement booleans to standard output; an observed failure returns a nonzero exit code. The process boundary preserves the genuine domain singleton contract. The cases exercise independent Current visibility, constructor failure release, same/foreign owner rejection, foreign factory publication, caller-before-factory rejection, and failure-before-base followed by a later caller. In that last case, the completed construction interval stays unowned and never adopts or closes the later application. Do not combine the scenarios in one process or introduce singleton resets to make reruns possible.

The [validation destination](validation/application-construction/README.md) keeps source/build identities, managed probe results, SDK generated-entry-point checks and any allocation observations separately attributed. The linked validation record reports the actual Linux execution results and preserves unsuccessful intermediate attempts. Managed probe allocation/release through the injected boundary does not establish physical desktop behavior or Windows/macOS execution, and no full native WPF constructor parity is asserted.

The reusable [Application.Current measurement sample](../samples/ApplicationCurrentMeasurements/README.md) separates dispatcher/retention setup, one genuine singleton construction, explicit activation, 1,000 warm reads and 1,000,000 retained reference-checked reads. Identical benchmark bytes can be used with independently frozen old/new runtime bundles. Its raw managed-byte and elapsed observations include the authored loop and storage work, and its singleton/JIT/startup limits remain part of the measurement definition; the linked validation record preserves three actual old/new pairs without claiming a stable speed ranking.
