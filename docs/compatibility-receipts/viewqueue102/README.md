# Collection-view notification queue validation

Linux x64, `net10.0`: 1,603 Presentation cases passed with zero failures/skips. This includes all 54 focused cases (33 new queue cases and 21 source-access cases); the focused result is not an additional unique total.

Framework and test builds passed with strict repository analyzers and zero warnings/errors. All implementation and test changes are C#. TUnit ran directly because the requested test/memory MCP servers were unavailable. The installed SDK is 11 RC, targeting .NET 10.

[Compatibility details](compatibility.md) and the pinned source evidence describe owner-registry capture, cached-view policy propagation, ordered worker notifications, dispatcher posting races, bounded replay, list shadows, pending writes and reentrant snapshot authority. The move regression verifies that replay copies an ArrayList range before removing its original elements. Reference and candidate API snapshots include the five newly implemented protected queue members.

These results do not establish complete WPF parity, binding-engine shutdown equivalence, BindingListCollectionView support, producer registration events or Native AOT execution. Retained legacy logging aliases remain a follow-up section.
