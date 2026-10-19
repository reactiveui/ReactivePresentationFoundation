# Link validation plan

The overlay contains no external URL dependency and adds only repository-relative Markdown links. Root should validate links after composing all seven integration rows, because the navigation fragments intentionally point to files added by rows 010–030.

## Required checks

1. Confirm the three proposed documents occupy their exact mapped destinations and retain their sealed hashes.
2. Confirm each of the four navigation anchors occurs exactly once immediately before integration and each insertion fragment occurs exactly once afterward.
3. Resolve every relative link from its destination document, not from this packet directory.
4. Require these new targets to exist as ordinary files:
   - `docs/page-media-size-and-resolution.md`;
   - `docs/validation/page-media-resolution-2026-10-18/README.md`;
   - `docs/validation/page-media-resolution-2026-10-18/PINS.md`.
5. Confirm the guide's `validation/page-media-resolution-2026-10-18/README.md` link resolves from `docs/`.
6. Confirm the dossier's `../../page-media-size-and-resolution.md` and `PINS.md` links resolve from its validation directory.
7. Confirm all four navigation fragments resolve both the guide and dossier from their respective repository destinations.
8. Scan the three publishable postimages and four integrated fragments for `PENDING`, `TBD`, `TODO`, `ROOT-RESULTS`, `root must populate`, `replace this`, and `Publication status`; require no matches.
9. Leave `docs/api-parity-worklist*.json` and every unrelated Markdown section byte-unchanged.

`NAVIGATION.patch` is a convenience rendering of the four insertion rows against the recorded whole-file preimages. If a concurrent documentation change has altered a destination but left the unique anchor intact, root should perform the mapped anchor insertion on the current file instead of replacing it with an old whole-file postimage. If an anchor is absent, duplicated, or edited, stop and rebase that insertion explicitly.
