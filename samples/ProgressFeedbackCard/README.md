# Reusable progress feedback view

`ProgressFeedbackView` is a reusable `UserControl` with continuous and determinate progress tracks. Host it in an application's `Window.Content` or a layout panel. The two buttons switch the first control between indeterminate feedback and a fixed demonstration value; they do not represent an asynchronous task or measured completion.

## Build with the portable SDK

This sample is a library, so building it compiles the control but does not open a window. Configure an actual `ReactiveUI.RPF.Sdk` package version and package feed first. For a local repository package set, use the version recorded in that set; the validated overlay package set used `0.1.0-preview.0.131`. Add the package directory as a source in `NuGet.Config`, keep nuget.org available for dependencies, and resolve that exact SDK version through a versioned `Project Sdk` declaration. Do not use a placeholder version as a real package version.

Then build the library with C#/.NET:

```sh
dotnet build samples/ProgressFeedbackCard/ProgressFeedbackCard.csproj -c Release -p:RPFBackend=Portable
```

To see the view, run the showcase [Operations Dashboard](../OperationsDashboard/README.md) and choose **Progress feedback**. This library has no application entry point of its own.

## Behavior and validation

With the default track, a loaded, visible indeterminate control advances its bounded segment as eligible owner-dispatcher timer ticks are delivered. `Minimum`, `Maximum` and `Value` retain the range state; indeterminate feedback does not report completion. Hiding or unloading the control, switching to determinate mode, applying a custom template or shutting down the dispatcher stops default-track feedback. A custom template owns its presentation.

A Hidden or Collapsed visual ancestor pauses default feedback at the next eligible delivered tick, before the segment advances or invalidates. Showing or reparenting the subtree resumes through a genuine eligible render. `Visibility` affects eligibility; `Opacity=0` does not stop an otherwise eligible timer. This is not a synchronous inherited-visibility event or an elapsed-time/FPS guarantee.

The guarded ProgressBar overlay built against base commit `f56d8fde0d0da3fabbb4abe34611aa9792bc39f8` was validated with a locally built `0.1.0-preview.0.131` package set. Its generated Linux SDK host received two XTest clicks, each held for about 200 ms, and completed clean shutdown. Three controlled 560×340 phase captures passed six continuous/determinate pixel checks using the package's renderer. Separate direct-project horizontal and vertical native-host probes recorded 14 no-input phase observations each with stable source/runtime snapshots; they used the base commit's native library through explicit `LD_LIBRARY_PATH`, not the SDK package copy. These are Linux/Xvfb scoped checks, not physical-input coverage, Windows/macOS execution, WPF parity, theme or automation compatibility, FPS, or general native compatibility.

See the [ProgressBar guide](../../docs/progressbar.md) and [validation record](../../docs/validation/progressbar/README.md) for the supported contract, measured pixel widths, compatibility gaps and preserved native-window failures.
