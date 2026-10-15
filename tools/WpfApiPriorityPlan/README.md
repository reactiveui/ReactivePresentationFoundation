# WPF API priority planner

This C# command-line tool builds the [base-first API worklist](../../docs/api-parity-worklist.md) from SHA-pinned public metadata inventory outputs. It does not inspect Microsoft implementations, build product assemblies or certify behavioral compatibility.

Build with the repository's activated .NET toolchain:

```sh
dotnet build tools/WpfApiPriorityPlan/WpfApiPriorityPlan.csproj -c Release -p:ImportDirectoryBuildProps=false -p:ImportDirectoryBuildTargets=false -warnaserror
dotnet tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll self-test
```

For an existing guarded audit-input manifest, expand the reference scope and run the existing metadata scanner. All output paths must be fresh:

```sh
dotnet tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll manifest PINNED-INPUTS.json REFERENCE-PACK-DIRECTORY NEW-INPUTS.json
dotnet docs/wpf-supporting-api-inventory/tool/bin/Release/net10.0/SupportingAudit.dll NEW-INPUTS.json NEW-AUDIT-DIRECTORY
dotnet tools/WpfApiPriorityPlan/bin/Release/net10.0/WpfApiPriorityPlan.dll plan NEW-AUDIT-DIRECTORY NEW-INPUTS.json NEW-WORKLIST.json
```

`manifest` also accepts `docs/api-parity-worklist.json` and extracts its embedded `inputs.auditManifest`. Exact replay requires its original pinned candidate/evidence files; for new product binaries first prepare a new guarded manifest with their paths, byte lengths and SHA256 identities. The existing scanner source is in `docs/wpf-supporting-api-inventory/tool`; build it separately if its executable is unavailable. The scanner's historical summary has four-assembly labels; use this planner's per-assembly counts for expanded runs.

The scope is 22 explicitly named WPF/theme, shared document/automation and interop assemblies from the Windows Desktop reference pack. All files require `ReferenceAssemblyAttribute` except the reviewed `System.Printing.dll` reference-pack exception. That exception is still hashed and never execution-loaded; it makes no body-free-facade claim. Entire WinForms and BCL inventories are excluded from the WPF denominator.

The queue identifies nodes as `assembly:full-type-name`, preserving repeated names in separate theme assemblies. Direct base/interface and containing-type dependencies precede dependents. Generic bases/interfaces normalize to their generic definitions; concrete type arguments, member-signature dependencies and transitive generic substitution are outside this graph. Ambiguous base/interface names fail rather than silently choosing an owner, including when one alternative is in the same assembly. A containing type has its nested type's assembly identity. Cycles fail without writing a queue.

Among eligible nodes, ranking uses the earliest dependent's delivery wave, transitive dependent count descending, existing type presence, then ordinal assembly-qualified identity. Broad delivery waves are maintained in `Scope.Wave`; urgent service and behavior fixes are explicitly listed in the human worklist because inheritance fanout alone does not capture them. The planner verifies every emitted edge's order, the audit execution's input-manifest hash, and all candidate/reference/evidence guards before emitting JSON. Audit declaration/comparison files are trusted supplied scanner outputs whose own SHA256 identities are retained; the execution record alone does not cryptographically authenticate their contents.

Present names are never labeled complete. The existing scanner matches candidate names before checking assembly owner/forwarder flags; inspect `assemblyOwnerMatchesOrForwarded` before counting an individual contract as covered. A future candidate with a repeated name in the wrong assembly can appear present while still failing identity compatibility; do not count it twice as operational coverage. Declared signature-placement debt can be satisfied through inheritance and needs a genuine caller before being treated as a confirmed defect. Rendering, runtime behavior, attributes/defaults, OS services, performance and leak/thread checks remain separate gates.
