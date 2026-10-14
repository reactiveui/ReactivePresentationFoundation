# Fresh Linux packaged SDK validation

`receipt.json` records the actual `.132` packaged sample run on Linux X11 under Xvfb `:102`. The native package source was genuine Git baseline `d2dee01a4a0b3a2f81f9ae2dee4faeb3445910b8` with the four native Linux dispatch overlays. Package creation and its source provenance remain in `/tmp/rpf-linux-dispatch-package-git-execution/receipt.json`.

The isolated consumer built with `-warnaserror -p:RPFProgressValidation=true`, without replacing native output files. Both the consumer and freshly compiled pure C# pixel validator built with zero warnings and zero errors. The actual SDK output directory was `/tmp/rpf-native-sdk-consumer/SDKConsumer/bin/Release/net10.0/linux-x64`.

The unchanged generated reusable view ran through `SDKConsumer.RpfApplicationLauncher.Main`. Timed XTest press/release gestures reached both original button handlers once. The generated entry point returned zero. Loaded, Unloaded, and Closed each occurred once; all eleven observed events ran on owner thread 1. Shutdown left the host closed, views unloaded, observer timer stopped, dispatcher shutdown complete, and no application windows. The runtime mapped the optimized `librpf_window.so` with SHA256 `42ed8035f1ca1f010214070de0da3dfd33dc9f7d0620fa76a28efc6d910d5713`.

`native-execution/` contains the three original unedited `import -window` captures and their public state snapshots. `pixel-report.json` passes both progress tracks in all three phases: color, contiguous occupancy, expected width, and bounds, with no foreground pixels outside the two track interiors. The pure C# validator loaded the same managed and native Skia bytes as the packaged consumer. Its 287 source/runtime/package/helper guards matched before and after; `final-byte-guard-recheck.exit-code.txt` independently records a successful batch SHA256 recheck. The native consumer checked 278 guards before construction observation and again after shutdown.

`pixel-source-drift-negative-report.json` preserves the minimal negative: an intentionally wrong expected native byte guard caused exit 1 before any image checks. The native library itself was unchanged. Existing published constructor-Current negative evidence was preserved and was not rerun.

`source/` keeps small copies of the executed fixture sources, project files, generated launcher/view, and orchestration. `source-copy-map.json` records their actual execution paths and verifies byte equality. `source/orchestration/run-pixel-validation.sh` records the current emitted consumer path and exact Skia hash parameters passed to the pixel project.

This is X11/Xvfb proof with virtual OS input. It does not establish physical hardware input, Wayland, other operating systems, FPS/throughput, full WPF behavior, or a six-RID distribution. The geometry native library was copied and guarded but was not mapped by this sample.
