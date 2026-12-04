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

Two probes (a native one and a raster one) validated real video metadata, acknowledged positions, pause/seek/repeat/fill/stop, held leases and owner shutdown, and checked decoded and composited pixels. They were removed with the Rust media engine and the receipts below are history. Actual PNGs and raw receipts are linked from validation. Those original .NET 10 Linux headless CPU runs use PresentationCore SHA168b26fe and provider SHAc6890903 with native SHAef1d3f80, built against ffmpeg-sys-next crate 7.1.0. Their historical records remain unchanged and do not certify a different native revision.

The separate [current native validation](validation/native-media-current/README.md) now records a fresh production SHA9944b4d6 library built with ffmpeg-sys-next 7.1.3 and Rust 1.99. The same genuine clock and raster probes passed against those new native bytes with the matching SHA168b26fe/SHAc6890903 managed inputs: acknowledged seek/repeat/fill, retained leases, owner shutdown, actor/decoder counts 0 → 1 → 0 and all six full-pixel raster phases. New raw receipts/PNGs identify that revision separately. This does not establish physical audio slip, device audibility, Windows/macOS, hardware, Rust 1.85 or a performance comparison.

The public .NET 10 reference audit executes no WPF implementation or target members. Findings remain unchanged: MediaPlayer has no missing reference declarations and three extra protected hooks; MediaTimeline/MediaClock have no declared differences; MediaElement lacks OnCreateAutomationPeer and four inherited framework interfaces. The inventory remains 48 Partial/137 Missing/0 Complete across 185 types. Matching metadata does not establish behavior, DP metadata or rendering parity.

## Slip and provider events

`MediaClock.GetCanSlip` is true. The clock follows the position of the media player as WPF's `Clock.ComputeSyncSlip` does: at each tick it advances by the progress of the player position, divided by the speed ratio, and not by the elapsed wall time. A player that has not moved (or moved backwards) holds the clock, and a buffering player holds it as well. Providers publish snapshots about every 50 ms, so the binding extrapolates the position between two snapshots at the requested speed while the media plays and does not buffer. A seek or a new traversal restarts the follow from the new position. `GetCurrentTimeCore` returns the player position while a player is bound and ready; unlike WPF, which has no tolerance either, RPF adds none. Synchronized clock trees (`SlipBehavior.Slip` containers) are as before. Synchronized clock trees (`SlipBehavior.Slip` containers) are as before.

As in WPF (`Clock.BuildClockSubTreeFromTimeline`), a clock that can slip is checked when its clock tree is built, when it is the root or its timeline has a `BeginTime`, and its resolved duration is not zero. `NotSupportedException` ("CanSlip is supported only on timelines without AutoReverse, AccelerationRatio, or DecelerationRatio.") is thrown when its own timeline has `AutoReverse`, `AccelerationRatio` or `DecelerationRatio`, and `InvalidOperationException` ("Clocks with CanSlip cannot have parents or ancestors with AutoReverse, AccelerationRatio, or DecelerationRatio.") when a parent timeline has one of them. So an auto-reversing media timeline is rejected and there is no reverse playback.

`MediaPlayer.BufferingStarted`, `BufferingEnded`, `IsBuffering`, `BufferingProgress` and `DownloadProgress` come from the snapshots of the provider. `MediaPlayer.ScriptCommand` (and the `MediaElement` relay) is raised for a new provider record, `MediaEventKind.ScriptCommand` with `MediaEvent.ScriptCommandType` and `ScriptCommandParameter` (RPF.Media types). The FFmpeg provider reads the Script Command Object of the ASF header in managed code (`AsfScriptCommandReader`), for local files and for `http` and `https` sources (only the header is read, up to 16 MiB). Commands are ordered by time and reported once as the playback position passes their time; a seek repositions without reporting the commands it jumps over, and nothing is reported while the media is paused. Containers other than ASF have no script commands, as in WPF.

Physical audio devices/waveforms, visible desktop presentation, hardware acceleration, Windows/macOS/mobile execution, automatic SDK provider/RID distribution and full WPF/benchmark parity remain unverified. The implementation used public reference metadata/XML/API documentation and independently authored contracts, without Microsoft implementation bodies or guide code.

Verified on Linux. Not verified on Windows or macOS.
