# Next current-value engine increment

This is a read-only design grounded in native matrix294 and the current implementation. No engine correction or complete parity is claimed here. Keep captured-metadata dispatch292 and the public value-source API293 as separate follow-ups.

## Accepted entries and preparation

Introduce private composition in `DependencyObject.EffectiveEntries.cs`: an accepted effective entry with raw source identity/priority, optional genuine current modifier, optional coercion modifier and effective cache; a lexical mutation candidate owns admission and preparation independently of the accepted entry. Preserve `_localValues` as actual raw assignments. Avoid further conflating accepted state with `CurrentValueStorage` request reservations.

Admit writability/thread/mutability once before callback-bearing preparation. Capture the existing accepted entry without initializing and coercing a metadata default merely to prepare a write. Validate the proposal, resolve its base, evaluate animation, coerce once, validate the result, then compare. Build replacement composition before retiring any accepted owner. Commit entry/raw-expression source/Core storage at a callback-free acceptance boundary, then publish. Failure or UnsetValue before acceptance must leave the old accepted entry intact, subject to actual nested accepted mutations; never restore an old dictionary wholesale or revive a retired request.

Remove the pre-coercion `IsUnmodifiedDefaultCurrent` exit. Equal-default and equal-local requests still execute metadata coercion once; only the resulting accepted composition decides whether a modifier is necessary.

## Modifier semantics

- Identity-coerced distinct current input retains a genuine current modifier, and recoercion uses that current input.
- A distinct coercion result replaces current ownership with coercion ownership. Recoercion uses its preserved raw base/reference, not the discarded current proposal or old coercion output.
- Equal raw/default or local identity results remove unnecessary modifiers according to the native matrix.
- Preserve real physical base references, raw expression ownership, hidden lower-layer priority certificates and noncaching deferred reads. Do not derive source flags from projected strings or manufacture raw local slots.
- Adapt local enumeration, clone/freeze selection and deferred/physical publication to the same accepted composition.

## Admission versus delivery

Separate generic candidate preparation from accepted notification delivery in `Publications.cs`. A nested mutation during the outer generic coercer must not permanently cancel that outer admitted candidate: native permits it to accept afterward. A nested accepted write during postacceptance notification must still stop stale delivery. Use distinct real lifetimes; do not clear sticky invalidation or reuse retired request identities.

Freeze inside a coercer freezes the then-selected graph, while the already admitted operation can complete with its returned mutable child. Only that live admitted candidate receives completion authority; later mutations remain sealed. Update frozen effective snapshots as part of acceptance, rather than changing only Core storage.

## Confirmed hazards

- `InitializeStorage` currently coerces a separate default before the candidate.
- `ActivateCurrentValue` retires previous ownership before candidate coercion succeeds.
- `ReadCurrentValueBase` returns a proposal even after distinct coercion consumed current ownership.
- Request identity, accepted ownership and mutability are mixed by `IsCurrentValueRequest`.
- Frozen normalization can retire a candidate still preparing.
- Publication invalidation currently conflates coercer preparation with notification delivery.

Application equality, deferred projections, coercion, child validation and source resolution are callback boundaries. Recheck the applicable lexical/source authority after each; perform actual entry replacement and retirement without application callbacks.

## Required acceptance evidence

Run the entire native64 matrix with coercer counts and local projection, equal-default/local cases, distinct-coercion raw-base recoercion, and identity-current persistence. Add all four outer setter/inner setter coercer-reentry combinations; throwing/UnsetValue coercion with prior accepted entries and nested writes; freeze-inside-coercer with old graph and mutable requested child; expression and hidden lower-style owner preservation; and physical identity/distinct coercion with retained lazy arguments. Reassess earlier test assumptions against native controls instead of preserving an incorrect protocol for a green suite.

Use strict builds and TUnit assertions, producer/consumer identity checks, both Windows/Fedora targets and scoped Native AOT execution. No new public or protected API is needed.
