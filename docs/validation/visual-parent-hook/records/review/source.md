# Canonical visual-parent hook: independent source review

Verdict: no blocker in the narrow four-path source candidate on published Decorator cc1e33b. Read-only review; no reviewer compiler or target-runtime execution. Strict compilation, actual PE contract/nullability and runtime gates remain pending.

Actual SHA256 inputs match `product-source.sha256`:

- Visual.cs: `c4b6382e720e69a3b106fb91b8bf30bef54064d01579adc6d3bcb71c67ca9d2d`.
- Visual.ParentNotification.cs: `26eb43ce5fc972cd74aa4c3411eb55df7c01850d04a2a31f8670be5b9b01e8d6`.
- Visual.TreeTransactions.cs: `ea0434538c0620956cf66af133af95915e6a254296b75481caa25f734b560a47`.
- FrameworkElement.VisualParentChanged.cs: `a45b1ecf904e3309635353a13343e73cca5ded50d48b5adf5b3b2ccf5ed95f17`.

Read DESIGN.md, the three tracked hunks and complete new FrameworkElement partial, current frame/transaction code, and existing FrameworkElement lower-phase calls. The canonical FrameworkElement override calls the canonical Visual base implementation, which invokes the existing virtual no-argument hook. Consequently canonical-only, legacy-only and both-hook subclasses preserve the explicit base-call chain without independently dispatching both overloads. Existing lower no-argument base calls are unchanged.

The publishing owner supplies oldParent: null for validated attachment, the captured owner for detachment. This relies on existing attachment preflight rejecting an already-parented child and on deferred removal notifications retaining their original owner; it does not reread mutable ancestry after callbacks. The canonical call runs inside the existing single frame. Frame push/restore in finally, joint one-time claim and identity/revision checks, transparent descendant progress, owner notifications and first-exception handling are unchanged. No extra per-Visual state or persistent old-parent reference is introduced.

The new declarations request protected-internal canonical slots with annotations disabled only on each signature and restored before its body. The public-reference declaration evidence in the design supports the requested oblivious parameter and override shape. Actual emitted flags and effective nullability still require the metadata gate; this source review does not claim raw attribute equivalence.

Required behavioral checks include captured attach/detach/replacement identities; canonical-only, legacy-only and both-hook call counts; delayed/repeated base calls and nested detach/reattach; joint claim preservation; and first-error plus frame cleanup/lifetime controls. Existing ordinary no-argument callback behavior is intentionally retained, including its existing handling of repeated ordinary base calls. No native WPF timing or full framework parity is claimed.
