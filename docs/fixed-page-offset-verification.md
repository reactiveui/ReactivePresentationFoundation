# FixedPage attached offset comparison

The shared `FixedPageOffsetContractTests.ClearingLeadingOffsetsRestoresTrailingPosition` test checks an explicit 100 by 80 page with a 20 by 10 child. Left and Top override Right and Bottom: (7,9). Clearing Left and Top restores trailing positioning: (69,57). Negative trailing offsets (-5,-3) reposition the child to (85,73). Each mutation is followed by Arrange without rebuilding the page.

On 23 December 2026, the shared TUnit test passed against genuine Microsoft.WindowsDesktop.App 11.0.0 on Windows x64, Release net11.0-windows: 1 passed, 0 failed, 0 skipped. The temporary SDK WPF project referenced the shared test and dispatcher executor, with no RPF assembly reference. Logs and coverage are under ignored artifacts/fixed-offset-oracle; framework coverage was unavailable, and the MTP coverage MCP server could not find an instrumented test class.

This covers offset precedence and arrangement invalidation only. It does not establish complete FixedPage parity, native text ordering, rendering equivalence, or Native AOT support. No executable production behavior changed, so no performance comparison was required.

The same shared test passed RPF Release net11.0 on Windows x64 and Fedora 45 WSL2 x64: each 1 passed, 0 failed, 0 skipped. The Fedora run used the Windows-built portable assembly. The RPF test project built with all analyzers enabled: 0 warnings, 0 errors. macOS was not run for this new case; the prior Fixed tests on PR #165 are separate evidence.

The MTP unittest MCP server reports FixedPage.ArrangeOverride at 17/17 lines (100%) and 80% branches in this focused Windows coverage run. This is focused method coverage, not whole feature coverage.
