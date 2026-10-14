# Media declaration metadata audit

This independently authored, framework-only .NET 10 utility reads PE/CLR metadata for exactly MediaElement, MediaPlayer, MediaTimeline and MediaClock. It does not load WPF execution assemblies, inspect method bodies or invoke target members. The published Program.cs and project are byte-identical to the utility that produced the [recorded final audit](../../docs/validation/media-declarations/README.md); the snapshot helper was also validated by root against the exact reviewed RPF/reference output. It reported zero changed/new or removed assemblies, the guarded audit passed with the same four-type findings, and retrying an existing output was refused with both snapshot/review files unchanged. [Concise helper evidence](../../docs/validation/media-declarations/helper-validation.json) preserves that check without another full report.

The utility compares accessible declared constructors, methods, fields, properties and events with parameter names/types/default blobs, static/read/write/virtual shape, encoded class/value-type distinction and generic/array/modifier signatures. It resolves ancestry and direct/inherited interfaces through guarded metadata. Assembly/version/public-key/module identities remain visible; matching names do not establish assembly binding or behavior parity. Attributes, property defaults, rendering, synchronized playback, native support and performance are outside this audit.

## Generate a new reviewed input snapshot

Finish the RPF build first. Supply the actual WindowsDesktop reference directory, .NET framework reference directory, Framework output directory with its dependencies, and the source root used by that build. The optional baseline supplies previous hashes for review; recorded absolute paths need not exist on the new host to compare role/filename fingerprints.

From the repository root, adapting the reference/build-evidence paths:

```bash
python3 tools/MediaDeclarationAudit/generate_inputs.py \
  --wpf-ref-directory /path/to/Microsoft.WindowsDesktop.App.Ref/10.0.12/ref/net10.0 \
  --framework-ref-directory /path/to/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0 \
  --rpf-framework-output-directory "$PWD/src/RPF.PresentationFramework/bin/Release/net10.0" \
  --rpf-source-root "$PWD" --repository-root "$PWD" \
  --source-evidence /path/to/reviewed-release-build.log \
  --baseline-manifest "$PWD/docs/validation/media-declarations/frozen-environment/audit-inputs.json" \
  --review-reason "Reviewed local Release build and reference pack snapshot" \
  --output "$PWD/artifacts/media-declaration-inputs-local.json"
```

The helper hashes files only. It creates a new manifest and `.review.json` sidecar exclusively, refuses existing output files, reports changed/new/removed assembly fingerprints, and never refreshes a previous guard file or runs the audit. Inspect all changed fingerprints and verify that the chosen binaries correspond to the supplied source/evidence. File hashing alone cannot prove source/build correspondence. If an old audit rejects drift, investigate it; create a separately reviewed snapshot rather than rewriting the rejected manifest.

The helper guards its own source, the C# utility/project, the four live and build-source media files, the public event schema, existing media validation record, supplied build evidence and current inventory. Its captured file paths are absolute on the local execution host; portability comes from supplying actual directories on each host, not pretending archived absolute paths are runnable elsewhere. No binaries or SDK reference packs are bundled.

## Execute after reviewing the snapshot

```bash
dotnet run --project tools/MediaDeclarationAudit/MediaDeclaredMemberAudit.csproj \
  --configuration Release -- \
  --inputs "$PWD/artifacts/media-declaration-inputs-local.json" \
  --output-directory "$PWD/artifacts/media-declaration-audit-local" \
  --propose-inventory
```

Only framework assemblies are required to build this project; explicit SDK imports exclude repository package/analyzer imports. Compiler warnings remain errors. Metadata guard checks run before inspection and again before output. The four WPF inputs require ReferenceAssemblyAttribute. Attribute-free framework facades are accepted only in the explicitly pinned framework reference directory, with an empty Module-only type table, no method/field definitions and genuine assembly type forwards, including nested forwards. Unresolved ancestors/interfaces and unsupported generic ancestry/interface specifications abort rather than claiming completeness.

A successful run writes report.json, execution.json and optionally inventory-proposal.json. The proposal changes only the MediaElement inventory row and keeps it partial; no source inventory is overwritten. Console output contains four concise summaries. Do not replace the recorded evidence with a new run without keeping its own source/reference/binary identities and execution receipt.

Three type-scoped CA1812 explanations cover records actually instantiated by System.Text.Json. They do not disable other diagnostics. The recorded audit is declaration evidence, not WPF compatibility certification; missing automation and inherited interfaces remain feature work.
