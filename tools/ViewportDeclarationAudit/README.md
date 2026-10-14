# Scoped Viewport3D declaration audit

This independent framework-only .NET 10 tool adapts the published MediaDeclarationAudit to one fixed target: `System.Windows.Controls.Viewport3D`. Its PE/CLR metadata reader, signature decoder, ancestry/interface resolver and strict reference/facade admission engine are byte-identical to the audited media engine. Only the target frontend, inventory transition and source-snapshot selection change. It does not load WPF execution assemblies, read method bodies or invoke target members.

The project excludes inherited repository build/package imports and uses only framework libraries. The inherited three type-scoped CA1812 explanations cover System.Text.Json-created records. Root strictly compiled the exact Program/project with zero warnings/errors, then executed initial, child-repair and source-augmented guarded .NET 10 audits. Actual findings and original receipts are published in [the Viewport declaration evidence](../../docs/validation/viewport-declarations/README.md). The publication author performed no build or audit execution.

## Capture only after the actual reviewed build finishes

For a new audit, first complete the intended Framework build and review its actual source/output correspondence. Do not snapshot unfinished or older outputs. Supply your actual reference/output/source directories and completed build evidence:

```bash
python3 tools/ViewportDeclarationAudit/generate_inputs.py \
  --wpf-ref-directory /path/to/Microsoft.WindowsDesktop.App.Ref/10.0.12/ref/net10.0 \
  --framework-ref-directory /path/to/Microsoft.NETCore.App.Ref/10.0.12/ref/net10.0 \
  --rpf-framework-output-directory /path/to/reviewed/gate/src/RPF.PresentationFramework/bin/Release/net10.0 \
  --rpf-source-root /path/to/reviewed/gate --repository-root "$PWD" \
  --source-evidence /path/to/completed-framework-build.log \
  --source-evidence /path/to/reviewed/gate/src/RPF.PresentationCore/Media3D/Viewport3DVisual.cs \
  --source-evidence /path/to/reviewed/gate/src/RPF.PresentationCore/Markup/IAddChild.cs \
  --source-evidence /path/to/reviewed/gate/tests/RPF.Presentation.Tests/Viewport3DChildrenTests.cs \
  --source-evidence /path/to/reviewed/gate/tests/RPF.Sdk.Tests/Viewport3DCompilerTests.cs \
  --review-reason "Completed reviewed Viewport3D Framework build and actual reference packs" \
  --output "$PWD/artifacts/viewport-declaration-inputs-reviewed.json"
```

The selected build source root must contain actual `src/RPF.PresentationFramework/Controls/Viewport3D.cs`. The helper also guards the nested `src/RPF.PresentationCore/Viewport3D/*.cs` contracts, top-level `Viewport*.cs` drawing bridge, and matching Media3D Visual3D and Camera sources in that root and live counterparts when present. These locations were checked against the actual gated source filenames before this source-only correction. Live Viewport source need not exist before publication; the gated build source is mandatory. The four explicit source/test paths above supplement the default patterns for the child repair. Repeat --source-evidence for any other relevant source or completed logs; this helper does not claim to discover every repository source dependency. The current source inventory, schema and exact tool/helper sources are guarded too.

The helper creates a new candidate manifest and review sidecar, refuses existing outputs and never updates an older manifest or audits automatically. An optional --baseline-manifest must itself be an existing **single-Viewport3D** manifest; media audit manifests are rejected as another scope. Inspect new/changed binary fingerprints and confirm the outputs were built from the provided source root. Hash capture alone cannot establish source/build correspondence.

## Execute after snapshot review

```bash
dotnet run --project tools/ViewportDeclarationAudit/ViewportDeclaredMemberAudit.csproj \
  --configuration Release -- \
  --inputs "$PWD/artifacts/viewport-declaration-inputs-reviewed.json" \
  --output-directory "$PWD/artifacts/viewport-declared-member-audit-execution" \
  --propose-inventory
```

The tool validates every source/binary/inventory hash before metadata reading and again before output. Four WPF reference inputs require ReferenceAssemblyAttribute. Attribute-free framework facades are admitted only from the explicitly pinned reference directory, with one empty Module type, no method/field definitions and genuine type forwards. Drift or unresolved metadata aborts instead of silently recapturing inputs or claiming completeness.

A successful run emits report.json, execution.json and optionally inventory-proposal.json. Signatures include parameter names/types/default blobs, static/read/write/virtual shape and encoded class/value-type distinction; ancestry and direct/inherited interfaces preserve visible assembly identities. Console output is one concise Viewport3D summary. No other types' full APIs are dumped.

Only an actual public Viewport3D declaration may replace its historical inventory row. The proposal records actual accessible name/signature gaps, keeps status partial, and recounts aggregates after this single missing-to-partial transition. The published final actual proposal records 185 entries, 48 partial, 137 missing and zero complete. A new audit recounts the actual inventory supplied by its caller rather than treating those published totals as new findings. The existing MediaElement audit row and every other control row remain intact. No source inventory is overwritten.

Verify the report/receipt hashes and inspect the actual proposed row before publication. Root generated all three reviewed snapshots with the exact published helper source bytes. The child-repair review recorded two rebuilt RPF assemblies; the source-augmented review recorded zero assembly changes/removals and unchanged 170 Microsoft references. Its one omitted prior test-log guard is explicitly recorded in provenance and earlier frozen evidence is retained. Running from the relocated publication directory was not separately executed. Declaration matches do not establish inherited-member behavior, automation, property defaults, rendering/input parity, GPU execution, platform behavior, performance or WPF compatibility. No member stubs or behavioral claims are added by this audit.
