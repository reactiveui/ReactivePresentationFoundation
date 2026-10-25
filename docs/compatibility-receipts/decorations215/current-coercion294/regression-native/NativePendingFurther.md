# Native pending further calibration

Executed 2026-10-25 using normal Microsoft.NET.Sdk, net10.0-windows, UseWPF=true, outside repository imports in `%TEMP%/rpf-native294-further`.

Reproduce by copying NativePendingFurther.cs.txt to Program.cs and NativePendingFurther.csproj.txt to Native.csproj in an independent temporary directory. Command: `dotnet run --project "$env:TEMP/rpf-native294-further/Native.csproj" -c Release`. Retained output was captured by `dotnet run --project "$env:TEMP/rpf-native294-further/Native.csproj" -c Release --no-build | Tee-Object -FilePath docs/compatibility-receipts/decorations215/current-coercion294/regression-native/NativePendingFurther.output.txt`.

Observed runtime 10.0.13 and WindowsBase from Microsoft.WindowsDesktop.App/10.0.13. This is a console probe with no assertions, product references, repository imports, or copied implementation. It is native behavioral calibration rather than a TUnit regression suite.

- Initial OneTime DoNothing replaces prior local5 with default raw0, coerced1. Changing offset to2 and explicitly coercing or invalidating produces2 from0 exactly once. Subsequent accepted source19 produces21.
- Brush property on plain DependencyObject: attach and forced coercion receive null default, while the configured replacement brush remains effective. Changing its Color raises zero property callbacks and causes zero coercions. This does not establish the RPF-specific expected one subproperty notification; native plain DependencyObject exhibits a boundary here.
- FrameworkElement Style setter changed inside the source getter to10, then SetCurrentValue13: getter observes entry0, after style1, current14; attachment ultimately yields1 from0, and force remains1 from0. RPF protected style-layer injection has no identical public native API; this public Style probe is a bounded comparison.
- OneWay initial DoNothing yields1 from0; later DoNothing after accepting7 preserves8 and raw7. Later DoNothing does not coerce or notify. Forced coercion uses0 in initially pending case and7 after prior acceptance.
- OneWayToSource with prior local5 or current3: attachment coerces0 to1 once; source getter0 calls, setter1 call with raw0. Explicit coercion leaves1 and does not add another source setter call. Direction-specific startup differs from OneWay and OneTime.

SHA256:

These execution hashes refer to the raw members preserved in `../native-proofs.zip` and inventoried in `../native-proofs.json`; readable loose copies may have Git-normalized line endings.

- NativePendingFurther.cs.txt: 8436613E9B65EF749EA8BDD2A047A7C14C1FF02F86184F74DFE22693C8EB56CA
- NativePendingFurther.csproj.txt: 3C3AB31B3338AF3F060A659D872D0574A3A564DCE2D82ED3BF427FA02597589A
- NativePendingFurther.output.txt: 103099D2D8BFE5C32FC01D21B270AAC0DB0BDE1EBAE99C7FC86F7CACB813346F

Recommended test interpretation: changing-state forced input should be default0/effective2 for initial pending OneTime; child forced input should be null rather than prior blue brush. Preserve the existing accepted-expression later-DoNothing behavior. Treat plain-DependencyObject child notifications and protected style injection as explicit API boundaries until the parent selects their intended contract.
