# Control, content, item and header layout lab

Run `dotnet run --project samples/LayoutControlLab -- ./layout-output` from the repository root. The C# application performs software layout/rendering, writes twenty-three small PNGs, prints actual geometry/callback/pixel/hit observations as JSON and returns a nonzero exit code when a scene check fails.

The original red Control scene returns its own content size, then resizes. Its blue template scene forwards to the RPF template factory, an RPF extension. Four further scenes exercise ContentControl and UserControl, each with and without canonical base forwarding, before and after resizing. Replacement scenes paint red using their returned size; base scenes lay out an actual blue Border child. All modes report real callback counts and geometry rather than only pass flags.

Two item scenes exercise an ItemsControl subclass with and without canonical base forwarding. The base scene retains a real blue own-item Border in the existing default item host; the replacement scene draws red. These examples intentionally do not apply a control template or imply ItemsPresenter support.

Two headered scenes exercise HeaderedItemsControl with and without canonical base forwarding. Both have a real header property. Replacement draws the returned red extent and skips default header layout; base forwarding lays out a four-pixel green header above the blue own item. Their combined desired extent follows the selected scene size. JSON includes header size/pixels and real item hit identity.

The OperationsDashboard **Layout lab** keeps the original red scene and adds a finite ten-mode content/item/header scene. **Next content layout mode** switches the real retained stage; **Toggle content size** resizes both active scenes using ordinary routed button clicks.

The examples use inherited WPF Control slots and ordinary content/items/headers. They establish neither native theme-tree equivalence nor overflow clipping. Proper ItemsControl template hosting, MenuItem and concrete selector-control routes, ContentPresenter inheritance and final FrameworkElement Core sealing remain separate work. Native window hosting and complete dashboard executable/XAML compilation must be verified separately from a headless or SDK library-scene check.

Two HeaderedContentControl modes use the same canonical override contract. Base forwarding places a four-pixel green header above blue content; no-base replaces both default layouts with the returned red extent. Both modes report desired/render/bounds, callback counts, header/content pixels and real hit identities before and after resizing. Normal headless compilation/execution and an actual SDK ten-mode dashboard library-scene gate pass. Existing unfenced header representation/tree reentry debt and concrete descendant routes remain separate from callback dispatch.
