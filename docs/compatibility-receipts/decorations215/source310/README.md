# Source310: accepted physical/deferred source identity

The accepted deferred-current request path did not certify its selected base
producer. Existing local/style/binding certificates could hide that gap, while
fresh default-backed requests had real current ownership but reported no
modifier flags. Reading the deferred value could not repair source provenance.

This C# increment records the scalar producer certificate at exact deferred
request activation, before publication callbacks. It uses the origin already
selected by guarded admission, retaining style producer tags and expression
ownership. Fallbacks retain only certified Default/Inherited identities;
uncertified stored extension outputs and stale higher-source certificates are
not relabeled as defaults. No deferred projection, normal getter, coercer or
value equality is invoked to identify the source. Existing raw dictionaries,
accepted runtime entries and effective storage remain separate.

## Native oracle

`NativePhysicalProbe.cs.txt` uses native WPF C# public APIs with genuine
FlowDocument/Paragraph/Run ownership on Windows, targeting net10.0-windows and
net11.0-windows. The 24 retained source observations are byte-identical. Raw
Windows CRLF SHA-256 before Git normalization:
`20183754C047DBB681599DA3166934B1BC4EE6236B950651007220952ABA99DC`.

Run edits preserve Default, Local, Binding or Style base provenance while adding
IsCurrent and IsCoerced. Inspection twice and effective caching do not change
these flags. An explicit Run.Text replacement is Local/current/coerced; clear
restores the actual Default or Style source without those modifiers. Binding
expression ownership survives physical edits but not ordinary replacement.
Native source inspection is performed without reading Text.

The initial standalone-Run probe also works on native WPF. RPF's detached
ContentEnd currently throws without a FlowDocument, a preexisting pointer
container gap. The retained matching source cohort uses document ownership on
both runtimes; detached pointer support remains required and is not certified.

## Validation

Five new TUnit cases cover real Run producer/edit/cache/replacement/clear paths
and repeated inspection of a fresh deferred provider with zero evaluations.
The document-owned baseline reproduced two modifier/source failures. The
focused post-fix source cohort passed 47 tests. Existing raw-layer cases now
also compose with deferred modifiers, including theme/implicit/trigger/template
sources; unknown extension fallback remains unavailable. Existing physical
identity/transforming coercion cases now assert source/modifier snapshots before
projection evaluation, preserving Current=false for transformed coercion.

Windows Release TUnit final results on each of net10.0 and net11.0:

- WindowsBase: 1,027 passed, zero failed/skipped.
- Presentation: 5,886 passed, one existing Windows symlink privilege failure,
  one existing native Linux dialog skip.
- Media: 112 passed, zero failed/skipped.

All six module builds succeeded with zero warnings/errors. Commands use
`dotnet build tests/<project>/<project>.csproj -c Release -f <tfm>` followed by
the TUnit assembly with `--coverage --coverage-output-format cobertura
--report-trx --results-directory <directory>`. Exact logs and raw reports remain
under `C:/Temp/rpf-source310-final-*`.

MTP MCP inspected source-query and deferred acceptance coverage against
`C:/Temp/rpf-source310-final-WindowsBase-net10.0/4acdbdda-3ce8-4d92-a7df-5622d1dbc031.cobertura.xml`.
Both new acceptance lines and the new producer switch are covered. Conditional
guards, template-expression tagging and broader existing branches remain
partially covered; no full-coverage claim is made.

## Remaining acceptance

DependencyPropertyDescriptor is absent from production source and is recorded
as 49 missing members by `docs/wpf-parity-matrix.csv`. Reference-only contracts
are available under `validation/ReadyDelegateContractsV3427/Guidance/WindowsBase.ref.cs.txt`;
they are not implementation evidence. ActualWidth is currently a physical
RenderSize getter without ActualWidthProperty, and IsMouseOver is absent from
production source. The source308 native probes of those WPF properties do not
certify their presence in RPF.

The descriptor API, physical read-only property identities, captured metadata,
full change-argument equality/operation flags and ordering, sparse allocation
measurement, template definition membership/dynamic kinds and both exact public
DependencyPropertyHelper APIs remain required. Broader pointer/container,
serialization/rendering, Linux, and Native AOT parity remain unproven. The queue
item and full goal remain partial.
