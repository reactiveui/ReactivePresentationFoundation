# Foreign views and backing-list cache aliases

This follow-up extends the [registration lifecycle](../README.md). Canonical authority remains WPF source commit `4726a1a94599e1c2aa090f5326e2ca930f016c7d`: `CollectionViewProxy.cs`, `ViewManager.GetViewRecord/CacheView` and `CollectionViewSource.GetOriginalView`.

A foreign ICollectionView needs a concrete internal proxy for registration and context ownership while public GetDefaultView access returns the original view. A configured source can obtain such a view through an enumerable factory; its View getter also returns the original. The proxy forwards the original view's projection, currency, events and optional editable/live-shaping contracts. A concrete CollectionView already supplies this role and bypasses proxy discovery.

WPF SourceProperty validation explicitly rejects ICollectionView values, including concrete CollectionView instances. This section corrects the earlier RPF extension that accepted them directly. Enumerable sources and IListSource remain accepted; a factory must also satisfy an accepted source shape. Validation does not invoke the factory. DataSourceProvider remains an unimplemented separate API family.

The base currency events now have WPF's public virtual accessors. Two declaration-scoped CA1070 suppressions retain those required API modifiers; other analyzer issues are corrected in code. The proxy initializes source currency through registered access without invoking its own uninitialized virtual projection, and ignores raw source notifications while forwarding the original view's notifications once.

IListSource discovery ensures the outer record, resolves its backing IList, and shares one cached view between both identities for each configured owner. Both cache entries must exist before the single view-registration notification, including when the handler recursively acquires the outer source. A backing cache hit adds the outer alias without announcing a new view.

Linux x64/.NET 10 validation passed all 40 focused cases (15 proxy/alias cases plus 25 registration/recovery cases) and the 1,646-case Presentation regression cohort, with zero failures/skips. Focused cases are included in the aggregate. Strict framework and test builds passed with zero warnings/errors using SDK 11 RC. TUnit ran directly because the requested test/memory MCP servers were unavailable.

The existing current-item binding normalization test now supplies its foreign view through an enumerable factory and verifies removal of the binding observer while the cached proxy retains its own currency observation. This corrects the old test setup that assigned a view directly to SourceProperty.

The proxy's indexed operations currently enumerate its filtered view rather than implementing WPF's complete IndexedEnumerable cache. Default-view null/unsupported-input handling, null factory results, initialization/defer timing and virtual Source callback order remain the next lifecycle section. Engine cleanup scheduling, shutdown semantics, nonvisual composite binding admission, complete WPF parity and Native AOT execution remain separate acceptance requirements.
