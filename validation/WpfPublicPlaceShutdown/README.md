# WPF public custom-place shutdown comparison

This in-progress Windows-only TUnit fixture opens genuine WPF 11's public
`OpenFolderDialog`. Its custom-place enumerator starts dispatcher shutdown during
the first `MoveNext`; it checks caller-thread callback order and the result after
the operator closes the uniquely titled chooser. `AddToRecent` is disabled.
It does not inspect shortcut rows or establish visual parity.

The fixture is opt-in through the exact test filter. On 10 December, a Windows
job-object supervisor started it suspended, imposed an 80-second deadline and
contained descendants; a separate timeout self-test confirmed cleanup of a
child and grandchild. A genuine WPF 11.0.0 run passed one test with no skips
after the uniquely titled chooser was cancelled. The callback order was
`enumerate|move|current|end|dispose`, on the caller thread, and the result was
false. The matching uncommitted RPF public test passed once on Fedora 45 X11
and nested Weston Wayland. The WPF test did not inspect shortcut rows, and the
comparison does not cover owned dialogs, other shutdown points or visual parity.
Receipts are under `artifacts/public-place-wpf-comparison-20261210`; the
one-off supervisor is outside the repository. The managed 45-second test wait
alone is not a replacement for independent process containment.

An analyzer-enabled Windows Release build succeeded with the .NET 11 SDK and
the test's pinned WindowsDesktop 11.0.0 runtime configuration. The configured
Computer Run launch tool returned an invocation error; a fresh instance of the
same MCP server launched the supervisor, and the configured server sent Escape
to the verified chooser window.
