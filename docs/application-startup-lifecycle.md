# Application Startup lifecycle

`System.Windows.Application.Startup` notifies applications before queued startup resolves or shows default content. Its delegate is `StartupEventHandler`; `protected virtual void OnStartup(StartupEventArgs e)` is the overridable event raiser. This integrates the retained WPF event-accessor and raiser guidance with RPF's managed host lifecycle. The constructor scheduling described below is an RPF adaptation, not literal WPF constructor scheduling at `DispatcherPriority.Send`.

Subscribe on the application's creating dispatcher before hosting it. This headless example reads the real process arguments and shuts down without resolving a startup window:

```csharp
using System;
using System.Windows;

var app = new Application();
app.Startup += (_, e) =>
{
    Console.WriteLine($"Startup arguments: {e.Args.Length}");
    app.Shutdown(7);
};
int exitCode = app.Run();
```

Normal queued startup supplies one non-null `StartupEventArgs` instance. `Args` lazily reads `Environment.GetCommandLineArgs()`, excludes the executable name and caches the resulting array on that instance. Repeated reads return that same array; these are actual process arguments, not a synthesized host argument list.

## Queued startup and default content

The constructor reserves one legacy `Dispatcher.BeginInvoke` operation at `DispatcherPriority.Inactive`. Host admission installs the dispatcher synchronization context, publishes/activates the application and completes activation notifications, then promotes that same operation to `Send`. Promotion retains its constructor queue sequence and FIFO ordering among equal-priority operations. Existing single-host admission prevents a second host from promoting startup again. The dispatcher operation executes at most once, including when its callback throws and dispatcher exception handling handles that failure; later frames do not retry it.

In ordinary external hosting, `StartExternalApplication` does not pump the dispatcher: startup awaits the first `ApplicationSession.Pump`. Blocking `Run` processes startup in its dispatcher loop. The reserved inactive operation is ordinarily ineligible during derived construction and before hosting. These timing statements assume dispatcher hooks leave the reserved operation under the host's control. An `OperationPosted` hook can change its priority and explicitly pump during the base constructor, executing startup before derived initialization or activation. An `OperationPriorityChanged` hook can explicitly pump during host promotion, executing startup inside the start call. Hooks can also abort the operation; promoting a completed or aborted operation supplies no recovery or replay. There is no unconditional guarantee that startup cannot run early under such hook intervention.

The callback first checks shutdown, creates the event arguments and calls virtual `OnStartup`. It then performs default startup work when the arguments' internal `PerformDefaultAction` flag permits it. That flag is an implementation detail, not a public consumer cancellation API. An override that omits `base.OnStartup(e)` suppresses subscribers only: default content resolution and showing still follow when the override returns normally.

Default work uses the explicitly supplied `Run(window)` window, otherwise the then-current `MainWindow`, otherwise a factory registered for the then-current `StartupUri`. A handler can change those application properties before resolution. A handler calling `Shutdown` prevents both factory resolution and showing; shutdown inside a factory also prevents showing. No window or URI is required for headless hosting. Registered URIs retain exact `OriginalString` matching and compiled-page factories; this does not implement general WPF URI loading.

## Overrides, ownership and failures

Event add/remove and the base `OnStartup` verify dispatcher ownership. The base raiser captures the current typed delegate and invokes it with the application as sender and the original argument. A derived caller may pass null; the base neither validates nor replaces it. Direct protected raising only notifies subscribers: it does not admit a host, execute queued default work or consume the reserved operation. Normal multicast semantics apply, including duplicate subscriptions and a throwing handler stopping later subscribers.

Startup exceptions use the existing legacy dispatcher callback exception routing. A handled exception does not resume the failed callback's default work. An unhandled startup, factory or `Show` failure reaches the existing host failure path, which preserves the first failure while attempting shutdown and dispatcher cleanup. Under ordinary external hosting it surfaces from `Pump`; explicit pumping in hooks can surface failures during construction or start. Context restoration and cleanup retain the host's existing rules; see the [host admission guide](application-host-admission.md) and [exit lifecycle](application-exit-lifecycle.md).

## Verification scope

The [focused fixture](../validation/ApplicationStartupLifecycleParityV1692/README.md) passed 99 cases (79 retained host regressions and 20 startup cases), with no skips, on actual .NET 10.0.13. The selected whole-method scope achieved 45/45 executable lines and 28/28 branches (100%; mandatory 98% gate). Official-reference metadata for the Startup event, its accessors and OnStartup, including enclosing Application type attributes, matched raw and semantic representations and rejected 145 scalar-leaf mutations. Both official-reference caller processes passed with empty arguments and with `alpha "two words" --flag`. The [acceptance dossier](validation/application-startup-2026-10-17/README.md) records strict-build history, physical actor/source verification and evidence boundaries. Managed presentation-host seams do not establish native-window behavior or full WPF `Application` lifecycle parity.
