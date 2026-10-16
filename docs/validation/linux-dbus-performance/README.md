# Independent Linux D-Bus allocation and lifetime observations

Actual .NET 10.0.12 on Linux, frozen RPF.Linux.DBus 0.1.0-dbus.1 implementation SHA256 85f6a9704f9a52157afba1ff90c5612ccd78b815cfa9787453271e6fb51490f2, Tmds.DBus.Protocol 0.95.1 net9 asset SHA256 6a80ba07449d57a9f050d06bf4c94172f4670a685d4d30e0effeeb049a2676f8. Loaded paths AND hashes are asserted before either probe. Probe binaries and managed dependencies are independent regular files; no borrowed destination was overwritten. Product source and actual binary guards are included.

## Real-bus bounded allocation/throughput sample

One new owned dbus-daemon and SAME connected transport for both paths. The direct mature-library public message writer/CallMethodAsync/string reader implements the same GetId request as the wrapper; no remote stub. Establishment, expected response, 128 warmup calls PER path, probe async frame and counter initialization precede measured samples. Three pairs alternate order; each row performs 256 sequential real calls and verifies every daemon ID. All 1,536 measured calls matched. Both actual process exits are zero.

Because continuations and receive processing switch threads, allocation uses precise PROCESS-total counters, not an invalid per-thread subtraction. It includes background/socket/timer/GC noise. Direct path observed 736.34375–741.8125 B/op; wrapper 733.0625–742.90625 B/op. Escaped positive 4,096-byte array observed 4,120 B/op. The sample supports similar observed allocation, not exact zero wrapper overhead. No cancellation token is supplied in these request samples; cancellable-wait adapter cost is outside their scope.

Diagnostic sequential latency: direct 73.46–90.79 microseconds/call, wrapper 72.40–341.20 microseconds/call; the last wrapper row is an obvious scheduling/noise outlier. No timing ranking, speedup, production throughput guarantee, or CPU neutrality conclusion follows. No further microbenchmark loops were performed.

## Physical lifetime observations

A separate owned daemon, real subscriber/publisher connections, and three real matching NameOwnerChanged callbacks establish positive subscription use (one each). Same-receiver GetId supplies a protocol dispatch barrier. Allocation helpers return before weak observations. Target and 4,096-byte callback payload references remain alive for the active watch; disposed and canceled watches release both. Their returned handles, cancellation sources, subscriber and publisher are deliberately held strongly alive through collection.

Sixteen fresh sessions in two batches connect, perform GetId, cancel their establishment token AFTER successful handoff, verify another real GetId, obtain disconnect task before Dispose, dispose, and await disconnection. All 16 wrapper and underlying protocol weak references became dead while all 16 canceled factory CTS objects remained strongly held. Two bounded collection attempts sufficed. These are bounded retention observations, not a universal leak-freedom proof.

Probe cleanup disposes its active watch, connections and token sources and kills ONLY each daemon it launched. Temporary names/socket paths belong only to these isolated daemons. No existing session/system bus was contacted, no user service activated, and no accessibility provider/native WPF/Browser claim is made.

## Source review

Factory awaits and cancellation-registration disposal use ConfigureAwait(false); the registration ends BEFORE final cancellation check and ownership handoff. There is no static address/connection cache. Default-token requests return the original library task; cancellation cancels waiting, not transmitted remote execution, and late faults are observed. Watch handler/registration/token state is detached under a private gate; external protocol disposal and user callback invocation happen outside it. Cancellation unregister is nonblocking. Successful watch attachment transfers task ownership before later cleanup. Explicit context only, null means protocol dispatch. Already in-flight callbacks may finish during removal. Borrowed ProtocolConnection shares the wrapper's ownership lifetime. No new source blocker found; functional GUI/cancellation/disconnect coverage is separately owned by the independent functional worker.

## Build/provenance and limitations

Probe is a small standalone C# net10 diagnostic with standard SDK analyzers, warnings-as-errors; it is not a permanent normal repository product/test build. Build001 was a probe compile error because RequestNameAsync returns Task (void result), not Task<T>; the exact first source and failure are retained. The only correction removes `_ =` from that awaited call. Build002 passed 0 warnings/0 errors in 2.76 seconds. No product source or behavior was changed by this worker.

The source is after the transport proposal, not a before-edit-frozen performance actor. Runtime raw reports, exact selected sources, first compile failure, strict success and before/post runtime guards are included. Original raw reports are immutable. Original output stage: /dev/shm/rpf-dbus-performance. Both source and binary ledgers use absolute paths. Run SHA256 manifests from any directory; READY is delivery-relative.
