# API declaration inventory — 17 October 2026

The fresh inventory compares **22 official WindowsDesktop 10.0.13 references** with **eight physical candidate modules**: **2,428 reference types, 806 present and 1,622 absent**. Two retained rows (`WebBrowser`, `BrowserInteropHelper`) are excluded from implementation work, not additionally subtracted from those totals. **Certified complete types: 0.** The planner verifies 1,557 dependency edges.

Download/extract [the evidence capsule](evidence.tar.gz) for `evidence/worklist.json`, the complete raw scanner JSON/JSONL, manifests, hashes, logs, proof reports, selected Manipulations source documents and tool sources/dependency versions. [The archive seal](evidence.sha256) verifies the compressed bytes; [the record seal](records.sha256) matches `SHA256SUMS` inside the archive. From this publication directory:

```sh
sha256sum -c evidence.sha256
mkdir /tmp/api-inventory-review
tar -xzf evidence.tar.gz -C /tmp/api-inventory-review
cd /tmp/api-inventory-review/wpf-api-refresh-2026-10-17
sha256sum -c SHA256SUMS
```

The capsule preserves its original sealed README and 68 sealed records unchanged. This public README explains the compact distribution; it is separate from that archived README. No DLL, PDB, NuGet package or symlink is included.

Use the extracted worklist in dependency order: direct bases, interfaces and containing types precede dependents. Among eligible rows, earliest dependent delivery wave and downstream fanout guide priority, then existing presence and ordinal identity. Presence never closes a prerequisite. Check owner/forwarder identity, type shape and SDK/exact declaration gaps before proposing work. Inherited declarations may satisfy calls; a missing declaration alone does not establish a runtime failure. Urgent behavior/service defects may outrank structural fanout.

The authoritative run is `/tmp/api-refresh-v1126`. Six physical modules come from frozen v1089, Ribbon from independently accepted v1044, and Manipulations from a fresh strict .NET 10 build with one-module/25-source-document PDB proof. The six-module/1,026-source and older seven-module/1,027-source reports remain pinned. This mixed-producer declaration census is not a coherent deployable runtime snapshot. WindowsBase facade and RPF.WindowsBase implementation resolve to one expected contract identity; forwards are not extra TypeDefs. Extracted `evidence/scope-index.json` enumerates all input hashes. The accepted 21-type cohorts retain separate evidence in the [consumer index](../consumer/compatibility-evidence.md).

**Raw scanner correction:** extracted `evidence/audit/summary.json` retains stale hardcoded “four pinned WPF references” scope and “Only four WPF assemblies” limitation text, plus legacy four-assembly field names. Raw bytes are unchanged. The actual manifest contains 22 references: use `evidence/inputs.json` and the worklist scope, per-assembly counts and totals.

The selected scope includes WPF/themes, document/packaging, automation and interop contracts. Entire WinForms and BCL inventories remain external dependencies. Shared dependency/interop inclusion or absence is not automatically a port request; ownership and portable behavior policy require separate decisions. Metadata does not establish attributes/defaults, resources/XAML, runtime behavior, rendering, native/OS integration, thread/lifetime, performance or whole-framework completion. The graph omits concrete generic arguments, member-signature edges and full transitive generic substitution.

The extracted README records completed execution commands. Publication performed no builds, tests or scanner reruns. Actual executed-tool DLL hashes and checked-in sources are retained without binaries; the scanner was compiled on 16 October, and no independent tool binary/source identity proof is asserted. Both tools target .NET 10; retained runtime/dependency manifests record versions, and reference dependencies are 10.0.13. Exact executable replay requires recovering the original manifest-pinned binaries and evidence. New executions require fresh output paths.
