# Shared collection actor host

This standalone net10.0 host has no caller or actor project references and uses
local Directory.Build files to avoid repository package/analyzer imports. Build
only this project; do not rebuild or copy over either supplied caller or actor.

From the repository root:

```sh
dotnet build validation/CollectionActorHostV796/CollectionActorHostV796.csproj -c Release
dotnet validation/CollectionActorHostV796/bin/Release/net10.0/CollectionActorHostV796.dll --actor /absolute/product/PresentationCore.dll --caller /absolute/reference-compiled/DoubleCollectionReferenceCaller.dll --type DoubleCollectionReferenceCalls --method Run --origin product > /absolute/output/double-product.json 2> /absolute/output/double-product.stderr
dotnet validation/CollectionActorHostV796/bin/Release/net10.0/CollectionActorHostV796.dll --actor /absolute/genuine/PresentationCore.dll --caller /absolute/reference-compiled/DoubleCollectionReferenceCaller.dll --type DoubleCollectionReferenceCalls --method Run --origin genuine > /absolute/output/double-genuine.json 2> /absolute/output/double-genuine.stderr
dotnet validation/CollectionActorHostV796/bin/Release/net10.0/CollectionActorHostV796.dll --actor /absolute/product/PresentationCore.dll --caller /absolute/reference-compiled/VectorCollectionReferenceCaller.dll --type Scenarios --method Run --origin product > /absolute/output/vector-product.json 2> /absolute/output/vector-product.stderr
dotnet validation/CollectionActorHostV796/bin/Release/net10.0/CollectionActorHostV796.dll --actor /absolute/genuine/PresentationCore.dll --caller /absolute/reference-compiled/VectorCollectionReferenceCaller.dll --type Scenarios --method Run --origin genuine > /absolute/output/vector-genuine.json 2> /absolute/output/vector-genuine.stderr
```

Replace absolute paths with existing binaries/output directories. Use the same
caller path for both origins. The caller's SHA256 before/after execution, loaded
MVID, actor identity, loaded closure, resolution decisions, captured managed
stdout/stderr, and nested failure diagnostics are included in the envelope.
Outer redirection also retains runtime/native diagnostics that bypass Console.
Exit 0 means invocation and closure checks succeeded; exit 1 means failure.
This status does not reinterpret case results or establish genuine availability.
Linux native DirectWriteForwarder failures remain failures with their full cause.

Runtime resolution checks the actor directory first, including canonical
WindowsBase forwarders and their RPF dependencies. Missing actor dependencies
cannot fall back to the host. Only trusted platform names can fall back for
shared runtime dependencies, and WindowsBase is explicitly excluded. Runtime
reference assemblies are rejected. Genuine runs also reject any loaded RPF
assembly. Keep only the intended actor closure in each actor directory.

All return values are serialized with their actual runtime type, including
strings as JSON string values. The envelope records the return type. No golden
data or case outcomes are rewritten. Historical collection CallerHost projects
remain untouched.
