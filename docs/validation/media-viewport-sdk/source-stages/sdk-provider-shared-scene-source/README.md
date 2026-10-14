# Shared scene namespace repair

This source-only composition copies the eight guarded `MediaViewportLabWindow*.cs` files from the final dashboard stage into one flat directory. Only `MediaViewportLabWindow.Media.cs` changes: it imports `System.Windows.Controls`, where `MediaState` is declared. The actual native SDK fixture build reported four CS0103 errors at original lines 41 and 110.

The manifest records all original/proposed paths and hashes, the actual diagnostic log hashes, and the type declaration guard. Seven files are byte-exact. Original stages, consumer projects, live source, and gate source remain unchanged.

Root must build the original native SDK fixture with the explicit property:

```text
-p:RPFSceneSourceRoot=/workspace/ReactivePresentationFoundation/artifacts/sdk-provider-shared-scene-source
```

The fixture's existing `MediaViewportLabWindow*.cs` include selects all eight flat files. Future dashboard composition should consume only the guarded `.Media.cs` delta.

No builds, tests, compiler invocation, application or native execution were performed by this author. Strict consumer compilation and actual native execution remain root-owned.
