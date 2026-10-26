# Source309: frozen factory-default provenance

Native WPF reports TransformGroup.Children as Default before mutation and Local
after mutation. Both mutable clone variants and both frozen clone variants keep
that distinction. Freezing the original owner also keeps it. Clear creates a
fresh nonlocal default; mutation of the retired collection does not repromote
it. Explicit assignment of the same cached collection is Local.

The existing RPF mutation promotion already followed the ordinary SetValue
pipeline correctly. New source assertions reproduced a narrower mismatch:
freeze placed untouched defaults into immutable value storage without retaining
their producer, causing passive inspection to return Unknown.

This C# fix carries certified default identities from the existing freeze
capture into a private immutable set. Metadata/factory capture establishes the
identity directly. Existing callback-capable observed-value reads stage actual
producer provenance through a lexical source scope; they do not evaluate an
extra getter. Actual stored overrides remove the default tag and continue using
accepted source certificates. Unknown extension fallback outputs stay unknown.
Later source inspection reads only scalar identities and does not evaluate the
factory, getter, coercer, or value equality. The set is allocated for frozen
snapshots; ordinary mutable owners receive no new collection allocation.

## Native oracle

`NativeFactoryProbe.cs.txt` is retained C# console source targeting native WPF
on Windows, net10.0-windows and net11.0-windows. The retained outputs are
byte-identical before Git newline normalization. Raw Windows CRLF SHA-256:
`98CA56494D5F170C8D0CB111062ADED6C691822447302A9D6F35E71635CCE61F`.
Cloning precedes the first owner observation, preserving the distinction
between initially unread and explicitly materialized owner defaults.

## Validation and remaining acceptance

Windows Release TUnit results on each of net10.0 and net11.0:

- WindowsBase: 1,022 passed, zero failed/skipped (nine new cases).
- Presentation: 5,886 passed, the existing symlink privilege failure and the
  existing expected native Linux dialog skip.
- Media: 112 passed, zero failed/skipped.

All six final builds succeeded with zero warnings/errors. Exact commands use
`dotnet build tests/<project>/<project>.csproj -c Release -f <tfm>` followed by
the TUnit assembly with `--coverage --coverage-output-format cobertura
--report-trx --results-directory <directory>`. Logs and raw reports remain at
`C:/Temp/rpf-source309-final-*`.

The new TUnit controls cover the read/mutated owner matrix through all clone variants,
freezing and foreign-thread inspection, clear/retired mutation, same-reference
assignment, scalar defaults versus uncertified extension output, and lazy
ordinary-owner factory inspection. The initial focused run reproduced two
frozen-default failures; the fix passed those controls.

MTP MCP inspected graph capture and source-query coverage using
`C:/Temp/rpf-source309-final-WindowsBase-net10.0/7da27168-3540-4978-a7ab-34fb77f8638f.cobertura.xml`.
The new capture/default-tag branches are covered. Both files retain missed
unrelated guard/extension/template branches; no full-coverage claim is made.

No public DependencyPropertyHelper methods are exposed yet. Physical/descriptor
entries, captured metadata, full property-change equality, parsed/factory
template membership and dynamic kinds, sparse allocation measurement, broader
API parity, Linux and Native AOT acceptance remain queued. This is scoped
source-certification evidence, not a claim of complete WPF parity.
