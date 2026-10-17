# Environment maintenance and retained evidence (2026-10-17)

This supplement records the retained byte archives and the evidence needed to verify or restore them. The archives are currently stored outside the repository under `/tmp`; they are not copied into this documentation bundle. `/tmp` is temporary storage, so copy an archive to durable storage before the host or temporary filesystem is retired if its contents must remain available.

## Retained archives

| Retained archive | Archive SHA256 | Decompressed tar-stream SHA256 | Archive root |
| --- | --- | --- | --- |
| `/tmp/rpf-retired-v545/v524-original-full-bytes.tar.gz` | `e2a1a6e5408f1e9d69ed9a3570f38df7a9252d556fda1cd6aee91db668777c98` | `4eb6dc103788f4506026419a3ccf5375e6b2e434dd371deb502590946a2abf74` | `rpf-manipulations-v524-result-original-full-bytes/` |
| `/tmp/rpf-retired-v572/v547-original-full-bytes.tar.gz` | `08e79c8dccbdaf6db260cdb307b02463efab97905caf49d3feef364f82a52e06` | `ad8cc6d12a2cc4e8ae857bbf98fa827cbb15d1cf624efd4086348cbce8c79e2a` | `rpf-manipulations-v547-result-original-full-bytes/` |
| `/tmp/rpf-retired-v607/v579-snapshot-parent-expanded.tar.gz` | `743c25cea3c7473f7ec21ef0a8b7a58ad69af49e844f5bb886d15e859b3a9f3` | `70c82122916d1e1ec8a37d416d3fa9c74063a06ed4f9062a1d3e13eb2c9180c9` | Four top-level entries (no enclosing root directory) |
| `/tmp/manipulations-full-v485/retained-controls/controls.tar.gz` | `d0142d0194a3938bcea98d5ff8d6c81203f1ffd4d3555a26d16fce0e23f7bcce` | `2e5023c7d188759d477b9f5b983f6f20fcba41ec98381669c0fea693eefba5f9` | `controls/` |
| `/tmp/rpf-retired-v641/v620-snapshot-parent-expanded.tar.gz` | `eb6a87774820aff8d7f80433553ec248ece86714fda541767fc9521861453bf4` | `c17cd3005d372e6bf128234108d96ff00b631b29d3e71f93f8a2e77ac1bd91fb` | V620 full snapshot and three parent-expanded files |
| `/tmp/rpf-retired-v648/v579-child-expanded.tar.gz` | `39a21237946f8c65a847717e3223f6e08fdc7959c4718e4362385822b29a2221` | `3196630dd8e6d2aeea7df3a782058d68138c671021dbc7e3e269247d4f5c834a` | Three V579 child-expanded files |
| `/tmp/rpf-retired-v661/pivot-v442-frozen.tar.gz` | `7c21cd04ea8c56c5dd22e7316f4f7f053dc94c14011bc5b0d156d60e27bb0237` | `7c1275d7b7ca25c1a4e8a56592d0222ef5f2a5478646cf020adb7e88bbd2ac46` | `/workspace/scratch/pivot-v442/frozen/` |
| `/dev/shm/rpf-retired-v667/v650-snapshot-parent-expanded.tar.gz` | `6ca1d85010b58a174b207320be28829f37d99beec12a7df5a1452a09cb7efad2` | `12614aebc229f57ea0be0128f02d746bb695ca2a2d0857e8fe12f2fc8666adb9` | V650 full snapshot and three parent-expanded files |

The original and restored tar-stream receipts for each archive agree with the values above. The v547 archive SHA256 was read from the archive and independently checked against its receipt; its decompressed stream hash matches both its original and restored receipts. For v579, the archive passed `gzip -t` and `cmp`; the original and restored tar-stream SHA256 receipts are `/tmp/rpf-retired-v607/original-stream.sha256` and `/tmp/rpf-retired-v607/restored-stream.sha256`.

The v579 restoration recorded all eight checks as true with an empty errors object. Its failed inertia comparison and per-file coverage result remain failures; archive retention does not recast either as passed. Only the result-original full-bytes tree and the three `*.candidate.json.parent-expanded.inline.json` files (inertia, manipulation, and supplement) from `/dev/shm/rpf-manipulations-v579-result-original-full-bytes` were retired into the archive. Original failure manifests, restoration and audit records, candidate and raw reports, and child-expanded evidence remain at their current paths. Because the v579 archive has four top-level entries rather than one enclosing directory, restore it into a fresh parent directory; copy it to durable storage if it must outlive `/tmp`.

The v641 archive passed gzip validation and its decompressed tar stream matched the pre-retirement source. It contains only the V620 full snapshot and its three `*.candidate.json.parent-expanded.inline.json` files. Positive audit and raw evidence and child-expanded evidence remain retained. The v648 archive likewise passed gzip validation and tar-stream comparison; it contains only the three V579 child-expanded files, with their encoded originals retained. The V612 offline replay requires restoring these child-expanded files first. Historical failure and pass identities remain recorded.

