# Refresh the WPF API baseline

This C# helper freezes current RPF producer assemblies and source fingerprints, then summarizes the existing public metadata audit. It never executes inspected Microsoft assemblies or reads method bodies. It does not measure functional WPF parity.

## Scope and preparation

Use the repository's pinned SDK. Finish the product build before capture: `RPF.Core`, `RPF.WindowsBase`, `RPF.WindowsBase.Facade`, `RPF.PresentationCore`, `RPF.PresentationFramework` and `RPF.System.Xaml` must have coherent own-project **Release/net10.0** outputs. Copy-local duplicates are not selected as independent producers. Other RPF products require a separately described candidate scope.

The expanded reference scope is the existing priority planner's 22 explicitly selected Microsoft desktop reference assemblies. Using version 10.0.13 preserves comparability with the historical `f71c` snapshot. Source fingerprints include tracked and untracked, nonignored files under `src`, `native`, `build`, `schema` and `tools`, plus root `Directory.*` and `global.json`. A dirty source tree is recorded explicitly rather than attributed entirely to its HEAD commit.

Keep actual compiler commands, SDK information and successful final build logs as receipts. Pass their existing file paths after `capture`'s required arguments; the helper copies and hashes them. Assembly hashes and source fingerprints identify inputs, but do not independently prove source-to-binary correspondence or runtime compatibility.

## Commands

From the repository root, set absolute paths for `core_refs`, `desktop_refs`, a fresh `snapshot` directory and a new `worklist` filename. Use a new dated worklist rather than replacing historical JSON.

```sh
dotnet build validation/ApiBaseline/ApiBaseline.csproj -c Release -m:1 -warnaserror
dotnet build tools/WpfApiPriorityPlan/WpfApiPriorityPlan.csproj -c Release -m:1 \
  -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false -warnaserror
dotnet build docs/wpf-supporting-api-inventory/tool/SupportingAudit.csproj -c Release -m:1 \
  -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false -warnaserror
dotnet tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll self-test

dotnet validation/ApiBaseline/bin/Release/net11.0/ApiBaseline.dll capture \
  "$PWD" "$core_refs" "$snapshot" "$build_log" "$build_commands_and_sdk"
dotnet tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll manifest \
  "$snapshot/core-inputs.json" "$desktop_refs" "$snapshot/expanded-inputs.json"
dotnet docs/wpf-supporting-api-inventory/tool/bin/Release/net10.0/SupportingAudit.dll \
  "$snapshot/expanded-inputs.json" "$snapshot/audit"
dotnet tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll plan \
  "$snapshot/audit" "$snapshot/expanded-inputs.json" "$worklist"
dotnet validation/ApiBaseline/bin/Release/net11.0/ApiBaseline.dll summarize \
  "$snapshot/audit" "$snapshot/summary.json"
```

Every output must be fresh. The scanner rechecks candidate, reference and evidence guards after inspection; the planner rechecks those guards and the audit execution's input-manifest identity. The original scanner has historical four-assembly scope labels hardcoded in its summary; use the planner and this helper's computed totals for an expanded 22-assembly run.

## Interpreting the counts

- **Present types** means matching accessible type names. The scanner's logical owner/facade matches are counted separately, but its RPF assembly aliases can make a physical owner difference appear equivalent. This count does not independently establish that every required binary facade forwarder exists. Presence is not completion.
- **SDK-key matches** compare declared member kind/name, staticness, return and parameter types, and generic arity.
- **Strict declaration matches** additionally use the scanner's encoded declaration key, metadata flags and constant/default blobs. This is not an exhaustive attribute, nullable annotation, assembly-scope or behavior comparison.
- Accessor methods coexist with property/event rows. These are declaration rows, not unique user-facing APIs. A missing declared row may be callable through inheritance, so ranked gaps need source or genuine-reference caller verification before implementation.
- Report the full reference denominator and the smaller present-type denominator explicitly. Neither constitutes a functional parity percentage.

The generated summary retains the largest present-type SDK/strict gaps and largest absent types by declared row count. The dependency-ordered worklist remains the appropriate starting point for delivery order.

## Selected public metadata inspection

For quick declaration checks, use `inspect DESKTOP_REFS CORE_REFS` followed by zero or more `Assembly:Full.Type.Name` selectors. With no selectors it prints the dispatcher frame, selected dispatcher methods, Reference markup extension, framework-content-element name and PasswordBox declarations. It uses `MetadataLoadContext` exclusively for inspected assemblies.
