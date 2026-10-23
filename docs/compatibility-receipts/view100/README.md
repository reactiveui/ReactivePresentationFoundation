# Collection-view source access validation

Linux x64, `net10.0`: 1,570 Presentation cases passed, zero failures/skips. This includes 21 focused source-access cases and the earlier 1,549-case binding/collection cohort. The separate focused log is selection evidence, not an additional unique total.

PresentationFramework and the test project built with zero warnings/errors using installed SDK 11 RC and the repository analyzers. All changed implementation and test code is C#. Tests use TUnit assertions and the installed test runner; the requested MCP test/memory servers were unavailable.

The new cases check monitor ownership through enumeration and write operations, exact callback inputs/read-write flags, repeated/declined callbacks, source/callback exceptions, unchanged hidden occurrence identities after a failed source lookup, currency and transaction state, thread-local registration, and retained dispatcher rejection for background notifications. Positioned add/replace/move/remove processing is verified to perform no source enumeration and no synchronization callback. Tests distinguish callback failure before access from failure after an actual successful source write.

Authority is WPF source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, CollectionView.cs initial read access and ListCollectionView.cs construction, refresh, AddNewCommon and RemoveImpl access boundaries. The compatibility document records implementation details and remaining work. Cross-thread notification queues/shadow copies, cached-view registration propagation, engine shutdown, producer events, complete WPF parity and Native AOT acceptance remain separate sections.
