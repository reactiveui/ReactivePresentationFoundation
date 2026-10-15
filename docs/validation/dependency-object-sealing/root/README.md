# Current sealed-state integration

Parent `45a514ca12f2056af776cbd9776a2cf9fc61fcf8` includes the descriptor, canonical serialization hook, named arguments, nullable contracts, namescopes, binding/resources and dispatcher lifetime. The new property is merged around the existing descriptor getter; none of those declarations is replaced.

WindowsBase, its facade and PresentationFramework build strictly with zero warnings/errors. Actual WB is `af37ceb9b39164c2409798309de5eede07cf10e37913b330a98aeefcecc74b2c`; PF is `77ecc60f2db48d8fbb761193e025a18605079037a0ae0340d0e3312bdc6b812f`; the facade is `0b09f142586d69c765adc5cc7567a49d865cbaaeff39e66591e66b987070d264`. The other three families are retained unchanged. All 18 actual DLL/PDB/XML files and 517 product source/project inputs retain their hashes after the gates.

| Linux actor | Compilation | Passed | Failed / skipped |
| --- | --- | ---: | ---: |
| WindowsBase | Fresh strict build, seven new sealed-state cases | 169 | 0 / 0 |
| Presentation | Retained current serialization actor | 1,488 | 0 / 0 |
| Skia rendering | Retained current renderer actor | 159 | 0 / 0 |
| **Total** | | **1,816** | **0 / 0** |

The seven new cases exercise real mutable/frozen/base status, clone variants, rejected writes, foreign readers, checking/reentry, child/parent publication and failure after child publication. The current WB actor includes the previous descriptor and serialization tests. Historical worker's fresh159 actor omitted the separately staged A test source and replayed its156 actor separately; those are not the current combined count.

The unchanged shared caller builds through the actual RPF SDK with zero warnings/errors in 7.52 seconds. Independent private-runtime checks execute the frozen genuine caller and this fresh SDK binary, five entries each. Canonical getter/property metadata and selected noncompiler attributes match the pinned public reference. The current source review preserves 170 existing DO body/initializer entries, 64 Freezable entries and all 12 declared DO instance fields. Historical worker body counts are separate.

The implementation adds one internal virtual state query and one Freezable override. The public getter remains nonvirtual/get-only and external subclasses cannot override the internal authority. It reuses the existing completed freeze publication token, with no new field or separate status flag. Existing freeze, clone and mutation bodies are unchanged.

Frozen same-thread measurements show ordinary DO construction120 B, warmed GetValue0 B and mutable/frozen status0 B; the positive allocation control is4120 B. No CPU, collection-count or native WPF speed claim is made.

All staged runtime hashes pass. Immutable retained runtime dependencies are hardlinked from prior frozen artifacts, with generated outputs excluded and all candidate products copied separately. Logs, numeric exits, actor/source/product hashes and TRX counters/hashes are published here; full runtimes and reports remain ignored artifacts. The worker payload manifest is rooted at the repository, so verify `SHA256SUMS` from the repository root.

This exposes the actual status of current dependency objects and Freezable implementations. Additional internal sealing producers must supply their state as those WPF hierarchies are migrated. No native Windows/macOS or complete property-system compatibility is certified by this slice.