The v661 archive passed gzip validation and tar-stream comparison before `/workspace/scratch/pivot-v442/frozen/` was retired. That was the only source retired by this archive; actor V435 and current frozen V574 remain untouched, and accepted capsule and genuine capture evidence remain retained. The archived tree represented 97 MB of logical data; this is not a measurement of physical storage recovered. Historical failure and pass identities remain recorded.

The v667 archive passed gzip validation and tar-stream comparison before retirement of only the V650 full snapshot and its three `*.candidate.json.parent-expanded.inline.json` files. Positive audit, raw, child-expanded, and dossier evidence remain retained. Historical failure and pass identities remain recorded. The v648 archive is under `/tmp` and the v667 archive is under `/dev/shm`; both are temporary storage, so copy them to durable storage before the relevant temporary filesystem is retired if their contents must remain available. No source or evidence files were deleted as part of these retirements.

## Verify and restore

Run the following from a POSIX shell. The checks fail closed if an archive is absent or differs from the recorded bytes. Extraction goes into fresh temporary parent directories; archives with a single enclosing directory preserve it, while v579 places four entries directly in the extraction directory. Keep the printed directory paths if you need to find the restored trees later.

```sh
set -eu

v524=/tmp/rpf-retired-v545/v524-original-full-bytes.tar.gz
v547=/tmp/rpf-retired-v572/v547-original-full-bytes.tar.gz
controls=/tmp/manipulations-full-v485/retained-controls/controls.tar.gz

check_archive() {
    archive=$1
    expected_gzip=$2
    expected_tar=$3
    test "$(sha256sum "$archive" | cut -d ' ' -f 1)" = "$expected_gzip"
    test "$(gzip -dc "$archive" | sha256sum | cut -d ' ' -f 1)" = "$expected_tar"
}

check_archive "$v524" e2a1a6e5408f1e9d69ed9a3570f38df7a9252d556fda1cd6aee91db668777c98 4eb6dc103788f4506026419a3ccf5375e6b2e434dd371deb502590946a2abf74
check_archive "$v547" 08e79c8dccbdaf6db260cdb307b02463efab97905caf49d3feef364f82a52e06 ad8cc6d12a2cc4e8ae857bbf98fa827cbb15d1cf624efd4086348cbce8c79e2a
check_archive "$controls" d0142d0194a3938bcea98d5ff8d6c81203f1ffd4d3555a26d16fce0e23f7bcce 2e5023c7d188759d477b9f5b983f6f20fcba41ec98381669c0fea693eefba5f9

v524_restore=$(mktemp -d "${TMPDIR:-/tmp}/rpf-v524-restore.XXXXXX")
v547_restore=$(mktemp -d "${TMPDIR:-/tmp}/rpf-v547-restore.XXXXXX")
controls_restore=$(mktemp -d "${TMPDIR:-/tmp}/rpf-controls-restore.XXXXXX")
tar -xzf "$v524" -C "$v524_restore"
tar -xzf "$v547" -C "$v547_restore"
tar -xzf "$controls" -C "$controls_restore"
printf 'v524 restored under: %s\nv547 restored under: %s\ncontrols restored under: %s\n' "$v524_restore" "$v547_restore" "$controls_restore"
```

For a read-only listing without extraction, use `tar -tzf /path/to/archive`. Extract into a fresh parent directory, especially for v579, whose entries have no enclosing root directory.

## Storage and fixture identity notes

The frozen-fixture check recorded 425 byte-identical immutable fixtures with 2,118,194,040 logical bytes across the matched files. The v514 and v574 logical fixture paths now share inodes. This describes deduplication within the current filesystem; it does not establish independent physical storage or an additional backup copy. The check record is `/tmp/manipulations-v578-frozen-hardlinks.txt`; the associated after-check log is `/tmp/manipulations-v578-frozen-after-check.log`.

Historical failure manifests remain unchanged. Their continued presence records prior outcomes; this supplement does not revise their interpretation or treat a checksum as proof that a historical test succeeded.

V674 relocated the V607 and V641 archive bytes to `/dev/shm/rpf-archive-relocation-v674/` to make room for the isolated native rebuild. Each copy passed byte comparison and SHA256 verification before its original archive file was replaced by a symbolic link. The documented `/tmp/rpf-retired-v607/` and `/tmp/rpf-retired-v641/` paths still resolve to those same archive bytes. Both locations remain temporary storage.

The V707 native build cache at `native/rpf-window/target/` (448 MB logical) was archived to `/dev/shm/rpf-retired-v707/main-native-build-cache.tar.gz`. The archive passed `gzip -t`; its decompressed tar stream was deterministically compared with the source before the exact old cache directory was removed. Archive SHA256: `8264e72a850ab60b33f3e5af0521f0ff935e689619330be0e564c454865d6176`; tar-stream SHA256: `a5eb28a0720f67696021b30e3bc3c5fb315dd1a29d1c851ecbec700ab84ff48b`. The overlay had 7.5 MB available before cleanup and 226 MB afterward (about 219 MB recovered); 448 MB is logical cache size, not physical space recovered. The archive is in temporary `/dev/shm` and is not a durable backup. The fresh isolated native build cache at `/tmp/rpf-native-v673`, canonical native artifacts, provenance, genuine fixtures, and accepted capsules were left untouched.
