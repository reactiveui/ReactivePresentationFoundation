# CachedBitmap source lifecycle

## WPF 11 comparisons

Windows x64, Windows Desktop 11.0.0 with roll-forward disabled. A loopback HTTP server withheld a 3 by 2 transparent PNG until caches could be constructed around a downloading BitmapImage. A second run sent an invalid payload. None, OnDemand and OnLoad produced a 1 by 1 Pbgra32 placeholder, reported IsDownloading false, allowed freezing, and forwarded progress. After success all three caches, their clones and frozen copies reported width 3 and Bgra32. Each observed cache forwarded completion once. The failure run forwarded failure once and retained the placeholder. Neither run reported a cache Changed event.

CachedBitmapDownloadTests exercises the same lifecycle with a deterministic source. It checks width inside the completion callback, clone and frozen-copy results, preservation of progress and failure arguments, and detachment after terminal events. The download link holds a weak target. Only a source that reports a download in progress at construction or cloning needs these subscriptions. A cache that itself masks the downloading state is outside this test.

For the writeable source comparison a 1 by 1 BGRA bitmap began with blue byte 1. The test created the cache and copies, then wrote 8 and finally 9. None followed writes through the original, clone and frozen copy on the owner thread. OnLoad held the initial pixels. OnDemand captured 8 on the first pixel read and kept 8 after the next write. Reading width, height or format, cloning or freezing before the first write left the original cache deferred. An earlier CopyPixels captured 1 instead. These probes cover single-pixel updates. They do not establish WIC tile boundaries, cross-thread source access, or arbitrary color profile conversions.

## Pending download benchmark

CachedBitmapDownloadBenchmarks.Publish measures cache creation and completion for a source replacing a one-pixel placeholder with a 128-pixel row. The driver checked that the old cache still returned width 1 and the changed cache returned 128. The Windows x64 Release comparison used the same in-process BenchmarkDotNet executable and dependencies on both sides with six warmups and 18 measurement iterations targeting 300 ms. The baseline used PresentationCore from 963d4219. The error column is the half-width of the 99.9% confidence interval.

| Runtime | Caches | Baseline ns | With forwarding ns |
| --- | ---: | ---: | ---: |
| .NET 10 | 1 | 516.6 ± 106.5 | 821.1 ± 104.5 |
| .NET 10 | 16 | 4,032.1 ± 159.3 | 9,099.0 ± 885.7 |
| .NET 11 | 1 | 341.9 ± 6.48 | 720.5 ± 56.88 |
| .NET 11 | 16 | 3,213.6 ± 273.3 | 9,167.0 ± 833.5 |

Forwarding and rebuilding cost more for both sizes. Intervals do not overlap. Concurrent host activity limits precision. These measurements preceded the additional writeable-source change and exclude network transport and decoding.

Separate Windows EventPipe sampled-thread and GcVerbose runs each published 18,000 sources with 16 caches. Baseline and changed counts of samples with a System.Windows frame and samples with such a leaf were 87/6 and 53/4 on .NET 10, 116/4 and 337/10 on .NET 11. These short thread samples include startup and cannot rank CPU bottlenecks. The allocation traces sampled 8.74 MB and 8.85 MB of BitmapDownloadLink at CachedBitmap.ObserveDownload on .NET 10 and 11 respectively. Progress handlers in SetSource accounted for 8.74 MB and 7.04 MB. Each pending cache needs independent lifetime tracking and completion. The first version created delegates again when detaching, including 10.87 MB sampled for progress alone on .NET 10. The final link reuses each registered delegate on removal. Per-target weak subscriptions keep the source from retaining abandoned caches. The event dictionaries and snapshots still allocate. Sampling cannot prove zero allocation.
