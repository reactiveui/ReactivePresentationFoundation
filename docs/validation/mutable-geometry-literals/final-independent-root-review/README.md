# Independent final geometry replay

The orchestrator replayed the unchanged WPF-reference fixture against the final additive-Deconstruct runtime. All nine selected cases passed with marker 31. The [command](replay.sh.txt) and [observations](all-observations.json) are retained. Three live product sources, three frozen snapshots, all 16 files in this isolated host closure and the genuine fixture passed before/after SHA-256 checks. The frozen product manifest is `65c07a23fa9871eb2fd364fae42c80fbce137a605f4cd9afccca377e549bb6c0`.

Construction and mutable-update intervals still allocate zero managed bytes for 8,192 values, and the boxing control allocates 393,216 bytes. Each struct remains 32 bytes and reference-free. These are executed Linux x64/.NET 10 observations.

The unchanged legacy RPF fixture now successfully calls both additive Deconstruct methods. Its init-setter call still throws MissingMethodException because canonical WPF setters have an ordinary signature. [Legacy replay](replay-legacy.sh.txt) checks all 15 files in that separate isolated runtime before/after execution; [fixture identities](legacy/fixture-identities.sha256) confirm the same old fixture binary was used before, during the withdrawn candidate and after the correction.

These tests establish the selected literal-value API and additive compatibility behavior. They do not establish complete Border rendering, automatic layout invalidation, converters, formatting, native Windows/macOS execution or WPF private layout details. Full local consumer and raster gates are recorded with the feature separately.

The independent [raster replay](replay-raster.sh.txt) also passes its one selected Skia case with no skips: copied padding moves the red child, and an edited uniform radius changes the corner pixels. All 128 files in that runtime, including native assets, and all ten live/frozen candidate source/test/example files pass before/after guards. The test performs explicit layout invalidation; it does not test the automatic invalidation path.
