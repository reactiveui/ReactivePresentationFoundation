# Next current-value engine increment

This increment implements private accepted entries and separate lexical preparation, grounded in native matrix294 and the independent reentry controls. Integration is still in progress; this document is not a complete parity claim. Keep captured-metadata dispatch292 and the public value-source API293 as explicit follow-ups.

## Accepted entries and preparation

Introduce private composition in `DependencyObject.EffectiveEntries.cs`: an accepted effective entry with raw source identity/priority, optional genuine current modifier, optional coercion modifier and effective cache; a lexical mutation candidate owns admission and preparation independently of the accepted entry. Preserve `_localValues` as actual raw assignments. Avoid further conflating accepted state with `CurrentValueStorage` request reservations.

Admit writability/thread/mutability once before callback-bearing preparation. Capture the accepted raw source and previous effective value after successful validation and before coercion. Build replacement composition before retiring any accepted owner. Commit entry/raw-expression source/Core storage at a callback-free acceptance boundary, then publish. A thrown coercer leaves the actually accepted nested state intact. A coercer returning UnsetValue instead accepts the captured pre-coercer effective value with the admitted raw source; it is not equivalent to throwing. Never restore an old dictionary wholesale or revive a retired request.

Remove the pre-coercion `IsUnmodifiedDefaultCurrent` exit. Equal-default and equal-local requests still execute metadata coercion once; only the resulting accepted composition decides whether a modifier is necessary.

## Modifier semantics

- Identity-coerced distinct current input retains a genuine current modifier, and recoercion uses that current input.
- A distinct coercion result replaces current ownership with coercion ownership. Recoercion uses its preserved raw base/reference, not the discarded current proposal or old coercion output.
- Equal raw/default or local identity results remove unnecessary modifiers according to the native matrix.
- Preserve real physical base references, raw expression ownership, hidden lower-layer priority certificates and noncaching deferred reads. Do not derive source flags from projected strings or manufacture raw local slots.
- Adapt local enumeration, clone/freeze selection and deferred/physical publication to the same accepted composition.

## Admission versus delivery

Separate generic candidate preparation from accepted notification delivery in `Publications.cs`. A nested mutation during the outer generic coercer must not permanently cancel that outer admitted candidate: native permits it to accept afterward. A nested accepted write during postacceptance notification must still stop stale delivery. Use distinct real lifetimes; do not clear sticky invalidation or reuse retired request identities.

Freeze inside a validator or coercer freezes the then-selected graph, while the already admitted operation can complete with its returned mutable child. Only that live admitted candidate receives completion authority; later mutations remain sealed. Frozen completion prepares copy-on-write raw, modifier, accepted-entry and effective maps before publishing their replacement. Frozen local projection uses one captured storage snapshot.

## Remaining integration boundaries

- A newly installed incoming binding exposes its uncoerced default during the source getter, then coerces it once if no transfer occurs. It must not retain the replaced local/current input. An established expression receiving a later DoNothing retains its accepted source instead.
- The first pending-binding integration passed null to explicit recoercion of an integer default; this is an unresolved product failure until the corrected source and fresh tests are executed.
- FrameworkElement bindings still use a separate ownership protocol. Raw DependencyObject binding coverage does not prove their pending lifecycle.
- Active animation requires comparison with the unmodified animated value, while a distinct current proposal overrides animation. Comparing only the raw source or applying the animation to the new current proposal is insufficient; six native observations are retained in regression-native/native-animation-current-final.txt.
- Native foreign visual content assignment succeeds until visual materialization, which throws ArgumentException. The shared RPF visual validator still requires correction of that exception contract.

Application equality, deferred projections, coercion, child validation and source resolution are callback boundaries. Recheck the applicable lexical/source authority after each; perform actual entry replacement and retirement without application callbacks.

## Required acceptance evidence

Run the entire native64 matrix with coercer counts and local projection, equal-default/local cases, distinct-coercion raw-base recoercion, and identity-current persistence. Add all four outer setter/inner setter coercer-reentry combinations; throwing/UnsetValue coercion with prior accepted entries and nested writes; freeze-inside-coercer with old graph and mutable requested child; expression and hidden lower-style owner preservation; and physical identity/distinct coercion with retained lazy arguments. Reassess earlier test assumptions against native controls instead of preserving an incorrect protocol for a green suite.

Use strict builds and TUnit assertions, producer/consumer identity checks, both Windows/Fedora targets and scoped Native AOT execution. No new public or protected API is needed.
