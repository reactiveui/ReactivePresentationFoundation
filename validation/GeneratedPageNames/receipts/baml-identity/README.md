# BAML TemplateBinding dependency-property identity

On Linux, the net10.0 loader and BAML test project build with zero warnings and
errors (`--no-restore -p:BuildProjectReferences=false`). All 25 BAML TUnit cases
pass with zero failures or skips. `tests.txt` records the final run.

The new genuine-fixture regression applies the unchanged compiled template to a
ContentControl subclass with a shadowing CLR Content getter. The original loader
DLL from the baml185 receipt fails its initial exact-value assertion (`before.txt`);
the updated loader reads and observes ContentControl.ContentProperty directly.
The test also checks live updates, no shadow getter reads, no local value and
WPF-compatible absence from BindingOperations queries.

The four probe logs run the same frozen genuine Microsoft WPF Debug actor through
the real Linux compatibility host and adapter. Each returns marker 31, retains
the original actor hash, and reports no observer errors. Actor SHA-256:
895d224338eef86c2f2600938cdf847ae76be6edbf0828247441017938838f47.
The fixture provenance and unchanged BAML hash are in the adjacent baml185 receipt.
The runtime uses the current PresentationFramework including parameterized path
support, together with the updated RPF.Baml; other closure DLLs come from baml185.

This proves the scoped identity correction, not arbitrary BAML support, complete
WPF parity, universal prebuilt-library compatibility or Windows/macOS operation.
The removed CLR-wrapper requirement is a loader correction; this fixture still
uses WPF's ordinary ContentProperty and does not independently exercise a custom
wrapper-free dependency-property declaration. Public static field discovery is
still required. No new analyzer suppression or public API was introduced.
