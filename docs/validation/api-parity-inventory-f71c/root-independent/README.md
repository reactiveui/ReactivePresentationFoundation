# Root verification of the f71c inventory

The root reviewed the C# summary source, checked the eight complete raw-output identities and independently replayed `analyze` against the frozen scanner output and historical Events output. All seven generated JSON reports match the worker's reports byte for byte. The separately dated queue is the exact guarded candidate (`498df30678c3444b40bc5d80c7b7279c48d6ca640ebbdcbfa975263cf94e2aac`); the earlier queue remains unchanged.

Independent peer review also checks the counts, assembly ownership, sealing/slot qualifications and all 1,557 dependency edges across 2,428 nodes. Its source guards are checked against immutable `f71c0be1` Git blobs, rather than expecting later notification-parameter changes to match the earlier source. The peer packet is retained here.

The root rebuilt the unchanged helper source from the actual documentation location and repeated `analyze`; all seven reports again match exactly. `tools/Directory.Build.props` and `Directory.Build.targets` are two root-added standalone build wrappers, outside the original forty-payload manifest. The helper retains nullable analysis and compiler warnings as errors, with repository/.NET analyzer policy excluded for this frozen diagnostic utility. The first relocated build encountered four analyzer findings (maintainability and generic exception types); its failed receipt remains. The successful compiler-checked build reports zero warnings/errors. Production and test projects retain their normal strict checks. The root-generated helper DLL is separately identified; no binary is published.

To rebuild this diagnostic helper:

```sh
dotnet build docs/validation/api-parity-inventory-f71c/tools/Status.csproj -c Release -p:UseSharedCompilation=false -warnaserror
```

Exact historical analysis additionally requires the guarded full scanner outputs and reference/product files described in the parent receipt. The raw scanner outputs remain a single local copy; their hashes are published. These checks validate the inventory and ordering only. This documentation section adds no product behavior, allocation, visual or native-platform certification.

Before publication, the root pulled and preserved coauthor commits `31cd8e19` and `7776bdfa`, including the generated legacy markup declarations and user-owned browser work. The README/worklist patch reapplied cleanly. The inventory remains explicitly pinned to `f71c0be1`; it does not claim to inventory those later products. This commit changes documentation and the isolated diagnostic-helper wrappers only.
