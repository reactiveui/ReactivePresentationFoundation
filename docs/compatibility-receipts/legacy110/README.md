# Retained CollectionView logging members

Authority: WPF source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d` and Windows Desktop reference assembly 10.0.13. This section adds the protected `ClearChangeLog()`, virtual `OnBeginChangeLogging(NotifyCollectionChangedEventArgs)` and read-only `UpdatedOutsideDispatcher` property with matching visibility, signatures and obsolete messages. The property has no obsolete attribute in WPF.

The clear alias delegates to the real pending queue. The old virtual hook remains inert; the property reports the current synchronization allowance. Two declaration-scoped SST2310 suppressions retain the obsolete WPF API rather than removing it. Other analyzers remain enabled. The suppression attributes are build-time diagnostics metadata and are omitted from normal compiled API metadata.

Tests inspect canonical member metadata, exercise clearing an actual worker-posted notification, and check allowance changes and the inert hook's null argument behavior. They use TUnit assertions and C# without runtime code generation. This bounded section does not establish complete WPF parity or Native AOT execution.

Linux x64/.NET 10 validation passed all 1,606 Presentation regression cases, including the three new legacy-member cases, with zero failures/skips. Framework and test builds passed with zero warnings/errors using SDK 11 RC and strict repository analyzers. TUnit ran directly because the requested test/memory MCP servers were unavailable. Candidate metadata contains the exact obsolete attributes and no compiled suppression attributes.
