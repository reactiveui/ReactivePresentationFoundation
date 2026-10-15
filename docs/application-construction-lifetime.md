# Application construction and optional startup lifetime

`Application` publishes its real singleton during the base constructor, before the derived constructor body. `Application.Current` returns null before any application is constructed and returns that actual instance during derived construction. Its CLR getter remains `public static Application Current { get; }`, matching the WPF reference declaration; the nonnullable declaration does not make the absence value non-null. Static reads use `Volatile.Read` and require no dispatcher access. Code reading Current during construction must account for derived members that have not been initialized.

Base construction validates the actual live owner dispatcher, then uses compare-and-exchange to admit exactly one instance across competing threads. Duplicate construction fails before the derived body. Base publication updates the resource generation without invoking resource callbacks. `PresentationRuntime.ActivateApplication(app)` verifies the same singleton and actual owner dispatcher, and notifies resource consumers once. Its reentry fence is set before callbacks, including when a callback throws. A custom entry point should activate its completed application before initializing markup; the generated SDK entry point and Run do this. Activation cannot replace Current or transfer dispatcher ownership.

The public [WPF constructor documentation](https://learn.microsoft.com/dotnet/api/system.windows.application.-ctor) requires one Application per AppDomain. The public [application management overview](https://learn.microsoft.com/dotnet/desktop/wpf/app-development/application-management-overview#getting-the-current-application) describes Current as observable during initialization and warns that application state can be inconsistent during that period. The separate [validation record](validation/application-current-compatibility/README.md) preserves the upstream documentation, reference declarations and original/candidate behavior. No WPF implementation bodies were read or copied.

A startup wrapper that owns construction captures `PresentationRuntime.BeginApplicationConstruction()` **before** initializing its providers or a host. The returned `ApplicationConstruction` exposes:

```csharp
Application Create(Func<Application> create);
Application? Application { get; }
Exception? CleanupFailure { get; }
```

Admission requires an empty application domain and a live owner dispatcher. Create rechecks admission, rejects owner-thread factory reentry even before any base constructor runs, and permits one synchronous invocation. Only a successful Application base constructor running inside that exact factory on its admitted dispatcher captures ownership. The factory must return that same instance. A preexisting caller, a later caller after a pre-base failure, a null result or a foreign-dispatcher result cannot be adopted by consulting Current. Foreign scope access rejects before invoking the factory. A competing constructor on another thread can win publication, but its application is neither captured nor closed by this scope.

If the derived constructor, subsequent factory code or activation throws after successful base construction, the token attempts Shutdown on its exact constructed application. It preserves the original exception instance and stack, and retains the first later shutdown error separately in CleanupFailure. The Application property can therefore expose a base-constructed object whose derived constructor failed; callers must use it for cleanup, not assume successful derived initialization. A failed attempt remains single-use. No production singleton reset API exists.

A direct `new DerivedApplication()` outside the construction scope has a different CLR boundary: the base constructor cannot catch a later exception thrown by a derived body. Its singleton remains recoverable through Current for explicit owner cleanup. Field initializers can instead fail before the Application base constructor runs; in that case no application was published or captured. Windows shown by such initializers retain their independent owner-dispatcher shutdown registrations. Arbitrary application allocations outside registered windows/providers remain the application's responsibility.

Windows shown during a derived constructor now register with its base-published application. Mandatory Shutdown independently closes every registered window, attempts every release and preserves its first cleanup exception. The token closes its application windows; it does not retire providers or stop the dispatcher by itself. The SDK independently cleans its admitted providers and exact owner dispatcher while preserving the first startup error. A rejected admission must not tear down a caller's existing runtime. Both Run overloads preserve their foreign-thread preflights before touching caller state.

Shutdown retains the existing RPF Current reference and singleton reservation. The separate [Application dispatcher ownership feature](application-dispatcher-ownership.md) implements genuine DispatcherObject ancestry and inherited owner access. Constructor availability does not establish WPF shutdown visibility or event timing, all resources' thread-safety, startup/exit events or full Application parity. Do not infer those from constructor availability or reference-signature checks.

Build and run the twelve genuine probe scenarios in fresh processes. The current compatibility validation covers .NET 10 on Linux x64; other runtime execution requires its own evidence:

```sh
dotnet build tests/RPF.Application.Construction.Probe/RPF.Application.Construction.Probe.csproj -c Release -p:TargetFramework=net10.0 -p:TargetFrameworks=net10.0 -maxcpucount:1 -p:UseSharedCompilation=false -nr:false
for scenario in current-in-derived-constructor constructor-show-throw duplicate-owner foreign-factory-publication caller-before-factory failed-before-base-then-caller factory-throw-after-activation simultaneous-first-constructors nested-before-base direct-constructor-show-throw foreign-token-access null-factory-result; do
  dotnet tests/RPF.Application.Construction.Probe/bin/Release/net10.0/RPF.Application.Construction.Probe.dll "$scenario" || exit "$?"
done
```

Each process reports actual requirement booleans and exits nonzero on failure. The host boundary allocates genuine unmanaged memory and releases it through SafeHandle; deterministic host-disposal and actual native-release counts remain separate. The process boundary preserves the genuine singleton contract. Independent Presentation tests restore static state between test domains; no operation resets Current to manufacture constructor/failure behavior.

The older [construction validation](validation/application-construction/README.md) and [Application.Current measurement sample](../samples/ApplicationCurrentMeasurements/README.md) preserve their original source and runtime identities. Their historical builds, tests and timings do not validate this revision, and no new performance claim is made. The new generated SDK fixture executes the actual generated entry point, constructor, activation and markup with an injected managed window host; it does not claim native GUI or physical desktop behavior.
