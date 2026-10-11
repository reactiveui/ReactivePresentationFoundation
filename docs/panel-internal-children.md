# Panel.InternalChildren

`Panel.InternalChildren` is the children collection of the panel in every case, as in WPF: the same collection as `Children` for a
panel that is not an items host, and the generated children for an items host. A panel that lays out through `InternalChildren`
(as the WPF panels do) sees its children when it is used directly with `Children`, when a template factory creates it with child
factories, and when it is the items panel of an `ItemsControl`.

The behaviour is pinned by `PanelInternalChildrenTests`.
