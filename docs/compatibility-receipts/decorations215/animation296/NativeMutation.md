# Native mutation and transfer calibration

2026-10-25. Standalone native WPF public API observation on Windows. The source and project were copied into a fresh directory under the system temp folder and built outside the repository using the Microsoft SDK, `net10.0-windows`, `UseWPF`, runtime `10.0.13`, and `RollForward=Disable`. Runtime output reports `.NET 10.0.13`. The build completed with zero warnings and errors (the SDK emits its preview-version informational message). No WPF reference implementation is copied.

Reproduce by copying `NativeMutation.cs.txt` to `Program.cs` and `NativeMutation.csproj.txt` to `Native.csproj` in an empty directory, then run:

    dotnet build Native.csproj -c Release
    dotnet bin/Release/net10.0-windows/Native.dll

The raw console output is in `NativeMutation-output.txt`; exact source, project, build output, and runtime output SHA256 values are in `NativeMutation-sha256.txt`. A separate exact-equality follow-up probe is recorded in `NativeMutationExtra*` files with its own hash manifest.

Each row is a fresh Animatable with a custom scalar dependency property, optional identity or +0.01 coercer, and a constant 0.4 DoubleAnimation. Where animation is used, clock activation and a 1 ms aligned seek happen before counters are reset. Mutation and snapshot reads run synchronously on the STA thread. No dispatcher pump, await, or asynchronous continuation occurs before snapshots. The timeline subclass counts calls to `GetCurrentValueCore`; the custom coercer records invocation count and input. OneTime binding cases use a converter that returns either `Binding.DoNothing` or the actual source value; source getter reads are counted. The logged animation call count separates the mutation action from subsequent snapshot reads.

## Observations

- Reading an active constant animation returns 0.4 without another `GetCurrentValueCore` call.
- `SetValue(0.9)` under the active animation causes one timeline call during the action; effective value remains 0.4 while animation base/local become 0.9. The following `GetValue` snapshot adds zero timeline calls.
- Initial OneTime `Binding.DoNothing` and a real 0.7 binding transfer each cause one timeline call during binding installation. The real transfer reads its source once; animation remains effective at 0.4 and animation base is 0.7. DoNothing leaves animation base at the metadata default 0.01.
- `SetCurrentValue(0.4)` under the active animation performs zero timeline calls. With identity coercion the proposal equal to 0.4 leaves `IsCurrent` and `IsCoerced` false, while the identity coercer is invoked once with 0.4. With +0.01 coercion, the same proposal produces effective/base 0.41 and `IsCoerced=true`, `IsCurrent=false`. The first probe's decimal literal 0.41 is not bit-equal to the computed 0.4+0.01 value. The follow-up captures `GetValue` and passes that exact returned double to `SetCurrentValue`; native invokes coercion once with that exact value, produces the next coerced value 0.42, and leaves `IsCurrent=false`. It still makes zero timeline calls.
- `GetAnimationBaseValue` on an unanimated default-property instance returns 0.01 without invoking coercion. After raw `SetValue(0.8)`, base/effective are 0.81 and coercion has already been reflected in the value source; the method itself makes no timeline or coercion callback.

This receipt covers these scalar, local value, initial binding transfer, constant-clock and synchronous callback cases only. It does not establish all WPF animation, binding, dispatcher timing, composition, or native AOT behavior. The sibling animation lifecycle/counter receipts cover other mutation lifecycle rows.

The follow-up probe also applies `SetCurrentValue(0.6)` and then `SetValue(0.9)` while the animation is active: the former makes zero timeline calls and the latter makes one, with the snapshot adding zero. Its separate +0.01 metadata property has default 0; on a fresh instance, both `GetAnimationBaseValue` and `GetValue` return 0 without invoking the coercer or creating a local value. This is bounded to this fresh unanimated default case.
