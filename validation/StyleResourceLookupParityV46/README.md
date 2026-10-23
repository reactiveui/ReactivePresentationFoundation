# Style and BasedOn resource lookup

Canonical source pin: dotnet/wpf `4726a1a94599e1c2aa090f5326e2ca930f016c7d`.
Inspected `FrameworkElement.FindResourceInTree`, `Style.FindResource`, and
`Style.FindResourceDictionary` in the pinned source checkout.

This section adds actual style dictionary scopes after each FE/FCE local dictionary,
walking a selected style's existing `_resources` and `_basedOn` fields in derived-to-base
order before advancing to the next framework owner and finally application resources.
A dictionary's `TryGetValue` determines existence independently of a null result and
preserves the winning dictionary's `canCache`, including merged dictionary hooks.
The style Resources getter is never used to probe or snapshot style scopes.

Canonical FindResourceInTree uses the consuming dependency property to exclude the
starting style when resolving StyleProperty. The internal lookup carries that context
for implicit style selection and ResourceReferenceExpression resolution/scope capture.
Ancestor styles still participate. FE selection reads explicit style storage through
base.GetValueCore and resolves implicit styles with the starting-style exclusion; a
selection guard prevents hook callbacks from recursively selecting that same style.
The public FE.Style local branch retains GetValue so dynamic local style expressions
still refresh normally. FCE contributes its existing explicit style only.

ResourceReferenceExpression includes existing Style/BasedOn dictionaries in the same
ordered scope snapshot used for key-filtered invalidation. The weak subscriptions,
mentor resolution, key reentry fence and detached/request publication checks are retained.
Merged dictionaries are already covered by ResourceDictionary.ContainsScope. The tests
mutate merged collections after assignment because applied style resource dictionaries
are sealed; these collection operations remain supported by the current dictionary code.

Remaining source gaps: template and theme style lookup layers are not represented;
FCE implicit style selection is not implemented here. Existing framework parent traversal,
application fallback and resource expression null-to-UnsetValue behavior are retained.
Unlike WPF's established implicit-style application pipeline, a direct public resource
probe can select an unsealed implicit style before the portable framework has applied
and validated it. Cyclic BasedOn chains in that unsealed path are not guarded here;
the lookup retains canonical live traversal rather than inventing a cycle result or
cache permission. Explicit style application retains its existing sealing validation.
This is not a claim of complete FindResourceInTree parity (inheritance boundaries,
unlinked parents, system resources and deferred references remain outside this section).

Scope capture can invoke implicit-style resource hooks. Recursive effective reads
during that capture reuse the current request rather than publishing from a partial
style selection. Actual value hooks retain nested-request authority. An effective-write
revision preserves a callback's SetCurrentValue while allowing a later genuine resource
change to replace it; local replacement or detachment retires the old expression.
Cached reads do not supersede an active publication.
Dynamic Style expression admission also fences implicit resource refresh while the
local expression is being attached. Otherwise a stale global resource generation can
cause the previous-value read to publish a style default and retire that pending
admission. The regression advances the generation on one thread before assignment;
the fixture runs serially because generation is process-wide.

Validation receipts are recorded with this section after local execution. They establish
only the listed contracts, not complete WPF compatibility.
