# Native media C# CLI — actual Linux replacement gates

The [BCL-only C# tool](../../../tools/NativeMediaProbe/README.md) replaces four executable Python native-media helpers. Root compiled the actual standalone .NET 10 project with latest/Recommended SDK analysis and warnings-as-errors: the final strict footer records zero warnings and errors. The receipt freezes exact executed sources, tool/runtime inputs, command roles and raw outputs. This is Linux x64/native FFmpeg validation on approved old-built libraries; later native dependency/source updates require separate gates.

| Actual gate | Result and scope |
| --- | --- |
| Production correctness | Passed real FFmpeg color/alpha/BT.709, transport/pause/seek/replay/generation, owner-thread/foreign lease, independent held pixels, corrupt input, backpressure and 100 cancel/release race checks; process threads 7→7 |
| Old custom-budget stall | Passed expected accepted Playing with zero replacements/Ended after initial client leases were released |
| Old custom-budget error expectation | Correctly failed with exit one when the old runtime reported Opened; this is the meaningful negative regression |
| Revised custom-budget rejection | Passed real asynchronous two-frame error before Opened or pixels |
| Old and revised default progress | Both passed replacements, genuine Ended, independent held marker and sampled retained-byte cap; both observed 99,532,800-byte peak |
| C# correctness-fixture generation | Passed through actual `/usr/bin/ffmpeg`; raw RGBA, limited709 and corrupt bytes matched prior genuine fixtures exactly |
| Managed/native hook diagnostic | Managed runtime mutation reported 80, while native libc still observed unset on this host |
| Repaired instrumented preview | Passed all normal checks/races, then real child startup managed/native 80; 17 actual late sequences and 17 unique CRCs, progressing PTS, final frame and Ended/drop assertions |
| Whole-scenario perf protocol | Six actual FFV1/H.264 resolution cases passed with exit zero and empty stderr; one player/one decoder thread per case |
| Fresh traversal protocol | Eighteen independent FFV1/H.264 × 720p/1080p/4K × 1/2/4-thread child cases passed with every exit zero and empty stderr; one repeat |

The actual old native library was SHA256 `000410dc318337555981d2a46af892eb18948e57048e577d3d21194b44fdb992`; the revised minimum-budget production library was `ef1d3f80049c312448f3dab620da12f3dcffb338c4ea91e8affe74187bde1007`; the genuine instrumentation-only library was `99aca417e2607a1fbe0260fbb4b86ed8f93acbd6700fc32c06279ae580041a29`. Command identity records contain exact fixture hashes and actual capability/header/FFmpeg version fields. The binary files and generated video are not published here. Updated ffmpeg-sys, wgpu or pollster manifests do not change which libraries these records exercised.

The resolved hook failure is preserved: the earlier instrumented stderr failed the original preview minimum, while the actual environment diagnostic independently showed managed/native runtime delivery differed. The repair supplies 80 through a genuine new process startup environment; final stderr records actual managed/native 80 and final stdout records the real 17/17 result. Every preview assertion remains; no synthetic pixels, delay-dependent fake output or relaxed minimum was introduced. The first fixture-generation failure records a nonexistent FFmpeg prerequisite path; the successful corrected generator record uses the actual executable. Neither failed attempt is reported as success.

Device audio was genuinely unavailable. Correctness/instrumented stderr includes actual ALSA absence and expected FFmpeg diagnostics from invalid/open-cancel races. Zero-warning/error applies to strict compilation; it is **not** a warning-free native runtime claim. Audio streams, audibility, loopback, A/V synchronization, Windows/macOS execution and managed rendering/display behavior are not established.

The six perf rows and eighteen traversal receipt are complete raw descriptive observations and functional CLI/protocol gates. Root reports no concurrent compiler or competing measurement during these two runs. They have one repetition and include C# CLI/CLR/sampler overhead. They establish no statistical ranking, policy change, display FPS, latency improvement, Python/C# parity, hardware or WPF performance result. Earlier Python twelve-scenario and eighteen-traversal numerical records remain byte unchanged with their original native/source attribution.

The historical path map preserves the exact old helper bytes only as non-executable `.py.txt` evidence, because earlier publication/budget/traversal manifests guard those source hashes. The prior manifests are not rehashed or rewritten. Active probe/generator commands use C# and Rust and need no Python. Raw execution records retain their original absolute artifact paths, so the receipt supplies published-path mappings without altering those records.
