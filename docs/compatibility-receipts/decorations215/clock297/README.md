# Queued clock timing and replacement origins

This receipt covers clock startup, queued controller requests, removal completion ordering, and animation replacement origins. It is a bounded WPF compatibility increment.

New clocks retain stopped/null timing until the first timing publication. Ordinary controller requests publish at the next scheduler frame; aligned seeks publish immediately while retaining independently queued requests. Removal completion preserves the observed request order, including `Remove(); Begin()`. Animation replacement retains an actual preceding effective value until the new head starts, and retires that snapshot permanently after activation. A first animation uses the current raw animation base as its default origin.

`native-proofs.zip` contains the independently built native WPF sources, project files, runtime identification, output, hashes and explanatory notes. Every member was read back and verified against `native-proof-manifest.json`. Isolated controller cases use fresh processes and an offscreen window closed in `finally`, allowing actual dispatcher timing frames. Replacement and base-assignment cases distinguish raw defaults from previously animated/coerced snapshots.

The initial shared-counter `NativeControls` diagnostic is superseded by the isolated and ordered receipts and is excluded from the archive. Natural timing counters from that diagnostic are not acceptance evidence.

Regression evidence includes two startup failures before the timing correction, four replacement failures before the snapshot correction, and four failures in the twelve-case removal matrix before the completion correction, on each target framework. A further zero-duration regression proves natural completion and removal completion must produce one notification in a timing frame; its three native-calibrated cases fail once before the correction on each target. The focused controller cohort contains 64 tests on each target. Whole-solution and cross-platform acceptance results are recorded separately after their final runs.

Protected API signatures remain part of the compatibility surface even where native timing does not invoke a hook automatically. Existing Native AOT reflection/trimming diagnostics require further work; these receipts do not establish complete WPF API or Native AOT support.
