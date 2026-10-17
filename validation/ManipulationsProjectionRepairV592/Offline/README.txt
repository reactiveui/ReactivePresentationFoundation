SOURCE ONLY. Root must review, compile and execute. No result is claimed here.

This project links only ../Projection.proposed.cs, with local exact copies of the
7476/7476/0 count constants from current V495 Shared/Frozen.cs (source SHA256
6b1a15f3a22be08da4b9e25768bbb564cc842bd92f96356ef6b83f580a682a32).
No live V579 harness source is linked or changed. Neither input file is written.

CLI (run the compiled executable):
  controls FROZEN_V574_INERTIA_ORDERED_IDS FRESH_EXTERNAL_JSON
  recompare ORIGINAL_DECODED ACTUAL_V579_DECODED FROZEN_V574_INERTIA_ORDERED_IDS FRESH_EXTERNAL_JSON

Use FrozenV574/inertia/derived/ordered-ids.json, never generated IDs.
Original decoded pin:
  0e3b43dce83b6ed5abb237bfe822f17276e93d76ca71415e2b94efe27c431792
Actual decoded pin (fresh read-only SHA capture during source preparation):
  a605a541ff68553677dc36aa87af142b7fb96cc1841131c8c7788963ddcb159e
The IDs SHA is captured into the receipt and checked unchanged after evaluation;
root must verify it against the retained FrozenV574 file before executing.

Each control runs the real proposed Projection.Evaluate on 7476 ordered rows.
All observations remain returns; diagnostic controls are nested values, matching
Frozen.ReturnCount=7476 and Frozen.ThrowCount=0. One row contains the exact
nine-field diagnostic (or deliberate malformed/arbitrary object); the rest are
boring. Controls require countProof, exact verdict, exact difference paths and
exact ignored-stack count. They cover all seven actualValue shape branches,
all eight non-stack diagnostic fields, every actualValue property, nested
inner/loader/aggregate diagnostics, malformed shapes, and arbitrary stack keys.

Receipts contain verdicts/counts and input hashes. Console output includes a
fresh receipt SHA256. Controls and real recompare are separate invocations.
A successful offline recompare does not establish a live restored harness pass.

Root-confirmed ordered IDs path and hard pin:
  /dev/shm/rpf-manipulations-v574/frozen/inertia/derived/ordered-ids.json
  081542b6827a551851faa28fdddba7c08dc5623c789e5242b5248f3d1ba920d5
Program.cs now enforces this exact SHA before either mode; this supersedes the
preceding note about root needing to verify an unpinned IDs receipt.

Root invocation arguments after compiling:
  controls /dev/shm/rpf-manipulations-v574/frozen/inertia/derived/ordered-ids.json /dev/shm/rpf-v592-controls-FRESH.json
  recompare /tmp/rpf-inertia-processor-v466-genuine-001/genuine-full.v477-expanded.inline.json /dev/shm/rpf-manipulations-v579-result-audit.json.inertia.candidate.json.expanded.inline.json /dev/shm/rpf-manipulations-v574/frozen/inertia/derived/ordered-ids.json /dev/shm/rpf-v592-recompare-FRESH.json


Post-fix offline evidence (V612): the typed-union projection recompare of the original pinned decoded corpus against unchanged actual V579 decoded data passes with 7476 returns, 0 throws, 7756 stack-only projections, and 0 projected differences. All 95 executable controls pass. Receipts: /tmp/projection-v612-recompare.json and /tmp/projection-v609-controls.json. This is offline projection evidence only; the original V579 harness failure remains historical and is not promoted to a harness pass.
