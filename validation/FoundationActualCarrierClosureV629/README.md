# Actual compiler-emitted carrier closure V629

Root has built and executed this diagnostic. The [2026-10-17 evidence capsule](../../docs/validation/foundation-carrier-closure-2026-10-17/README.md) retains the strict build, resolver and orchestration controls, and measured aggregate HOLD receipt with 222 failures.

`Closure.csproj` isolates its standard .NET 10 SDK settings from repository Directory.Build.props, Directory.Build.targets and central package management, matching the original V425 probe. It links the existing V425 physical-byte metadata parser, exact graph resolver, unique image/accessible-owner checks, and V325 synthetic controls without modifying those files. `Program.cs` is the new orchestration layer. The V551 reader remains the paired canonical 25-route/three-owner validator; this tool does not duplicate that validator using manual PE bytes.

Root invocation:

```text
Closure reviewed-pins.json paired-carriers.json /tmp/foundation-actual-closure-v629.json
Closure controls /tmp/foundation-actual-closure-controls-v629.json
```

Output is create-only. Return code 0 means all eight metadata roles pass, 1 means HOLD, and 2 means usage error. Fatal malformed top-level inputs may throw before a receipt is written; they cannot emit PASS.

The pair document is a root-prepared receipt join, with exactly eight `Roles` entries. Every pair has the following shape (placeholders must be replaced with measured values):

```json
{
  "Roles": [
    {
      "Tfm": "net8.0",
      "Role": "Compiler",
      "Carrier": {
        "Path": "/tmp/actual-carrier.dll",
        "Sha256": "<actual digest>",
        "Mvid": "<actual module GUID>",
        "Identity": {
          "Name": "RPF.Validation.FoundationExternalCarrier",
          "Version": "10.0.0.0",
          "Culture": "",
          "Token": "null"
        }
      },
      "MetadataReceipt": {
        "Path": "/tmp/v551-net8-compiler-reader.json",
        "Sha256": "<reader receipt digest>"
      }
    }
  ]
}
```

Use the actual V551 reader output for that exact TFM, carrier build role and physical carrier. This input does not substitute the runtime consumer receipt for metadata evidence. The join requires the reviewed-pin digest, carrier absolute path, SHA256, MVID, full identity, role, TFM, 25 rows, empty failure list and declared-route PASS. Carrier identity and MVID are checked against measured physical bytes. Each selected owner is independently authenticated by absolute path, pinned SHA256 and full identity; every measured MVID is retained. Every selected image and the actual carrier contributes all AssemblyRefs and all exported routes. Every resolution uses the unmodified exact-identity engine; duplicates, accessible owner collisions, missing exact references, route cycles and unsupported metadata fail closed. All recorded inputs are rehashed before the aggregate gate.

The linked controls include wrong identity (name/version/culture/token), missing image/type, duplicate simple-name owner/version, duplicate accessible owner, cyclic route, wrong canonical owner and unexpected export. They are synthetic resolver controls, not physical carrier evidence.

Frozen V548 dependency-only role failures are net8 compiler 0/runtime 2; net9 compiler 0/runtime 2; net10 compiler 0/runtime 0; net11 compiler 108/runtime 110. These counts exclude new actual-carrier direct AssemblyRefs. The new output must report measured counts without suppressing these failures. A clean role is `CLEAN_METADATA_ROLE`; any failing or absent role leaves the eight-role aggregate `HOLD`. Scope is all selected physical images, with no name-only fallback, version fallback, owner waiver, or reachability pruning.

No archive provenance, runtime recursive binding, source ownership migration, package restore/publish closure, or shipping claim is established. Those gates remain distinct even if metadata closes.
