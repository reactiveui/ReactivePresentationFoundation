# Supporting API declaration inventory

Across **WindowsBase, PresentationCore, PresentationFramework and System.Xaml** from **Microsoft.WindowsDesktop.App.Ref 10.0.13**, this audit records **1,928 accessible reference TypeDefs: 356 present and 1,572 missing** in the sealed RPF integration closure. These are declaration-presence counts, not behavioral completeness or a runtime parity score. Accessible nested types count individually; explicit assembly forwards are recorded separately.

| Reference assembly | Accessible types | Present | Missing |
| --- | ---: | ---: | ---: |
| WindowsBase | 136 | 33 | 103 |
| PresentationCore | 908 | 159 | 749 |
| PresentationFramework | 780 | 160 | 620 |
| System.Xaml | 104 | 4 | 100 |

The baseline is the immutable combined source based on `20041d1cf377d0ea84af6a874d5f6b6170635e0e`, with admitted Resources/Binding/lookup optimization plus frozen Metadata/Name/Alignment/Menu inputs. Its recorded managed gates are Presentation 1,118, SDK 289, Skia 153, WindowsBase 117 and PresentationCore 27. Later active Binding, Style, collection, Menu and viewport work is outside this baseline. The exact six candidate DLLs and four genuine reference DLLs are pinned in `inputs.json`; candidate hashes match the sealed tested-output manifest. No product was built for this audit.

This extends the existing 185-type control ledger without changing it. Of those names, 132 occur in these four assemblies; the other 53 are outside this audit. The supporting scope therefore contains 1,796 reference types beyond that ledger, of which 1,495 are absent. Candidate-only types and extra interfaces remain additive extensions.

## Proposed order

| Priority | Concrete SDK shape or blocker | Next bounded proof |
| --- | --- | --- |
| First | Eleven existing types have displaced defining assemblies without a forward from the WPF owner. | Isolated unchanged WPF-compiled type/member fixture; review assembly ownership and forwarding slice and replay identical binary. |
| Active elsewhere | `BindingBase`, `BindingExpressionBase`, `SetterBaseCollection`; `FrameworkElement.SetBinding` and `Style.Setters` signatures. | Re-audit a newly sealed combined closure after the active work; preserve this baseline. |
| Next | `DataContextChanged` uses EventHandler instead of DependencyPropertyChangedEventHandler; the DataContext wrapper bypasses the effective-value getter when no local value exists. | Signature plus sealed candidate source finding, not a new runtime fixture. Check documented style/inherited/local/ClearValue behavior with active Binding/Style. |
| Next | Thickness and CornerRadius component setters carry `modreq(IsExternalInit)` instead of ordinary WPF setters. | Separate mutable-geometry API and unchanged setter fixture; assembly forwards alone do not repair this signature. |
| Next | `ItemsControl.ItemContainerGenerator`, generator contracts, and selected Selector handler/selection declarations. | Genuine SDK signatures, then documented generation/status/index/reentrancy/cleanup cases. Override-placement gaps need inheritance review. |
| Next | `CommandBinding`, `RoutedCommand`, `CommandManager`, gesture/binding types and UIElement command/input collections. | Constructor/collection fixture, followed by documented routing and CanExecute behavior. Existing Menu ICommand support is separate. |
| Next | Derive `MarkupExtension`, override `ProvideValue(IServiceProvider)`, use `IProvideValueTarget` and `IStyleConnector`. | Public service/connector specifications and unchanged extension fixture. BAML loading needs separate evidence. |
| Later | Parameterized `PropertyPath`, collection views/currency, derived framework metadata, automation peers. | Small SDK fixtures plus public behavior specifications. Provider/OS claims need the relevant additional reference assemblies. |

`output/backlog-proposal.json` contains the compact machine-readable priorities. Selected original declaration rows and candidate counterparts accompany each area. Names alone do not establish a complete feature requirement. Browser/Servo work is excluded; existing Certum Python is untouched.

## Evidence and limits

`tool/HeaderedDecoder.cs` and `tool/DeclarationInputCapture.cs` are byte-identical copies of the existing sealed HeaderedDeclarationAudit implementation. `tool/SupportingAudit.cs` supplies the broader frontend. It uses public/protected metadata tables, never Microsoft method bodies or implementation assemblies. It preserves raw normalized signatures, encoded bases/interfaces, generic constraints, constructors, virtualness, staticness, fields and Constant-table values where encoded. Runtime DP initializers/defaults are not read. The original decoder's assembly-independent named signature strings are supplemented by original assembly identities, explicit forward rows and TypeRef scopes in `output/assembly-metadata.json`.

`output/reference-declarations.jsonl` and `candidate-declarations.jsonl` are full snapshots. `member-gaps.jsonl`, `type-inventory.jsonl` and the priority files retain detailed evidence. Methods and property/event accessor rows coexist, so row counts are not counts of independent callable concepts. An inherited declaration can satisfy a source call despite absence at the same declaration location. Extra candidate interfaces are not missing required interfaces. Four assemblies do not cover all WPF dependencies, BCL contracts, custom attributes or transitive generic substitutions.

`FrameworkPropertyMetadata` is sealed in this baseline, unlike the reference. Its missing declared Merge override is a placement difference because base Merge is inherited. The pinned reference does not declare a UIPropertyMetadata.Merge override; no speculative animation-flag inheritance correction is proposed.

Large snapshots are published as lossless gzip plus base64 `.txt` archives. `archives.json` records both the original and encoded archive SHA-256 and byte counts. Restore them from this directory with `ImportDirectoryBuildProps=false ImportDirectoryBuildTargets=false dotnet run --file RestoreInventory.cs -- <this-directory> <new-output-directory>`; the BCL-only helper verifies both hashes. These per-command MSBuild environment properties isolate this utility from the repository's product build imports. The raw originals remain frozen in the audit artifact. Summary, priority and selected declaration JSON remain readable directly.

To reproduce the primary raw audit, activate the configured .NET SDK, build `tool/SupportingAudit.csproj` with one process, a 512 MiB managed heap limit and `-p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false`, then run the audit DLL with `inputs.json` and a **new output directory**. These utility-only flags leave product analyzer policy intact. The guard manifest rejects changed inputs. Preserve this baseline rather than overwriting it with active product outputs. `reproduce.sh.txt` archives the exact commands. Curated priorities and selected rows are editorial selections from those raw outputs. This inventory does not establish source migration completeness, rendering, performance, platform integration or behavioral parity.

A replay needs the exact recorded DLL bytes; absolute input paths identify the original validation workspace. To audit a different build, create a new manifest containing its paths and SHA256 values, and keep that result separate from this baseline.

Five displaced clipboard types are defined in the baseline PresentationFramework although WPF defines them in PresentationCore. That group needs canonical ownership correction as well as forwarding: a PresentationCore dependency on PresentationFramework would form a cycle. Type loading and individual member or behavior compatibility require separate checks.
