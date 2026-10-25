# Validation status

This increment corrects actual clock startup and controller publication, replacement origins, and removal-completion coalescing. It preserves the visible PresentationCore API surface. It does not complete the overall WPF compatibility work item.

## Verified behavior

- Fresh clocks remain stopped until timing publication. Their first natural frame starts at local time zero.
- Ordinary controls publish on a timing frame; aligned seeks publish immediately while retaining independently queued requests.
- Removal completion follows request order. A zero-duration natural completion and removal completion produce one notification in that frame.
- A replacement preserves an actual preceding effective value until its new head starts. First animations continue to use the raw current base; snapshots retire permanently after activation.
- Media and Skia fixtures observe genuine timing frames while retaining their command, acknowledgement, error, composition and pixel assertions.

## Evidence

Windows final solution validation passed 17,151 tests with no failures and 30 expected platform skips. All four portable/native application routes across .NET 10 and .NET 11 passed five checks each. Its strict build reports zero warnings and errors; the bounded core cohort passed 13,776 tests with two Linux-only skips.

Fedora final solution validation passed 17,143 tests with no failures and 22 expected platform skips. Both portable application routes passed five checks each. Its strict build reports zero warnings and errors; the bounded core cohort passed all 13,778 tests without skips. Both platforms use the same 34 C# source files, verified byte-for-byte.

`native-proofs.zip` and its manifest retain independently built native WPF programs and observations. `final-evidence.zip` retains tested source bytes, commands, logs, oracle comparisons and current-source coverage reports; its manifest verifies every member by SHA-256. Earlier failed attempts remain distinguishable from acceptance results.

The measured added executable lines have 123/124 covered. The uncovered line clears a pending replacement snapshot owner during removal. This cohort is not whole-framework coverage.

## Remaining work

Full native WPF API parity and Native AOT trimming support remain open. The AOT probe retains IL2104 diagnostics for WindowsBase, PresentationCore, PresentationFramework and System.Xaml. Metadata equality here compares the before/after RPF surface, not the complete native WPF contract.

Earlier instrumented Windows application exits exceeded their unchanged 30-second deadline. Direct and controlled coverage repeats, followed by all four final driver routes, passed; the original cause was not isolated. Preserve those diagnostics and capture a live shutdown stack if the failure recurs. WSL/KDE software rendering does not certify physical GPU, audio-device or other hardware routes.
