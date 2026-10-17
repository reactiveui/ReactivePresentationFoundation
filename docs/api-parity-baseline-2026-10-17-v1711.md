# Frozen declaration inventory v1711 — 17 October 2026

The [machine-readable publication summary](api-parity-baseline-2026-10-17-v1711.json) records the metadata-only scanner completed at 23:39:02 UTC. It compares 22 reference assemblies with six frozen RPF core/facade producer assemblies: RPF.Core, RPF.WindowsBase, WindowsBase, PresentationCore, PresentationFramework and System.Xaml. The [evidence dossier](validation/api-parity-inventory-v1711/README.md) describes the guarded inputs and source provenance.

| Observation | Count |
| --- | ---: |
| Reference public/protected types | 2,428 |
| Present in this six-assembly candidate scope | 852 |
| Absent from this candidate scope | 1,576 |
| Reference declaration rows, including accessors | 37,100 |
| SDK signature matches | 9,265 |
| Strict declaration-shape matches | 9,023 |
| Reference rows on present types | 13,163 |
| Missing SDK rows on present types | 3,898 |
| Missing strict rows on present types | 4,140 |

Absence here is not platform-wide absence: Ribbon, Manipulations and other module outputs outside these six assemblies were not candidates. The scanner's legacy “four assemblies” prose is incorrect; the corrected publication summary states the actual 22-reference/six-candidate scope. Declaration placement debt can include callable inherited members. Type presence, signature matches and logical assembly-owner matching do not establish implementation completeness, physical forwarding, raw defining-assembly identity or functional parity. No functional percentage or complete-type certification follows.

The producer is the frozen recovery-v1701 DLL/PDB cohort. Its authoritative artifact/source snapshot SHA256 is `f04daa8254c9d2d0f43a78243f8e912464ea4e2c9f4513d4f2c734358eb5e47e`. The provenance guards verify all 1,117 PDB document occurrences and six DLL/PDB identity pairs. This is exact frozen source/artifact provenance, not an exact Git commit build: Startup changes were uncommitted when built, and generated version/GitInfo stamps may be stale. Context includes Startup `7eb65e13`, three payload deliveries and incoming brush `6aed7f90`; these labels do not replace the snapshot identity.

The earlier genuine six-candidate V770/V771 observation was 734 present types, 8,481 SDK matches and 8,247 strict matches. The eight-candidate observation (752 / 8,682 / 8,448) has a different scope and is not the same comparison. Current working-tree edits do not change this frozen snapshot.

Use the [bounded dependency worklist](api-parity-worklist-2026-10-17-v1711.md) for ordering. WebBrowser and BrowserInteropHelper remain user-owned excluded work. Behavior, XAML/BAML, native services, rendering and threading require separate evidence.
