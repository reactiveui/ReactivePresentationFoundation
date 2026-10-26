# Source308: actual ancestor contributions

This C# increment distinguishes an ancestor's effective contribution from its
metadata default. An untouched ancestor, including one whose default was read,
does not replace the receiver's own default. Explicit local/style assignments
equal to the ancestor default do contribute. Removing the assignment restores
the receiver default even when the ancestor's effective value stays unchanged.

Accepted equal-value source transitions invoke the protected property-change
hook without invoking value-change metadata callbacks or invalidating layout.
The internal change representation preserves this distinction. Normal inherited
resolution reads an ancestor only when it can contribute; passive source
inspection uses accepted scalar provenance and structural framework ancestry.
Uncertified stored extension values remain unknown.

The structural route follows promoted intermediate elements because RPF's
sparse inherited cache does not eagerly merge all ancestor entries as WPF does.
This preserves inherited family/size through Bold/Span while excluding plain
ancestor defaults. Direct Freezable mentors supply binding context, not direct
dependency-property inheritance. Mentor bindings still update on replacement.

## Native oracle

`NativeDefaultsProbe.cs.txt` is retained C# console source targeting native WPF
on Windows, `net10.0-windows` and `net11.0-windows`. The corresponding
`native-net10-output.txt` and `native-net11-output.txt` are byte-identical before
Git line-ending normalization. Raw Windows CRLF SHA-256:
`2CFB4A2E2E9A7F470C3A7AD88652E452EFDB12D57FF1CD3E0CB907924AECECAD`.
Every source inspection invokes zero coercers.

Controls cover different owner defaults, default reads, equal local/style
assignments and removal, coercion/current defaults, three generations,
reparenting, content ownership, direct Freezable values versus mentor bindings,
uncached physical properties, promoted content formatting, editor metadata
DataContext versus explicit context, and mutable default collection promotion.
Native editor metadata context does not flow to the document run: it stays
Default/null until an explicit editor assignment contributes Inherited/context.
The existing editor ownership test now checks this native result while retaining
its update, masking, clearing, replacement, and detachment controls.

Primary implementation references:
[WPF DependencyObject](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/DependencyObject.cs)
and [WPF property-change arguments](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/WindowsBase/System/Windows/DependencyPropertyChangedEventArgs.cs).

## Validation and remaining acceptance

Windows Release TUnit results, on each of net10.0 and net11.0:

- WindowsBase: 1,013 passed, zero failed/skipped, including nine new controls.
- Presentation: 5,886 passed, one existing symlink privilege failure, one
  existing native Linux dialog skip. All nine initial formatting regressions
  were resolved; the editor default expectation follows the native probe above.
- Media: 112 passed, zero failed/skipped.

The six final module builds succeeded with zero warnings/errors. The net10
Presentation suite was rebuilt/rerun after the native-backed test correction;
the net11 final suite included that correction. No test was suppressed.
Commands use `dotnet build tests/<project>/<project>.csproj -c Release -f <tfm>`
then the TUnit assembly with `--coverage --coverage-output-format cobertura
--report-trx --results-directory <directory>`. Exact logs/reports remain under
`C:/Temp/rpf-source308-final-*` and
`C:/Temp/rpf-source308-confirmed-Presentation-net10.0*`.

MTP MCP inspected the source-query, acceptance, and change-storage files against
the final WindowsBase net10 coverage report:
`C:/Temp/rpf-source308-final-WindowsBase-net10.0/bc0b0972-a856-4c0a-a3be-be53b6c3d5da.cobertura.xml`.
Change storage has no missed coverage. Acceptance has one missed nonbehavioral
line and one partial guard branch. Source querying retains missed extension and
template branches; this is not a full-coverage claim.

No public `DependencyPropertyHelper` methods are exposed yet. Native factory
mutation promotes a default collection to Local; this receipt retains that
control but does not claim implementation of promotion. Physical/descriptor
entries, captured metadata and full property-change equality, parsed/factory
template membership and dynamic kinds, sparse allocation measurement, broader
API parity, Linux, and Native AOT require further work. This item remains partial.
