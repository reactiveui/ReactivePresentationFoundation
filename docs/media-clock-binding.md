# Forward MediaClock binding — Partial

A non-null `MediaPlayer.Clock` or `MediaElement.Clock` connects its genuine dispatcher-owned clock to the registered provider's source, forward rate, transport and discontinuity/repeat seek requests. Clock state/time comes from RPF leaf timing; player Position stays independently provider-acknowledged. Requested clock time is not reported as seek completion, decoded pixels or audible device time.

Install a real provider explicitly before creating players; see [native media deployment](native-media.md). Automatic SDK registration and native RID packaging remain pending. Control playback through the clock:

```csharp
using System;
using System.Windows.Media;
using System.Windows.Media.Animation;

var timeline = new MediaTimeline(new Uri("file:///absolute/path/clip.mp4"));
var clock = timeline.CreateClock();
clock.Controller!.Pause();
var player = new MediaPlayer { ScrubbingEnabled = true, Clock = clock };
clock.Controller.SeekAlignedToLastTick(
    TimeSpan.FromSeconds(0.5), TimeSeekOrigin.BeginTime);
clock.Controller.Resume();
// Observe provider events and player.Position separately from clock.CurrentTime.
clock.Controller.Pause();
player.Close();
```

The same association is available on `MediaElement.Clock`. Clock authority overrides independent LoadedBehavior/UnloadedBehavior while attached. Explicitly close the control or remove/detach its clock to retire playback; window unload alone does not detach that association.

The binding snapshots/resolves timeline Source and IUriContext.BaseUri, validates the same live dispatcher and supported forward direction, stages subscriptions and replaces ownership after admission. Editing the original URI does not replace the clock's snapshot. Mutable bound ownership prevents freezing or shallow session cloning, including source-less clocks. Weak player/dispatcher links preserve abandonment cleanup.

Accepted opened-generation metadata resolves Automatic natural duration. Explicit Duration remains authoritative for its iteration interval; unknown metadata stays Automatic. Stale/detached/closed callbacks cannot retime a replacement clock. Ordinary ticks do not repeat seeks or unchanged transport/rate commands. Public discontinuities, repeat boundaries and required fill alignment request actual seeks. Unsupported pause/seek capabilities publish terminal failure rather than claimed successful transport.

While bound, player Position/SpeedRatio setters and Play/Pause/Stop reject manual transport with InvalidOperationException. Element Source/Position/SpeedRatio setters and Play/Pause/Stop have the same restriction. Use ClockController. SpeedRatio reads the desired forward request while Position reports actual acknowledgement. RPF also rejects manual player Open during clock ownership. Close and clock Remove detach/retire the binding/session; Element.Clock=null reapplies independent Source policy. Closed independent settings survive retirement. These teardown choices are exercised RPF policies, not complete WPF behavior parity.

CLR Element.Source rejects before assignment. Raw DependencyObject.SetValue(SourceProperty, ...) can encounter callback rejection after the existing layer commit; this feature does not add general DP callback rollback. Failure clears held drawing state before MediaFailed and retains the first callback exception, including reentrant replacement. Delayed first activation avoids an unnecessary seek when the acknowledged position already matches; explicit seeks, repeats and different positions still align.

The [final validation record](validation/media-clock-binding/README.md) preserves 22 fresh strict builds and 18 runs: 841 presentation, 62 media, 148 Skia and 20 viewport cases on each of .NET 8–11, plus 226 SDK cases on .NET 10/11. All 4,736 tests pass with zero warnings/errors/failures/skips and unchanged source/runtime guards. Earlier failures, retries and the fixture-admission regression remain distinct historical evidence.

The [native C# probe](../tools/MediaClockNativeProbe/README.md) validates real video metadata, acknowledged positions/frame PTS, pause/seek/repeat/fill/stop, held leases and owner shutdown, observing actual Linux actor/decoder counts 0 → 1 → 0. The [raster C# probe](../tools/MediaClockRasterProbe/README.md) checks all 4096 decoded RGBA bytes and all 1024 composited pixels per 64×16 raster across six phases. Actual PNGs and raw receipts are linked from validation. Those original .NET 10 Linux headless CPU runs use PresentationCore SHA168b26fe and provider SHAc6890903 with native SHAef1d3f80, built against ffmpeg-sys-next crate 7.1.0. Their historical records remain unchanged and do not certify a different native revision.

The separate [current native validation](validation/native-media-current/README.md) now records a fresh production SHA9944b4d6 library built with ffmpeg-sys-next 7.1.3 and Rust 1.99. The same genuine clock and raster probes passed against those new native bytes with the matching SHA168b26fe/SHAc6890903 managed inputs: acknowledged seek/repeat/fill, retained leases, owner shutdown, actor/decoder counts 0 → 1 → 0 and all six full-pixel raster phases. New raw receipts/PNGs identify that revision separately. This does not establish physical audio slip, device audibility, Windows/macOS, hardware, Rust 1.85 or a performance comparison.

The public .NET 10 reference audit executes no WPF implementation or target members. Findings remain unchanged: MediaPlayer has no missing reference declarations and three extra protected hooks; MediaTimeline/MediaClock have no declared differences; MediaElement lacks OnCreateAutomationPeer and four inherited framework interfaces. The inventory remains 48 Partial/137 Missing/0 Complete across 185 types. Matching metadata does not establish behavior, DP metadata or rendering parity.

GetCanSlip remains false; GetCurrentTimeCore uses logical leaf time. Physical audio slip, audible/device timing, reverse/AutoReverse transport, synchronized clock trees and Storyboard media remain unsupported. AutoReverse rejects before retiring valid old ownership. Physical audio devices/waveforms, visible desktop presentation, hardware acceleration, Windows/macOS/mobile execution, automatic SDK provider/RID distribution and full WPF/benchmark parity remain unverified. The implementation used public reference metadata/XML/API documentation and independently authored contracts, without Microsoft implementation bodies or guide code.
