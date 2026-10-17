# CalendarDateRange parity harness

GenuineCaller compiles against the official WindowsDesktop 10.0.13 reference pack. CallerHost runs that unchanged caller against six physical application-directory candidate assemblies. Its Program ignores CLI arguments; ClosureGuard verifies AppContext.BaseDirectory actors using Assembly.Load and loaded physical locations, not an explicit AssemblyLoadContext. No Windows runtime execution is used or claimed.

FocusedTests exercises public contracts and internal prechange veto/inclusive intersection behavior through reflection. Three subscription cases additionally cover null, duplicates/removals, reentrant invocation snapshots and concurrent add/remove. Metadata compares all declared public/protected metadata with actual leaf mutation controls. Guidance retains upstream v10.0.0 sources, MIT license and SHA-256 hashes.

The [accepted recovery-v1256 evidence seal](../../docs/validation/calendar-date-range-2026-10-17/README.md) retains the actual frozen harness and receipts: eight passing tests, caller exit 0, raw and semantic metadata equality, 313 rejected leaf mutations, whole-file coverage of CalendarDateRange.cs and CalendarDateRangeChangingEventArgs.cs at 40/40 executable lines and 14/14 branches (100%), six-module/1,047-document PDB source proof, and strict net10 framework/facade builds with zero warnings/errors. The changed-lines.json manifest selects both entire files.

Historical v1241 results are retained separately: five tests passed and coverage reached 38/38 lines and 14/14 branches, but public-accessor CompilerGeneratedAttribute metadata equality failed. Those results are not acceptance. The seal also preserves the initial v1256 strict build failures before the accepted third build. Other target frameworks and the separate pending System.Xaml receiver fixture are not accepted here.

Build the genuine caller before candidate harnesses, supplying CandidateDir with all six physical assemblies. The sealed harness is the actual tested input; this live directory may subsequently evolve.
