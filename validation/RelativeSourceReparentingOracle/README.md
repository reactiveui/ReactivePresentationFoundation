# RelativeSource ancestor identity oracle

This standalone TUnit fixture references genuine Windows WPF and pins both runtime frameworks to 10.0.13 with roll-forward disabled. It does not reference RPF. The tests verify the actual runtime and WPF assembly path. All assertions use TUnit.

Run on Windows from the repository root:

```powershell
dotnet build validation/RelativeSourceReparentingOracle/Genuine/Genuine.csproj --artifacts-path C:/Temp/rpf-native-ancestor-tests -m:1 -nr:false -p:BuildInParallel=false -p:UseSharedCompilation=false
dotnet C:/Temp/rpf-native-ancestor-tests/bin/Genuine/debug/Genuine.dll --coverage --coverage-output-format cobertura --results-directory C:/Temp/rpf-native-ancestor-tests/results
```

Verified on Windows with .NET/WPF 10.0.13: build succeeded with zero warnings and errors; all 23 tests passed on 2026-11-05. Coverage reports contain no product code because this fixture only calls genuine framework assemblies; they do not establish RPF coverage. Linux and macOS execution is unavailable for genuine WPF.

The matrix covers detached trees and trees attached to a hidden `HwndSource`. The attached cases use a real presentation source, layout and dispatcher pumping without opening a visible window. A terminal getter moves the target between two `Border` ancestors, either returning its captured value or throwing an ordinary exception. Other cases move the target outside the getter, remove the target, start without an ancestor, or remove the selected ancestor from the presentation root. The same ancestor subtype, property path, `SetBinding`, `UpdateTarget`, child removal/addition, and observable leaf subscription model reproduce the existing RPF `RelativeSourceGetterReentryTests` setup.

Observed WPF contract:

| Change | Existing expression after dispatcher pumping | After clear and rebind |
| --- | --- | --- |
| Getter reparents then throws | No exception escapes; `Height` becomes `NaN`, status `UpdateTargetError`; original leaf retains one subscriber | Resolves the new ancestor |
| Getter reparents and returns | Original captured value and `Active` status | Resolves the new ancestor |
| Target reparented outside getter | Original value and `Active` status | Resolves the new ancestor |
| Target removed from its ancestor | Original value and `Active` status | `NaN` and `PathError` |
| Initially missing ancestor added later | Remains `NaN` and `PathError`, including explicit `UpdateTarget` | Resolves the newly available ancestor |
| Selected ancestor removed from presentation root, with target still its child | Original value and `Active` status | Resolves the same ancestor |

For existing attached bindings, notifications from the original leaf still deliver after reparenting and recover from the getter failure. Notifications from the new ancestor's leaf do not deliver. Explicit `UpdateTarget` refreshes the original source. Clearing removes both possible subscriptions; rebinding establishes exactly one subscription to the newly resolved source where available. Detached and attached variants agree for the tested changes.

Two additional tests verify that unrelated `DataContext` changes do not re-read the explicit ancestor source, and that reparenting from an old leaf's notification removal accessor preserves the replacement leaf belonging to the original ancestor.

The accompanying RPF change retains its first successfully resolved `FindAncestor` source, stops watching ancestry after that resolution, and avoids subscribing this explicit-source mode to unrelated target `DataContext` changes. Candidate regressions retain the original-source subscriptions, verify getter-failure recovery, and verify clear/rebind cleanup. Initial unresolved attachment retries and the other relative-source modes retain their previous behavior; the missing-initial-ancestor matrix rows document a separate remaining parity question. The genuine WPF oracle does not establish that the RPF candidate passes: run the candidate tests separately.

The additional `AncestorRetentionEdgeTests` fixture verifies the existing-expression contract for a second-level ancestor whose intermediate child moves, logical-only parents, removal of an independently preferred visual parent, and reparenting inside a converter. In each case the first resolved ancestor remains the source and keeps delivering subsequent width changes. Clear/rebind resolves the current parent (including logical fallback after visual removal).

The fixture also verifies direct CLR getter reparenting preserves `BindingExpression.DataItem`, replacement-path subscription add and removal callbacks do not select the new ancestor, and a three-layer path retires the old branch and leaf while observing the original ancestor's replacement branch and leaf. A removal callback exception escapes as the same exception instance; an explicit later `UpdateTarget` recovers the original ancestor's replacement path. Removing the target alone keeps the root and leaf subscriptions; clearing then rebinding can select the owner installed by the root removal callback. These checks use actual INPC accessors, not synthetic invalidation.

The 22-test run was repeated on 2026-11-05 with all tests passing and zero build warnings/errors. Its standalone artifacts are under `C:/Temp/rpf-native-ancestor-edge-tests`; the final coverage report is `results-complete/4ce8968e-5d72-4f5f-9d00-0a79cb863e6e.cobertura.xml`. Mtpunittestmcp inspected the native oracle's earlier coverage report and found no product package, as expected for a fixture calling only framework assemblies. RPF regression expectations were updated in `RelativeSourceTests`, `RelativeSourceAuthorityTests`, and `RelativeSourceCleanupAuthorityTests` to match these observations. Those expectation changes require separate RPF verification.
The Canvas rendering follow-up adds `CanvasRebindingNeedsPendingDescendantLayoutProcessed`: genuine WPF rebinds `Width` to 40, while repeating `Measure`/`Arrange` with the same available size on the still-valid Canvas root leaves its dirty descendant's `RenderSize` at 20. `UpdateLayout()` processes the pending descendant work and yields `RenderSize` 40 by 20. The fixture lets dispatcher binding work finish at DataBind priority before observing this state, without draining lower-priority layout work. This establishes why the raster fixture must call `root.UpdateLayout()` after its manual root measure/arrange before painting. It is a fixture correction, not an ancestor resolver or layout invalidation production change. All 23 native tests passed in `C:/Temp/rpf-native-ancestor-edge-tests/results-layout-final` on Windows WPF 10.0.13 with zero build warnings/errors.