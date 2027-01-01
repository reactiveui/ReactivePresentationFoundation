# RPF recovery notes

This branch preserves work from retired Windows and Fedora checkouts. It includes
the merged native tests and inventory at `cfb063df` from [PR #198](https://github.com/reactiveui/ReactivePresentationFoundation/pull/198),
which includes [PR #197](https://github.com/reactiveui/ReactivePresentationFoundation/pull/197)
through `59979e7e`. Use [the inventory](../docs/missing-api-by-assembly.md) on
the latest main branch for current status. Keep these recovery files off main.

## Resume work

1. Fetch the recovery branch and inspect the relevant folder below.
2. Start a new topic branch from current main. Check whether the behavior or test
   has landed under a different name. Compare the intended behavior with WPF 11.
3. Port only the missing changes. Run focused TUnit tests and the applicable
   native checks. Record platform results and remaining gaps in the inventory.

```sh
git fetch origin main CP_recovery_native_work
git switch --detach origin/CP_recovery_native_work
git apply --stat recovery/fedora/binding/04.patch
git apply --check recovery/fedora/binding/04.patch
```

All 13 Fedora patches passed a Git index applicability check against their
individual original bases. Current branches may have different history or
files. A failed check on a newer tree requires manual comparison. The patches
overlap and must be evaluated independently. They have no effect on the build.
The [manifest](fedora/manifest.txt) maps each number to its original base
commit and stash description. Some old base commits may be unavailable after
history changes. Historical paths in the patches may no longer exist.

## Contents and remaining checks

| Folder | Preserved material | What to check before reuse |
| --- | --- | --- |
| `fedora/packages-and-inventory` | 00–02 cover a package pin, forwarded permissions and previous inventory edits. | Compare package ownership and transitive references with current project files. Keep current inventory counts and dependency versions. |
| `fedora/folder-dialogs` | 03 includes GTK and AppKit place resolution, cancellation, shutdown, separate callers and native fixtures. | Compare with the merged dialog changes. Reproduce any remaining discrepancy with native path and dispatcher tests before porting it. |
| `fedora/binding` | 04–11 are alternative iterations of initial target updates, OneTime transfers, getter reentry, notifications and ClearAllBindings. | Check existing binding tests for equivalent cases. Compare callback order, observer lifetime and final values on Windows WPF and RPF. Retain only reproducible gaps. |
| `fedora/text-range` | 12 contains multi-run text range replacements and reentrant callback tests. | Compare live ranges, deletion boundaries and selection state with current TextRange and RichTextBox implementations. |
| `fedora/experiments/reflection-input-0335` | A generator and runtime registry prototype with three provider tests. | Compare with the current ReflectionTypeInputRegistry. Recheck missing inputs, retry after registration and provider changes before using any older implementation. |
| `fedora/experiments/reflection-attributes-0409` | A Skia text measurement test variant. | Check the current Skia suite for equivalent width and shaping expectations. |
| `fedora/experiments/rpf-hidden-native` | Earlier Linux hidden-file and folder-root enumeration implementations. | Check cancellation, disposal and native path handling against the current split implementations. |
| `fedora/experiments/rpf-consumer-v3-1207` | A standalone packaged XAML permissions consumer. | Replace historical package pins with a current local build and check type ownership before reusing the test. |
| `fedora/comparisons/rpf250` and `rpf265` | Rider editor, project trust and designer scenarios. | Compare the assertions with the current Rider smoke tests. Retain the current test runner and dependencies. |
| `fedora/comparisons/rpf263`, `rpf263final`, `rpf264` and `rpf292` | Earlier pagination implementations, figure tests and a benchmark. | Check against #197 for an uncovered regression case. Reuse the new resumable paginator and measure any changes on both runtimes. |
| `fedora/comparisons/rpf267cleanup` | Git location handling and diagnostic tests. | Check current cleanup command behavior on Windows and Linux before reusing any test. |
| `fedora/comparisons/rpf269` | A KDE settings probe. | Review alongside the current desktop settings tests. Use disposable XDG directories because this probe writes configuration files. |
| `fedora/comparisons/rpf284` | A font enumeration test variant. | Compare the destination buffer and simulated face count with current media tests. |
| `windows/test-helper` | Standalone Bash helper for running test projects individually and collecting a summary. | Check the project exclusions and timeout before reuse. Choose a fresh output directory outside the checkout. The helper records exit codes and does not fail the batch for a failed project. |
| `windows/gtk-close-count` | A GTK custom-place probe from an earlier cleanup investigation. | Compare cancellation, close counts and ownership against the current GTK code. |
| `windows/window-benchmark-baseline-1207` | Earlier folder-place and GTK source files with their original relative paths. | Use for comparison with current code. Repeat measurements on the same host before drawing a performance conclusion. |

The comparison files have a `.snapshot` suffix to exclude them from compilation.
The other checkout changes were already present upstream, local SDK pins,
generated reports or temporary macOS cross-compilation settings. No result
from a previous build establishes that a recovered patch passes on current main.
