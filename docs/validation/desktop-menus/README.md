# Desktop menu admission record

The current published-base composition record validates these feature deltas and the separate public-close settlement repair together with the published Header cleanup and compiler casing support. The original records below remain historical evidence for their exact isolated inputs.

This isolated stage adds independently authored partial `MenuBase`, `Menu` and `MenuItem` contracts. It is based on `21500a37c38b2059f3a5d4c3f577f8995c4e50b9` plus the exact ten Header30 product files, committed locally as `dc45cd6506d542b1c16b0909b2243f1c6ceefef7`. Header30's frozen manifest SHA256 is `ac40acf64508b2dbe0b8c384c56d5831da8468a57b8376b14ce43ff83dd29ed7`. Admission to the parent's current tree requires its guarded reconciliation; this stage does not claim a current-root combined run.

The desktop contract and remaining features are described in [the menu guide](../../desktop-menus.md). `ContextMenu` remains missing. No Microsoft implementation source was read or copied. The reference comparison reads public/protected metadata from a genuine .NET 10 Windows Desktop reference assembly, verifies `ReferenceAssemblyAttribute`, and never reads method bodies or loads/executes the target assembly.

## Final gates

The final review-repaired framework and fixture builds use SDK `11.0.100-rc.2.26504.105`, target .NET 10, preserve the repository's warnings-as-errors/analyzer policy and report zero warnings/errors. `source-before-review-product-ordered.json` and `source-after-review-product.json` verify all 650 captured product/configuration inputs were unchanged through the final framework build. The final product DLL SHA256 is `71be519c0f228c5d294d79278950717f89de5fbb2657c4aeeb0383234ffa7ce2`.

A controlled regression pair executes the same strictly compiled twenty-five-case MenuTests fixture with a 34-file runtime closure. Exactly one input changes: the independently rebuilt Framework DLL. The preserved pre-review DLL fails eight cases (17/25 pass, exit 2); the repaired DLL passes 25/25, zero skips. The paired before/after manifests, raw logs, TRX reports and exact pre-review product source snapshots retain both results. Cases cover throwing highlight retirement and rollback notifications, reentrant command event add accessors before insertion and after insertion failure, the exact nested collection removal, same/new replacement realization and transfer to a second Menu, and reentry through an external-close property callback. These are actual failures and repairs, not inferred coverage.

The final shared-container regressions pass cleanup 3/3, failure 4/4, lifecycle 10/10, occurrence 15/15 and content/items 10/10. The final native packet fixtures pass 2/2, compiler fixture 1/1 and generated application verifies ten true flags. All run with the final Framework DLL. The 129 final runtime/helper/generated-source inputs and all 852 captured source/configuration inputs remain unchanged before/after the final phase. See `final-gates.json` for the compact receipt. No benchmark was run.

`MenuInputTests` exercise the real managed Rust-host input dispatcher with native ABI packets. The pointer case first asserts that hit testing reaches an actual focusable header visual, then verifies promotion to its owning MenuItem, focus, checked state and routed activation. The keyboard case sends native Enter/repeat packets. These are packet-dispatch tests with deterministic text measurement, not physical OS input or native-window execution.

The actual generated application fixture compiles the emitted source, unchanged sample code-behind and real SDK bootstrap. It creates the generated App and MainWindow, activates application resource lookup, verifies the implicit MenuItem style and bound HeaderTemplate, invokes generated event hookups, opens nested owned popups, checks checkbox persistence and mutually exclusive Light/Dark choices, then closes the owner. Its host is a deterministic desktop-popup test host. It does not establish packaged-SDK resolution, Windows/macOS behavior or physical Linux input.

The unchanged four XAML/code-behind sources also strictly cross-compile with genuine Microsoft WPF on Linux, changing only the project SDK to `Microsoft.NET.Sdk`; the receipt `wpf-source-compile-radio-final.json` verifies byte-equal sources, the exact project transform, reference assembly and generated BAML hashes. Neither WPF nor BAML was executed. `RPFEnableWebBrowser=false` remains in both projects.

## Declared signature audit

`final-api-audit.json` compares the frozen final product DLL with Microsoft WPF reference SHA256 `62074ebdad60954ac4cfdbc06c4bb9cdc913d34ad0d6c0c65daac20c12f56eaa`. All three base type names match. The declared signature counts are:

| Type | Shared | Missing | Additive |
| --- | ---: | ---: | ---: |
| MenuBase | 4 | 9 | 2 |
| Menu | 1 | 9 | 0 |
| MenuItem | 49 | 42 | 12 |

