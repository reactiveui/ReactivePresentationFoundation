# Portable media foundation

The portable runtime provides the WPF-shaped `Duration` value/converter and
independent media lifecycle contracts in `RPF.Media`, together with partial
`MediaPlayer`/`MediaElement` controls and independent `MediaTimeline`/`MediaClock`
leaf timing. The [desktop media control guide](media-controls.md) describes
transport, URI, retained drawing and compiler behavior. Automatic SDK native
provider registration and RID packaging remain pending; these controls do not
yet establish SDK-only playback or synchronized clock-driven transport.

## Duration

`Duration` distinguishes `Automatic`, a nonnegative `TimeSpan`, and `Forever`.
Its constructors, comparisons, arithmetic and conversion surface follow public
WPF reference metadata. The converter supports the reserved names and time-span
text. These values are independent of a decoder or audio device.

## Provider ownership

`IMediaProvider` opens an `IMediaSession` with explicit resource budgets and a
cancellation token. A session publishes lifecycle records and snapshots and
accepts transport commands. The controller serializes presentation callbacks
through its owning dispatcher. The default provider reports unavailable playback
until a real implementation is installed.

Every opened source receives a process-wide positive generation identifier.
Identifiers are never reused across controller replacement. Stale callbacks and
frames are rejected, and identifier exhaustion preserves an existing source.
Close uses the reserved closed generation and can still reclaim resources.

Cancellation begins before provider opening. Disposal releases the provider
before disposing its cancellation source and waits for active cancellation
callbacks to finish. Finalizer abandonment invalidates publication immediately
and queues teardown; it executes no cancellation callback on the finalizer thread.

## Frames and bounded delivery

Frames use retained leases with validated dimensions, stride, byte length and
format. The managed controller retains one current frame and coalesces dispatcher
notification work. Replacing or closing a source releases its own frame reference;
a separately retained renderer lease remains valid until released.

The provider contract supplies top-down RGBA8 frames with straight alpha. This is
distinct from a premultiplied Skia image or the viewport provider's BGRA format.
Providers must implement their advertised formats and limits. Decoder surfaces,
native allocations, audio devices and GPU transfers need separate measurements;
managed lifecycle tests do not establish their performance or correctness.

Sessions retain their event stream after end-of-media so replay remains possible.
End notification is delivered once per traversal. Command acknowledgement and
generation checks protect replay and asynchronous source replacement.

The owning dispatcher closes controllers when shutdown begins. Its
[shutdown events](dispatcher-shutdown.md) reject new work before notifying owners
and finish cleanup even when a handler throws.

## Verification and remaining work

The current managed gate passes 34 media foundation/control tests and 137 Skia
tests on each of .NET 8–11, with zero skips. The SDK/compiler project passes
200 tests on each of its intentionally configured .NET 10/11 targets, also with
zero skips; no SDK .NET 8/9 result is claimed. The shared presentation foundation passes all 794 tests per runtime on
.NET 8–11, with zero skips. Media fixtures
cover source replacement, replay, retained frames, stale callbacks, generation
exhaustion, delayed disposal and cancellation/finalizer races.

Native SDK provider registration, physical device audio, application rendering,
synchronized clock transport, additional protocols and platform deployment
remain separate gates.
These foundation results do not establish Windows/macOS execution, complete WPF
media compatibility or a performance comparison with Microsoft WPF.
