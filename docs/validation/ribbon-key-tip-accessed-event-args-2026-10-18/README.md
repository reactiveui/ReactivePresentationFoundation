# KeyTip accessed carrier validation — 18 October 2026

Status: **ACCEPTED for the bounded passive carrier and delegate contract**. This dossier covers `System.Windows.Controls.KeyTipAccessedEventArgs` and `KeyTipAccessedEventHandler` in physical `System.Windows.Controls.Ribbon`, supplied by `RPF.Ribbon`. The [consumer guide](../../key-tip-accessed-event-args.md) explains their use; [ROOT-RESULTS.md](ROOT-RESULTS.md) records the measured result.

## Accepted surface

| Element | Accepted contract |
| --- | --- |
| Owner and class | Namespace `System.Windows.Controls`; public, unsealed, nongeneric `BeforeFieldInit` class in `System.Windows.Controls.Ribbon`; direct `RoutedEventArgs` base; no added interfaces. |
| Construction | One public parameterless constructor; initial `TargetKeyTipScope` and inherited `RoutedEvent` are null. |
| Target scope | Public nonvirtual get/set `DependencyObject TargetKeyTipScope`; nullable-oblivious metadata; exact reference retention, replacement, independent instance storage, and null acceptance. |
| Dispatch hook | Protected override `void InvokeEventHandler(Delegate genericHandler, object genericTarget)` with exact names and nullable-oblivious reference signatures. |
| Delegate | Public sealed `MulticastDelegate` with canonical `.ctor`, `Invoke`, `BeginInvoke`, and `EndInvoke` rows. |
| Runtime storage | Genuine private auto-property field `<TargetKeyTipScope>k__BackingField` and compiler-generated accessor markers. |

The dispatch body performs the canonical typed cast and invokes the handler with `genericTarget` and the same event-argument instance. It preserves sender and payload identity, supports a null sender and multicast order, propagates handler exceptions by identity, rejects an incompatible delegate with `InvalidCastException`, and fails on a null handler when invoked.

## Dependency and package boundary

`RPF.Ribbon` directly references `RPF.PresentationCore` because that project owns `RoutedEventArgs`. `RPF.PresentationCore` already references `RPF.WindowsBase`, which owns `DependencyObject`; a second direct Ribbon-to-WindowsBase edge is unnecessary.

Strict builds passed for .NET 8, 9, 10, and 11 with zero warnings and errors. The retained package includes all four Ribbon assets and declares `RPF.PresentationCore` in every framework dependency group. All assemblies retain version `10.0.0.0` and public-key token `b77a5c561934e089`.

## Focused validation and coverage

The focused executable ran on Microsoft.NETCore.App 10.0.13:

- 4 discovered;
- 4 passed;
- 0 failed;
- 0 skipped.

The cases cover construction and storage, dispatch and failure behavior, exact class/runtime storage shape, and the complete generated delegate contract. Changed-code coverage passed with **5/5 executable lines (100%)** and **0/0 branches (N/A)** for the complete product source. Pre- and post-coverage product hashes match.

## Metadata result

Canonical implementation source comes from MIT-licensed dotnet/wpf commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`. [PINS.md](PINS.md) records source, license, WPF 10.0.13 REF/runtime, candidate, dependency, and review identities.

The delegate is raw-equal to both genuine REF and runtime across all declared public/protected metadata. The class is raw-equal to genuine runtime across that scope. Its official REF comparison preserves one known projection split: official REF omits `CompilerGeneratedAttribute` from `get_TargetKeyTipScope` and `set_TargetKeyTipScope`, while candidate output and genuine runtime retain both markers. A C# diagnostic gate proved these are exactly the two distinct differences, duplicated in the extractor's method and property views, and that no other difference remains.

The focused metadata case separately checks the private backing field and rejects emitted contract attributes. Evaluated Release constants are `TRACE;RELEASE`; the source-level analyzer suppressions are therefore not emitted in product metadata.

## Provenance and evidence

The retained evidence directory contains:

- strict build receipts and raw logs for four target frameworks;
- TUnit output and report;
- raw Cobertura output, changed-code gate result, and restoration hashes;
- genuine REF/runtime, candidate reference/implementation extracts and raw comparisons;
- the C# diagnostic projection gate and its output;
- evaluated compilation constants and actor identity/MVID output;
- the four-target package, nuspec, inventory, receipt, and hash;
- durable genuine reference/runtime owner DLLs, selected licensed source, and upstream license;
- the independent dependency/suppression review.

[`Evidence/root-v3803/MANIFEST.sha256`](Evidence/root-v3803/MANIFEST.sha256) binds 109 evidence files. Historical [`Evidence/reviews/AUDIT.md`](Evidence/reviews/AUDIT.md) and [`Evidence/reviews/REVIEW.md`](Evidence/reviews/REVIEW.md) retain the original rejected proposal and corrected source/test lineage.

## Claim limits

Acceptance is restricted to the passive managed carrier/delegate slice and the recorded hosts and actors. It does not establish:

- `KeyTipService`, attached-event registration, event production or routing;
- key-tip discovery, display, placement, keyboard processing, focus movement, scope traversal, or activation;
- Ribbon control behavior, layout, resources, themes, or rendering;
- that an assigned object is a usable scope or that any service applies it;
- native integration, genuine Windows UI execution, or whole-WPF parity.
