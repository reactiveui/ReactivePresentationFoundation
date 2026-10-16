# XamlMember and XamlDirective parity

This fixture records the bounded contract for [`XamlMember`](../../src/RPF.System.Xaml/XamlMember.cs), its reflection and cache behavior ([`XamlMember.Reflection.cs`](../../src/RPF.System.Xaml/XamlMember.Reflection.cs)), and [`XamlDirective`](../../src/RPF.System.Xaml/XamlDirective.cs). The [consumer guide](../../docs/xaml-members-directives.md) explains the public behavior. The fixture does not establish full parser, writer, or loader behavior.

## Frozen fixture and provenance

- [Fixture manifest](records/current-fixture.json) pins the canonical caller DLL and PDB gzip archives, caller source, oracle JSON, SHA-256 hashes, return type, and entry point. The entry point is `XamlMemberParityV43.MemberParityCases.Run`, returning `Dictionary<string, object>`.
- [Canonical caller source](MemberParityCases.cs) contains **183 named cases**. [Genuine observations](records/genuine-attempt15.json) were collected from the WindowsDesktop runtime **10.0.12**. The canonical API reference used for caller compilation and metadata comparison is WindowsDesktop reference pack **10.0.13**. The shared actor build used SDK **11.0.100-rc.2**; these version numbers identify separate components.
- The canonical caller archive hashes are `606b9dcc0224b73b3b4f1478fa6874e29f6f45d89ff9ac6261444f2fdaf36136` (DLL) and `c13c700e66f1032b6d77a6ce6390385ae551451a783635bfda35e5fc3f7c23a6` (PDB). The source hash is `e093483fdf1bc0974634ee6600679f74751a50758aa7b6a1d1243e68b1cffeef`; the genuine observation hash is `907ba67700a8e2256ea324144e20cf37c799156d124725f62a92d515b32918f5`.
- The oracle is retained as output observations and provenance. No private Microsoft implementation source or method bodies were inspected.

Cases cover constructor validation, CLR and attached member metadata, getter/setter visibility, provider overrides, unknown members, directives, equality and display, converter/serializer/loader/dependency/bracket attributes, invocations, and protected lookup and cache behavior. The observations are bounded to this caller and the pinned runtime.

## Evidence status

The repaired shared cohort in [cohort repair v67](../XamlSchemaFoundationParity/records/cohort-repair-v67/) passed the strict source-to-actual metadata comparison for **21 types and 490 rows**, with no declared-owner exemption. The independent [root review v69](../XamlSchemaFoundationParity/records/root-review-v69/) used the same actor and fixture package, passed all **6,296/6,296 genuine observations** with no failures, passed all **4/4 generated-code checks**, and restored the fixture package recursively with every guard true and its manifest unchanged. The same unfiltered coverage report passed at **1,995/1,999 executable lines (99.80%)** and **1,856/1,871 branches (99.20%)**. This accepted cohort result includes all **183/183 XamlMember rows**. The canonical caller and genuine observation hashes remain those pinned in [current-fixture.json](records/current-fixture.json).

Per-file receipts in root review v69 show the following whole-file coverage:

| Source file | Lines | Branches |
| --- | ---: | ---: |
| `XamlMember.cs` | 172/172 (100%) | 162/162 (100%) |
| `XamlMember.Reflection.cs` | 60/60 (100%) | 58/58 (100%) |
| `XamlDirective.cs` | 45/45 (100%) | 10/10 (100%) |

The actor was composed at `artifacts/xaml-schema-composed-v66/actor`; its audited `System.Xaml.dll` SHA-256 is `197b4c4fb2615625d4297f7e61f17fcc4606c5962e8ca7df647cf67cb8dba162` and MVID is `6a7b636d-3983-4424-a2e6-6fbe5fc607b7`. The source and actual metadata snapshots are retained in `cohort-repair-v67`; their comparison passed with `sourceDeclaredOwnerExempt: false`. This evidence compares the combined cohort surface and does not represent a standalone XamlMember-only metadata run.

The earlier [actual attempt 1 v57](../XamlSchemaFoundationParity/records/actual-attempt1-v57/) matched all 183 XamlMember rows but failed overall on 28 rows owned by other cohort components. That result remains useful historical evidence; it was superseded by the repaired and independently reviewed cohort described above.

## Reproduction and scope

The frozen caller is compiled against the canonical reference pack and can be run from the validation project in this directory using its `CanonicalCaller.csproj` and harness. Preserve the archived caller bytes and observation JSON when updating the fixture; the manifest contains their pins. The `genuine-attempt15.json` file is the frozen oracle snapshot. Shared cohort execution, repair, metadata, coverage, and independent review records are retained under `../XamlSchemaFoundationParity/records`.

This fixture documents member metadata and invocation behavior exercised by the retained cases. It does not establish behavior for arbitrary application types, every runtime/version combination, or complete XAML parsing and loading.
