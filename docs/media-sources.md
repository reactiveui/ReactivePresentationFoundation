# Media sources

`MediaElement.Source`, `MediaPlayer.Open` and a `MediaTimeline` source under a `MediaClock` all resolve their URI the way WPF's media player state does (`MediaPlayerState.OpenMedia`) before the provider sees it.

## Resolution

| Source | Result |
| --- | --- |
| Relative URI | `MediaElement` first combines it with its `IUriContext.BaseUri`, unless that base is a pack URI: WPF ignores pack bases for media, so does RPF. A relative source that is still relative is resolved against the application directory (`AppContext.BaseDirectory`). `MediaPlayer.Open` resolves it against the application directory. Neither throws for a missing base. |
| `pack://siteoforigin:,,,/path` | The file `path` below the application directory, which is the site of origin of a standalone application. |
| `pack://application:,,,/...` (resource or content) | Not playable, as in WPF: `MediaFailed` is raised with a `NotSupportedException` ("Only site-of-origin pack URIs are supported for media."). Open itself does not throw and the provider is never called. Use a site-of-origin URI or a relative path for loose content files. |
| `file:` | Passed on. UNC paths (`file://server/share/...`) work on Windows only; other hosts than loopback are rejected on Linux and macOS. |
| `http:` and `https:` | Passed on. The FFmpeg provider downloads them itself (below). |
| Any other scheme | Passed on to the provider; the FFmpeg provider fails with a `NotSupportedException` through `MediaFailed`. |

`MediaPlayer.Source` returns the URI as it was given to `Open`. Resolution happens when the source opens, so every failure arrives through `MediaFailed`, not from the property setter or from `Open`.

WPF refuses `http`/`https` media for Internet-zone hosts when the default credentials would be sent. RPF never sends default credentials, and the provider rejects URIs with user information, so the zone check does not apply.

## Provider contract

`MediaOpenRequest.Source` is always the resolved absolute URI. A provider may serve any scheme it supports and fail the rest. `MediaPlaybackController.Open` performs the resolution on its open pipeline, so `MediaPlayer.Open`, `MediaElement` and clocked `MediaTimeline` sources share it.

## Network sources in the FFmpeg provider

`FFmpegMediaProvider` serves `http` and `https` through a managed download rather than FFmpeg's own protocols, so it works with any FFmpeg build and keeps the file-only protocol whitelist:

- One shared `HttpClient` (no cookies, no default credentials, redirects limited to five) fetches the source with `Range` requests and feeds FFmpeg through `avio_alloc_context` callbacks (`[UnmanagedCallersOnly]` function pointers, no marshalled delegates).
- If the server answers `206 Partial Content`, or `200` with `Accept-Ranges: bytes` and a `Content-Length`, the source is seekable: a seek drops the response and the next read requests `bytes=<position>-`. Otherwise the source streams from the front and cannot seek.
- Closing or replacing the source advances the session epoch; a blocked connect or read notices within 100 ms, cancels the request and returns FFmpeg's exit error.
- A read that waits longer than 250 ms sets the buffering flag, which the player publishes as `BufferingStarted`, `IsBuffering` and, when the wait ends, `BufferingEnded`. `DownloadProgress` is the furthest byte received divided by the length when the length is known. `BufferingProgress` stays 0.
- A failure to connect, a non-success status or a read error fails the source with an `InvalidOperationException` through `MediaFailed`; the address is not included in the message.

Not done: streams as sources, proxy or credential configuration, `ftp`/`mms`/`rtsp`, caching to disk.

## Clocks and failures

A relative `MediaTimeline.Source` without a `BaseUri` under a clock resolves against the application directory as `MediaPlayer.Open` does (a test covers it), and a source that the provider cannot find (for example a missing file) raises `MediaFailed` with the exception of the provider; the player then opens the next source.

## Playback verification

The engine now accepts the HTTP and HTTPS addresses resolved by the provider, alongside fully qualified paths. The provider rejects URI credentials, and the packet check rejects embedded NULs, relative paths and unsupported schemes. Previously direct network decoder tests passed while the player failed before opening an HTTP stream.

MediaClockAdvancesWithDecodedVideo creates an ASF video with FFmpeg, adds a timed TEXT command and plays it through MediaPlayer under a MediaTimeline, both locally and over loopback HTTP. It observes the decoded width, playback position, clock advancement and a single caption. The Windows and Fedora runs passed. HTTPS admission has packet coverage. The loopback test does not perform a TLS exchange or play audio. See [source admission measurements](../benchmarks/RPF.Media.Benchmarks/README.md).
