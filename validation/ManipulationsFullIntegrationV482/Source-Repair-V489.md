# ManipulationSequence source repair V489

Owned source: `Sources/ManipulationSequence.cs` only.

SHA-256: `0b181dd0455a5f9793426435e6b2b04e87ff7c890bb2faa81e26150b72e183aa`. Shared hash manifests were not changed.

Changes: applied configured copyright header and file-scoped namespace; removed regions and redundant qualification; renamed private instance fields; documented members, parameters, return values, and enum members; modernized construction, accessors, and private state storage; ordered members; sealed private queue/state classes; removed unused private timestamp arguments; localized the initialization-only state; named numeric constants without changing their primitive types; added braces and normalized whitespace. Dictionary initialization uses `??=` and insertion uses `TryAdd` for integer keys. Added small rotation eligibility/angular-delta helpers and unchanged-input processing helper to reduce method complexity.

Behavior constraints: retained explicit original numeric types and expression operand order, lazy velocity delegates, queue operation order, event invocation order and unguarded invocation behavior, and reentry-sensitive state assignments. The new `HasPivot` helper deliberately preserves two separate `settings.Pivot` getter accesses where the original checked null then read `HasPosition`; folding to conditional access would reduce that getter count.

The coordinate-change helper implements original float `!=` exactly: if either operand is NaN it returns true; otherwise `!left.Equals(right)` matches IEEE inequality, including equality of positive and negative zero and equal infinities. It performs no arithmetic. Angular-delta extraction retains double operands, subtraction, two sequential normalization checks, and the subsequent cumulative addition.

No builds, runtime probes, tests, or Git commands were executed. Per assignment, root must perform fresh strict diagnostics and runtime validation; this is a first source repair pass, not a claim of a clean analyzer build. Expected follow-up categories may include remaining complexity/line limits, conditional-access preferences, documentation style details, redundant locals, and member ordering.
