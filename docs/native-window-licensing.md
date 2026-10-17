# Native window and clipboard notices

The [Windows clipboard repair dossier](validation/windows-clipboard-repair-2026-10-17/README.md) records the owned Win32 publication adapter and retained source/build-manifest hashes. Its source and deterministic tests do not establish actual Windows runtime behavior. Existing dependency notice rows remain historical inventory evidence; this repair record does not itself regenerate or remove notices.

The root `LICENSE` carries the repository and Microsoft MIT notices and the full third-party notice texts for the native window and clipboard components. `docs/native-clipboard-notices.json` maps each crate version to its notice IDs, selected license, source evidence, and exact normalized SHA-256 hashes. Its historical filename is retained for existing consumers.

The window extension uses the reviewed 2026-10-14 Linux/macOS normal-dependency union from `artifacts/local-linux/workspace/artifacts/browser-window-linux-runtime-metadata.json` and `artifacts/browser-window-macos-runtime-metadata.json`. It adds 43 crate versions to the original 103 clipboard rows. The union excludes inactive optional edges from `smol_str` to `serde`, `ctor` to `dtor`, and `flate2` to `zlib-rs`. The macro crates `thiserror-impl` and `foreign-types-macros` are carried conservatively, following the existing inventory policy. Build-only dependencies are outside this extension.

`winit` selects Apache-2.0. `dpi` requires both Apache-2.0 and MIT, so both packaged texts are carried. MIT is selected when other audited crates offer it as an alternative. The original 112 full notice texts and their IDs are preserved. Deduplication changes line endings to LF and removes trailing newlines only; it retains every internal space, copyright line, and attribution. Each full text in `LICENSE` lists all applicable crate versions and all source evidence.

The older `block2`, `objc-sys`, `objc2`, and Objective-C framework packages use the Steven Sheldon MIT text from the reviewed release commits. The updater verifies the complete normalized text against SHA-256 `20712cc56fa04c36a9b960f216f8de9de7a40fd9e74bfd90dffe34de2e05df51`. It does not infer ownership from package authors.

`dispatch` 0.2.0 declares MIT, but an attributable full license text was not resolved from its package or reviewed release source. Its inventory row remains unresolved, with no invented copyright or permission text. No macOS native assets are currently distributed; resolving that row remains part of macOS distribution review.

`wayland-protocols-plasma` 0.3.12 carries its crate MIT license and all 29 copyright blocks from 30 packaged XML protocols, deduplicated to 20 exact distinct texts. It also carries the four packaged SPDX full texts for LGPL-2.1-or-later, MIT-CMU, BSD-3-Clause, and MIT. This follows the existing conservative policy of including all packaged protocols. `winit` directly uses `blur.xml`, which declares LGPL-2.1-or-later. The inventory explicitly marks protocol source/distribution review pending. Carrying these texts does not establish that all distribution obligations have been satisfied or assert enabled generated-symbol coverage.

The external Servo engine is separately licensed and is not bundled by this notice inventory. Its independent licensing scope remains unchanged.

## Reproducing the inventory

Run the source helper from the repository with the audited metadata and crates.io source cache available:

```powershell
dotnet run tools/UpdateNativeWindowNotices.cs -- `
  'D:/Projects/Github/chrispulman/ReactivePresentationFoundation' `
  'C:/Users/chris/.cargo/registry/src/index.crates.io-1949cf8c6b5b557f'
```

The default invocation gathers and validates all inputs without writing files. It fetches the three pinned Objective-C release license URLs and verifies their exact normalized SHA-256. For offline operation, add `--objc-license <local-file>` with a previously downloaded text; the same hash check applies and the reviewed upstream URLs remain the attribution sources. The helper never writes to the Cargo cache.

Add `--apply` after validation to update root `LICENSE` and `docs/native-clipboard-notices.json`. The helper stages both outputs beside their destinations and rejects changes to either original file made while gathering notices. Each replacement is atomic; if the second replacement fails, it restores the first file. The two-file operation is not a filesystem transaction: an interrupted process may require recovery from the staged `.original` file. Successful repeated runs produce identical bytes for identical inputs.

The manifest is an explicit reviewed snapshot, not an automatic license resolver. Dependency, feature, metadata, or release-asset changes require a fresh audit and a corresponding manifest review. Metadata file hashes in the generated inventory record the exact evidence used by each successful run.
