# Binding source-update delay

`tests/RPF.Presentation.Tests/BindingDelayParityTests.cs` is compiled into both the RPF test suite and the genuine Windows WPF oracle in `Native/Native.csproj`. The oracle uses the installed Windows Desktop runtime and verifies its assembly location. RPF runs with an explicitly advanced dispatcher clock; native WPF runs real dispatcher timers on dedicated STA threads.

The shared tests check coalescing consecutive edits, explicit source updates, default TextBox and LostFocus timing, clearing pending expressions, and parent versus child MultiBinding delays. A separate shared reproducer verifies WPF's explicitly configured child PropertyChanged behavior: the child converts and writes during proposal preparation, then converts and writes again for the parent commit. Default child triggers defer to the parent and write once. Both stages respect the parent's Delay; a child's own Delay is ignored. `BindingDelayTests.cs` additionally tests quiet-period restart, queued-tick cancellation, visual and content targets, both source-writing modes, replacement and disposal, source refresh, dispatcher affinity, validation and zero delay.

The native project also compiles `BindingFallbackValueParityTests.cs`. These shared tests compare numeric text fallback conversion, invariant conversion despite a different binding culture, invalid or unsupported fallback values, and application-converter invocation counts.

Run the native oracle on Windows:

```powershell
dotnet run --project validation/BindingDelayParity/Native/Native.csproj -p:BuildProjectReferences=false
```

The reference behavior is documented in the official WPF [`BindingExpressionBase`](https://github.com/dotnet/wpf/blob/main/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Data/BindingExpressionBase.cs) methods `DetermineEffectiveUpdateBehavior`, `Dirty`, and `Update`: a positive Delay only affects source-writing PropertyChanged updates, each target edit restarts the dispatcher timer, and explicit updates cancel the timer and run immediately. MultiBinding owns its children's update timing.