The BCL-only audit helper is preserved under `records/helpers`. It compares declared public/protected method parameter/return types and field names/types, including generated property/event accessors. It does not compare all attributes, accessibility distinctions, modifiers, inherited interfaces or behavior. Additive protected overrides implement actual retained input/layout behavior. Missing signatures remain explicit and do not become implemented through inheritance or matching names.

## Replay

Run from an admitted checkout after sourcing `setup/activate.sh`. Strict builds use `--disable-build-servers -p:UseSharedCompilation=false -m:1`; restore first if needed. In a fresh checkout, build each project's dependencies normally before using `BuildProjectReferences=false` for focused replays.

```sh
dotnet build src/RPF.PresentationFramework/RPF.PresentationFramework.csproj -f net10.0 --nologo -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet build tests/RPF.Presentation.Tests/RPF.Presentation.Tests.csproj -f net10.0 --nologo -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet tests/RPF.Presentation.Tests/bin/Debug/net10.0/RPF.Presentation.Tests.dll --treenode-filter '/*/*/MenuTests/*'
dotnet build tests/RPF.Platform.Rust.Tests/RPF.Platform.Rust.Tests.csproj -f net10.0 --nologo -m:1 -p:UseSharedCompilation=false --disable-build-servers -p:RPFNativeAssetsRoot=/absolute/path/to/existing/native/assets
dotnet tests/RPF.Platform.Rust.Tests/bin/Debug/net10.0/RPF.Platform.Rust.Tests.dll --treenode-filter '/*/*/MenuInputTests/*'
dotnet build tests/RPF.Sdk.Tests/RPF.Sdk.Tests.csproj -f net10.0 --nologo -m:1 -p:UseSharedCompilation=false --disable-build-servers
dotnet tests/RPF.Sdk.Tests/bin/Debug/net10.0/RPF.Sdk.Tests.dll --treenode-filter '/*/*/MenuCompilerTests/*'
dotnet src/RPF.Xaml.Compiler/bin/Debug/net10.0/RPF.Xaml.Compiler.dll samples/DesktopMenuSample /tmp/rpf-menu-generated DesktopMenuSample
```

The final command is historical: it uses `samples/DesktopMenuSample` from the recorded revision. That fixture was subsequently migrated into the Operations Dashboard and removed as a standalone application; use the recorded revision to reproduce this exact compiler invocation.

The generated-consumer helper project contains absolute paths recording the actual local inputs. For another checkout, adapt those paths to the matching product outputs and generated directory, keeping its source fixture unchanged. The consumer includes the actual SDK bootstrap; it does not substitute an empty `InitializeComponent` or synthetic menu tree.

## Receipt interpretation and remaining gates

Historical captures retain their original names and contents. Several source snapshots precede intentional lifecycle, fixture-label, radio-example or analyzer-format repairs. They are historical evidence, not guards for the final source; the explicitly named final receipts supersede them only for their stated phase. Earlier fifteen-test and nine-flag consumer logs similarly retain their original attribution. The original native packet run's 41 inputs were verified unchanged before replacing its Framework DLL for later replays. The initial twenty-four-case negative run precedes the stronger final twenty-five-case fixture; its exact fixture source is preserved under `records/review-before`. Runtime manifests hash the actual executed DLL/dependency closure before/after each final phase. Compiler-generated output and external helper paths are included in the consumer guard.

The shared coordinator now snapshots removed occurrence identities and retires membership before callbacks. Cleanup protects a replacement occurrence from stale visual detachment or generated-context release. Unchanged descending positions retain the direct index path, and no missing-entry snapshot is allocated when no occurrence is removed. This is a functional repair, with no measured performance claim.

The framework's ordinary HeaderedItemsControl explicit-template behavior remains unchanged: it can skip hidden item realization until defaults return. MenuItem deliberately refreshes containers for its independently owned popup. Exception regressions cover click/close callback failure, complete descendant cleanup, bounded opposing transitions and failed logical self-ownership. A weak-reference test covers abandoned items subscribed to a long-lived command; it does not establish universal memory behavior or an allocation improvement.

Pending gates include admission against the parent's current tree, the broader framework/OS matrix, actual RPF packaged SDK consumption, physical keyboard/pointer input, Windows/macOS and installed-WPF execution, precompiled BAML execution, accessibility, full logical routed-event/resource ancestry across popups, all missing declarations and paired performance/memory measurements. The inventory proposal is advisory: three targets may become partial only after admission; none becomes complete.
