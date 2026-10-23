# FrameworkContentElement implicit styles

This section follows dotnet/wpf source pin
`4726a1a94599e1c2aa090f5326e2ca930f016c7d`: FrameworkContentElement.GetRawValue,
FrameworkElement.FindImplicitStyleResource and the generated style update path.
It selects exact runtime type keys through local, document ancestor, ancestor
Style/BasedOn and application resource scopes. Starting-owner Style lookup is
excluded. Explicit local Style, null and expressions retain priority; found null
suppresses metadata fallback, while a miss reveals the metadata default.

Public Style and GetValue agree, and the existing setter layer receives implicit
styles. TextElement refreshes selection before testing formatting precedence.
Selections are revalidated after sealing and setter callbacks; superseded passes
stop, retaining partial property tracking for later cleanup. Local expression
admission fences internal setter publication, while scope capture can still select
the implicit resource dictionary without publishing unrelated values.

FE/FCE implicit selection caches preserve nested resource cache permissions and
validate resource generations, weak ancestry snapshots, parent revisions and raw
local Style identities. Noncacheable hooks remain live. This avoids exponential
ancestor selection on deep document trees and avoids retaining detached owners.
The cache does not query effective values or NameScope hooks during validation.

The focused cases cover exact keys, setter effects, metadata/null precedence,
merged resource replacement, reparenting, local dynamic Style and formatting
expressions, callback replacement/removal/null/reparenting, obsolete setter
suppression, bounded deep lookup and noncacheable ancestor selections. The
existing name-service tests exercise deep traversal, budget authority and weak
lifetimes. Application fixtures clear their resources before shutdown because
the current application object can remain observable afterward.

Remaining gaps include theme styles, template lookup boundaries, WPF implicit-style
ancestor flags, initialization scheduling and immediate tree-walk notification
timing. This implementation synchronizes selection/setters on effective reads.
Recursive resource hooks return the current effective Style under a finally-reset
guard; canonical cyclic-update exception timing and FCE style trigger execution
are not claimed here. No new public declarations are introduced by this section.

The local Linux/net10.0 full strict build passed with zero warnings and errors.
All 57 unique selected presentation groups passed; the accompanying JSON summary
and individual logs record the case count. The scope-capture authority fixture
waits for ReadLocalValue to expose the attached Expression before invoking its
callback, and verifies retained/replaced ownership as well as the later resource
update. Temporary debugging instrumentation was removed before this build.

Before publication, upstream advanced to `f734abc8` with managed project renames,
archived-source removal, dependency updates (including TUnit 1.76.0) and CI changes.
That delta applied without conflicts or changes to the content-style sources.
The integrated full strict build and all 562 cases in 57 groups passed again.
