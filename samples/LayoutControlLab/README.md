# Control, content and item layout lab

Run `dotnet run --project samples/LayoutControlLab -- ./layout-output` from the repository root. The C# application performs real software layout/rendering, writes fifteen small PNGs, prints actual geometry/callback/pixel/hit observations as JSON and returns a nonzero exit code when a scene check fails.

The original red Control scene returns its own content size, then resizes. Its blue template scene forwards to the RPF template factory, an RPF extension. Four further scenes exercise ContentControl and UserControl, each with and without canonical base forwarding, before and after resizing. Replacement scenes paint red using their returned size; base scenes lay out an actual blue Border child. All modes report real callback counts and geometry rather than only pass flags.

Two item scenes exercise an ItemsControl subclass with and without canonical base forwarding. The base scene retains a real blue own-item Border in the existing default item host; the replacement scene draws red. These examples intentionally do not apply a control template or imply ItemsPresenter support.

The OperationsDashboard **Layout lab** keeps the original red scene and adds a finite six-mode content/item scene. **Next content layout mode** switches the real retained stage; **Toggle content size** resizes both active scenes using ordinary routed button clicks.

The examples use inherited WPF Control slots and ordinary content/items. They establish neither native theme-tree equivalence nor overflow clipping. Proper ItemsControl template hosting, headered/selector routes, ContentPresenter inheritance and final FrameworkElement Core sealing remain separate work. Native window hosting and complete dashboard executable/XAML compilation must be verified separately from a headless or SDK library-scene check.
