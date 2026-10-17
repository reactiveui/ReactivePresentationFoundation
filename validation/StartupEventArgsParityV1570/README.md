# Startup event arguments parity validation

This bounded fixture covers the standalone `System.Windows.StartupEventArgs` and `StartupEventHandler` contracts in `PresentationFramework`. See the [contract documentation](../../docs/startup-event-args.md). It does not wire `Application.Startup` or create a substitute application owner.

## Contract under examination

The public, unsealed `StartupEventArgs` class derives from `EventArgs` and has one internal parameterless constructor. Its getter-only `Args` property lazily copies process command-line arguments after the first executable argument and caches the resulting mutable array. Repeated reads return that same array; separate instances own separate arrays. The internal `PerformDefaultAction` flag starts as true and supports repeated assignments and resets independently per instance.

`StartupEventHandler` has signature `void StartupEventHandler(object sender, StartupEventArgs e)`. The caller checks sender and argument identity, shared cached arguments, invocation order, delegate removal, null inputs, and unchanged subscriber exception propagation that stops later subscribers.

## Retained guidance

Guidance retains complete dotnet/wpf v10.0.0 sources: [StartupEventArgs.cs](Guidance/StartupEventArgs.cs.txt), [Application.cs](Guidance/Application.cs.txt) containing the delegate declaration, the [MIT license](Guidance/LICENSE.TXT), and [SHA-256 hashes](Guidance/SHA256SUMS). Sources originate at `https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/` and the repository root license. The candidate preserves the canonical defensive nonnegative argument count using `Math.Max`, and the getter uses `??=` for lazy caching; the canonical invariant that Environment returns the executable first is supplied by Environment itself.

## Fixture structure

`GenuineCaller` is configured to compile against `Microsoft.WindowsDesktop.App.Ref` 10.0.13 `ref/net10.0`, supplied as `OfficialReferenceDirectory`. `CallerHost` executes that reference-compiled caller against the six explicitly referenced physical candidate assemblies; `ClosureGuard` rejects absent assemblies and fallback resolution. Invoke `CallerHost` with nonempty arguments including spaces, Unicode, and an empty argument to exercise copying and the conditional array-mutation check. The focused suite contains checks for closure, shape, lazy caching, array mutation, independent instances, the internal default-action flag, and delegate behavior.

Metadata links shared GenericRoutedPropertyOwnershipParityV1340 FullMetadata. Compare each named type separately against the genuine reference, including exact raw public/protected metadata and nullable/compiler attributes, and run leaf mutation controls. changed-lines.json selects the complete executable source; the delegate has no executable denominator. Require at least 98% line and branch coverage for the whole selected file. .NET 10.0.13 is pinned with roll-forward disabled.

## Validation status and limits

Root verification of the frozen candidate passed. The strict third framework build reported zero warnings and zero errors. The focused suite passed 6/6 checks with zero skips. Separate official-reference comparisons reported raw and semantic equality for both named types, including nullable/compiler attributes; mutation controls rejected 52 leaf mutations for `StartupEventArgs` and 159 for `StartupEventHandler`.

Whole-source coverage passed the 98% gate with 14/14 executable lines and 4/4 branches (100% each). This denominator includes the private argument-copy helper, its `Math.Max` defense, and the `Args` lazy-cache path. `StartupEventHandler` contributes no executable denominator. The caller compiled against WindowsDesktop 10.0.13 references passed on .NET 10.0.13 against the six physical candidate assemblies, with `space argument`, `λ`, and an empty argument supplied; its bounded launcher exited 0 without timeout.

The accepted records were read from `/tmp/recovery-v1589-results`: `framework-third.log`, the two named `*-comparison.json` files, and the `StartupEventArgsParityV1570-*` focused launcher, caller launcher, and whole-source coverage records. The [accepted root evidence dossier](../../docs/validation/application-event-args-2026-10-17/README.md) retains these records in an independently verified archive with a checksum manifest. These results establish reference-assembly comparison and candidate execution, not Windows-runtime replay.

This bounded scope does not establish `Application.Startup` registration or raising, `Application.Run`, default startup actions, startup URI handling, or application lifecycle integration.
