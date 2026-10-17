# Tooltip event contract fixture

Root verification on 2026-10-17 accepted the final v1560 actor for this bounded contract. Its fifth strict Release/net10.0 build completed with 0 warnings and 0 errors in 85.96 seconds. The final six-module DLL/PDB review retained 1,103 source documents. The focused launcher passed all 4 tests; whole-file coverage of ToolTipEventArgs.cs and ToolTipService.Events.cs was 26/26 executable lines and 10/10 branches (100%). Full raw public/protected metadata matched genuine reference observations for ToolTipEventArgs and ToolTipEventHandler, with 42 and 159 leaf mutations rejected; the six-member ToolTipService slice matched with 168 leaf mutations rejected. Raw equality includes nullable encodings and preserves the observed metadata without normalization.

The genuine WindowsDesktop 10.0.13 reference caller passed against the final physical candidate closure on .NET 10.0.13. Initial v1538 tooltip metadata failed for all six service members. The final actor corrected this through annotations-only alignment of the existing parent ToolTipService partial to canonical oblivious nullable metadata; the earlier failed comparisons remain retained evidence. This alignment does not accept the parent's existing dependency properties or the full service metadata.

Scope is `System.Windows.Controls.ToolTipEventArgs`, `ToolTipEventHandler`, and six `ToolTipService` members: `ToolTipOpeningEvent`, `ToolTipClosingEvent`, `AddToolTipOpeningHandler`, `RemoveToolTipOpeningHandler`, `AddToolTipClosingHandler`, and `RemoveToolTipClosingHandler`. Existing service dependency properties (13), hover behavior, and full-service raw metadata are outside acceptance; the parent partial received only the nullable-annotation alignment described above.

| Path | Current purpose |
| --- | --- |
| `Guidance/` | Full canonical WPF source and upstream MIT license; source evidence only |
| `GenuineCaller/` | Caller compiled against genuine WindowsDesktop reference assemblies supplied through `OfficialReferenceDirectory` |
| `CallerHost/` | Runs that caller against the physical candidate closure; `ClosureGuard` checks assembly locations and reports file hashes |
| `FocusedTests/` | Focused checks for physical closure, construction, typed dispatch, and attached handlers using the shared caller |
| `Metadata/` | Reuses the full metadata observer and provides a separate six-member service slice |
| `Directory.Build.props` | Pins fixture runtime settings to .NET 10.0.13 with roll-forward disabled |
| `Directory.Build.targets` | Prevents the platform targeting-pack WindowsBase reference from displacing the intended references |
| `changed-lines.json` | Fixture change-line input; not a verification result |

The caller checks the internal bool constructor, canonical event ownership and direct routing, initial null source values, delegate shape, strict typed invocation, multicast behavior, exception identity, and supported UIElement/ContentElement add/remove behavior. Null-element checks include the canonical helper parameter name `d`; null handlers on supported elements fail, while unsupported DependencyObject instances fail with ArgumentException even with a null handler. These assertions passed in the accepted focused run and genuine-reference caller.

The production implementation uses private helpers equivalent to the retained canonical UIElement helpers for UIElement and ContentElement. The upstream helpers also dispatch to UIElement3D; that additional branch is not implemented here, and no UIElement3D support is claimed.

`Metadata` accepts `service-slice <raw-input> <slice-output>` to select the two event fields and four accessor methods from a full raw observation. It rejects missing or duplicated selected members and preserves their observed metadata without normalization. Preserve full raw outputs separately: selecting a bounded slice cannot establish parity or acceptance for the full ToolTipService contract.

Canonical guidance is pinned to `dotnet/wpf` tag `v10.0.0`:

| Retained file | Exact source URL | SHA-256 |
| --- | --- | --- |
| `Guidance/ToolTipService.cs.txt` | https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Controls/ToolTipService.cs | `2f37a42e0b2fc4995c22277a4fb0175bf2ba2c728fda924fef9a38bd0047b820` |
| `Guidance/UIElement.cs.txt` | https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationCore/System/Windows/UIElement.cs | `8e798217f5c5a4a6b0fc54046b0f7b72c53dc2a1e10a6dfd064c3a2ad9b10036` |
| `Guidance/LICENSE.TXT` | https://raw.githubusercontent.com/dotnet/wpf/v10.0.0/LICENSE.TXT | `ae48df11a335dc1a615f4f938b69cba73bcf4485c4f97af49b38efb0f216353b` |

The full UIElement file was copied unchanged from retained `/tmp/UIElement-v1507.cs`. ToolTipEventArgs and ToolTipEventHandler occur inside upstream ToolTipService.cs. These source pins establish provenance only. The accepted results above come from execution and metadata receipts, separately from these source pins.

Evidence: `recovery-v1560-results/framework-fifth.log`, `pdb-review-final/`, `tooltip-focused-launcher/{receipt.json,stdout.log}`, `tooltip-whole-source-coverage.json`, `ToolTipEventArgs-comparison.json`, `ToolTipEventHandler-comparison.json`, `ToolTipService-slice-comparison-second.json`, and `ToolTipEventArgsParityV1511-caller-launcher/{receipt.json,stdout.log}`. See the [retained dossier](../../docs/validation/size-tooltip-contracts-2026-10-17/README.md), its `SHA256SUMS`, and `evidence.tar.gz` for final evidence and earlier failures.

The acceptance boundary remains the argument class, delegate, and six service members. These results do not establish hover or popup lifecycle integration, automatic opening/closing behavior, full ToolTipService parity, all-target-framework validation, native platform behavior, or Windows WPF runtime replay. Together with the size fixture, the selected production files have 60/60 executable lines and 14/14 branches covered (100%); this is not repository-wide coverage.
