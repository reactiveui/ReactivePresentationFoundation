# CollectionViewSource discovery and lifecycle

Authority is WPF source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`, especially CollectionViewSource source callbacks, default-source admission, initialization, EnsureView, property forwarding and defer disposal, plus ViewManager's nullable factory result handling.

Unsupported default sources, null and non-enumerable factories return null before registration. An admitted factory returning null creates no proxy, cached view or view notification, and later discovery retries. A collection record that was already announced remains available.

Static default lookups retry on every request. A configured source whose ViewProperty is initially null does not retry from its View getter. Ending initialization or a refresh deferral provides an explicit discovery trigger and can recover cached registration state without repeating completed events. This corrects the earlier getter-recovery assumption in the registration increment and its tests. WPF's distinct lazy currency initialization for nonnull stored views remains a follow-up requirement.

Source's virtual callback runs before discovery and sees the previously published view. Nested source changes retain their publication even if the outer callback throws. Initialization is a boolean state separate from nested refresh deferrals. Discovery, GetList and registration wait until both permit creation; getters within a pending scope retain the previously published view.

Candidates receive configured culture only when nonnull, then sorting, filtering and grouping, before publication. Unsupported filtering is left untouched unless an explicit filter requires the canonical capability error. Public View reads from configuration setters see the previous view without recursively creating a candidate. Property forwarding applies to the published view, preventing extra candidate lookup when configuration itself changes settings.

Initialization/defer bookkeeping retains canonical guard placement rather than adding dispatcher checks before deferred discovery. View also carries WPF's ReadOnly(true) metadata. All implementation and test changes are C#; no new suppressions were added in this section.

Linux x64/.NET 10 validation passed all 57 focused cases (17 new lifecycle cases and 40 registration/proxy cases) and the 1,663-case Presentation regression cohort with zero failures/skips. Focused cases are included in the aggregate. Strict framework and test builds passed with zero warnings/errors using SDK 11 RC. TUnit ran directly because the requested test/memory MCP servers were unavailable.

Lazy ViewRecord currency initialization for nonnull stored views, IndexedEnumerable caching, complete cleanup/shutdown behavior, missing provider/live-shaping APIs and nonvisual composite admission remain follow-ups. This receipt does not establish full WPF parity or Native AOT execution.
