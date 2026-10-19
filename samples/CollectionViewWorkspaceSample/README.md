# Collection View Workspace Sample

This shared-source sample exercises the first concrete portable WPF collection-view slice on Windows WPF, Windows RPF, WSL2 X11/XWayland, and WSL2 native Wayland.

Two reusable `CollectionWorkspace` instances each compose a `CollectionListView` and `CurrentItemView`. Within a workspace, a `ListBox`, `ComboBox`, and detail panel share one explicit `CollectionViewSource` view while a second list shows the raw source's stable default view. The scenario covers filtering, multiple ordered sort descriptions, currency navigation, nested detail bindings, selector synchronization, deferred refresh, live add/move/replace/remove notifications, explicit refresh after item edits, default-view identity, explicit-view independence, binding retention, and instance isolation.

Run with `--full --receipt=<path>` to write a deterministic `RPF_COLLECTION_VIEW_RECEIPT`. The same XAML and C# files are linked by the validation project for both WPF and Portable builds.

Grouping, live shaping, editable collection transactions, slash (`/`) binding paths, and declarative `CollectionViewSource` resource grammar remain portable compatibility work. They are not Windows-only features. Windows UI Automation providers, HWND hosting, and shell/COM integration remain genuine Windows-only integration boundaries.
