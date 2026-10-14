# Deferred actor wait ownership

Source-only overlay atop actor SHA-256 `4da0b42aeb6c7720235192adce7d348da03a583c33044fd4624e0b7569b46c15`. The only source change is a field-scoped CA2213 suppression on `_wake`, with the actual release paths named in its justification. No behavior, cancellation fence, failure reporting, session lifetime, or native code changes.

The ownership gate serializes admission, wake signaling, and wait-handle release. `DisposeAsync` releases the wait when the actor is idle after the cancellation phase completes. An active actor retains the wait until `SnapshotTurn` observes an empty session registry and completed cancellation, then releases it under the same gate. Disposing from the caller before this point would race the actor's `WaitOne` and prevent its required cleanup turns. Repeated shutdown awaits the same completion. An idle non-shutdown actor retains the wait for future registration.

Actual parent execution evidence is the preceding strict NET10 build: zero warnings, one CA2213 error, 33.51 seconds. This stage has not been compiled or executed. Parent must admit only against the exact original hash and run the strict build and retirement checks. A native operation that never returns can still prevent draining; this annotation does not claim forced native termination.

The pre-base shown-host probe stage is separate and untouched by this overlay.
