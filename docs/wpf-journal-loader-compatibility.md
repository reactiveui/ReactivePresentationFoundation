# WPF journaled property loading

The internal WPF node loader now implements the journal-member policy from [dotnet/wpf revision `4726a1a94599e1c2aa090f5326e2ca930f016c7d`](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Markup/WpfXamlLoader.cs). `Load(XamlReader, bool, Uri)` applies the requested policy; the existing two-argument internal entry point retains ordinary loading.

The policy applies only to non-directive `WpfXamlMember` descriptors backed by a dependency property whose `FrameworkPropertyMetadata.Journal` flag is set for the current object type. A generic schema's ordinary CLR member does not qualify, even when a dependency property has the same name. Derived metadata is consulted rather than the property's original owner metadata.

As in WPF, the loader forwards the member start before deciding whether to consume its value. It skips the complete member subtree without creating the skipped objects. A top-level object assignable to `BindingBase` or `DynamicResourceExtension` resumes ordinary object loading; bindings nested inside a skipped object are still skipped. A `DynamicResourceExtension` supplied directly as a value node is forwarded. At the matching member end, the writer receives that end node and the active member is cleared. The inner skip loop does not forward line information for consumed nodes.

`WpfJournalLoaderTests` covers literals, nested graphs with a throwing constructor and nested binding, the disabled skip policy, derived metadata, live bindings and dynamic resources, and generic-schema behavior. This internal transformation does not implement navigation journal persistence, the public `Markup.XamlReader` surface, BAML loading, restrictive parsing, or asynchronous parsing. Full WPF parity remains incomplete.

Local Linux validation passed a strict net10.0 presentation-test build with zero warnings and zero errors. All seven journal tests and seven existing node-loader tests passed; the accompanying resource and ownership checks brought this validation cohort to 51 passing tests. See the test receipts and build output.
