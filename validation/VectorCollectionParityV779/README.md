# VectorCollection validation

The [2026-10-17 dossier](../../docs/validation/vector-collection-2026-10-17/README.md) retains the completed metadata, strict build, three-test, whole-file coverage, and isolated-host replay evidence. Product results passed; genuine native runtime comparison remains HOLD because this Linux environment cannot load the DirectWrite CRT dependency. No genuine golden file was supplied to the retained focused run.

Build `Metadata/Metadata.csproj`, then run its built `Metadata.dll` with an absolute PresentationCore assembly path, redirecting stdout to JSON. Run `Metadata.dll compare reference.json product.json` to compare full semantic contract trees. Only nullable encoding attributes are filtered; effective nullability and readonly/compiler attributes remain checked. Use a genuine reference assembly for the reference extraction, never the product as its own reference.

Build `GenuineCaller/GenuineCaller.csproj` against genuine reference assemblies. Use the independent host documented in [CollectionActorHostV796](../CollectionActorHostV796/README.md) to invoke this identical unchanged caller against each frozen actor with type `Scenarios` and method `Run`. The envelope serializes the actual string-array result. Preserve both JSON and stderr, hash caller and actor before/after, and keep native failures as failures.

Build focused tests with `-p:ProductRoot=/absolute/frozen-actor`. Their optional `VECTOR_COLLECTION_GENUINE` input must come from a successful independent genuine Windows run using `Genuine/Run-Windows.ps1`; without it, product assertions do not establish genuine runtime equivalence. Record full Cobertura coverage for all three new product source files, not assembly-wide totals. The retained run covers 189/189 executable lines and 76/76 branches.

Historical `Guidance/SOURCES.txt` contains obsolete metadata output-file syntax. The current metadata program writes JSON to stdout. Official guidance and its license remain implementation sources, not native runtime observations. See the dossier for strict four-framework results and separate failed-build history.
