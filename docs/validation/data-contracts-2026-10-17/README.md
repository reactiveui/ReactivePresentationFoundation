# WPF event data and callback contracts — 2026-10-17

The frozen v1383 candidate passes the five declared public/protected contracts below against Microsoft.WindowsDesktop.App.Ref 10.0.13. Raw JSON contract equality includes nullable encodings; all 661 contract-leaf mutation controls were rejected. Referenced type names in this extractor omit their assembly identity, so separate typed-caller and physical binding checks establish the tested forwarding paths.

| PresentationFramework contract | Metadata controls | Focused tests | Whole product-source coverage |
| --- | ---: | ---: | --- |
| `System.Windows.Controls.AddingNewItemEventArgs` | 111 | 6 passed | 2/2 lines; branches N/A |
| `System.Windows.Data.FilterEventArgs` | 144 | 1 passed | 7/7 lines; branches N/A |
| `System.Windows.Data.CollectionRegisteringEventArgs` | 88 | 5 passed | 6/6 lines; branches N/A |
| `System.Windows.Data.UpdateSourceExceptionFilterCallback` | 159 | 2 passed | Declaration only; executable denominator N/A |
| `System.Windows.Data.GroupDescriptionSelectorCallback` | 159 | 3 passed | Declaration only; executable denominator N/A |

All 17 focused tests pass on the actual .NET 10.0.13 host. The three classes cover 15/15 executable lines (100%) without ranges or exclusions and have no instrumented branches. Each class independently clears the 98% line threshold. Delegate construction, invocation, nulls, identities, multicast results and original exceptions are exercised through actual typed callbacks; compiler-generated delegate methods do not supply ordinary source sequence points.

The final ten-case aggregate follows a rejected first run with six passes and four assertion failures: TUnit's `IEnumerable` assertion overload transformed the input into a cast iterator. The corrected assertions use `ReferenceEquals` on the actual property value and retain all null/reference cases and the collection's non-enumeration guard. No product behavior was changed to accommodate this test issue.

Four standalone callers compiled against genuine SDK references exit 0 against the physical product closure. The Filter focused test invokes its unchanged genuine-reference caller on instances created through the internal constructor. Filter and Collection constructor accessibility, parameter names, and Collection's optional null parent are separately checked by reflection; internal constructors are outside the public/protected metadata extractor. The selector caller exercises WindowsBase forwarding to the actual RPF.WindowsBase `GroupDescription`; its focused test also checks that physical owner. Root compared all available six-module caller copies with the frozen actor and inspected Collection's printed physical paths and hashes.

The analyzer-enabled `framework-fifth-monitored.log` reports zero warnings/errors. The six-module PDB review verifies all 1,061 source documents. Earlier compiler processes were externally killed, with no recorded OOM; a diagnostic build without analyzers is retained as history, not strict acceptance. The successful strict rerun preserved analyzers and actively monitored the process. Metadata inspection used the SDK 11 host with an explicit framework override; product and caller execution used .NET 10.0.13.

`evidence.tar.gz` retains complete results, coverage reports, launch receipts, metadata contracts and controls, PDB/source proof, the frozen source snapshot, exact private harness sources and root test inputs. `guidance` retains complete pinned dotnet/wpf v10.0.0 event-data sources, BindingExpression and ListCollectionView sources containing the delegates, and the MIT license. These are reference data, not instructions to execute. No Microsoft WPF runtime oracle was executed for these new contracts.

The retained inputs represent the frozen cohort, rather than later menu/clipboard changes on main. Other module contents provide identity evidence only. Acceptance covers standalone event-data and delegate contracts; it does not establish DataGrid item creation, filtering, registration, binding or grouping pipelines, other target frameworks, or full WPF parity.

Root independently extracted the archive, verified every inner hash, compared the five product sources with the working tree, and rechecked frozen actor, caller and fixture hashes. Outer `SHA256SUMS` authenticates this README and archive; verify inner `SHA256SUMS` after extraction. No DLLs, PDBs, signing keys, symlinks or bin/obj directories are archived. Extracted PDB documents remain neutral `.source` files. Earlier failed setup/build attempts remain historical and do not replace final receipts.
