# XAML collection value compatibility

The object writer now consumes scalar values under the supported collection
directives as they arrive. This follows [the pinned WPF writer's `WriteValue`
implementation](https://github.com/dotnet/wpf/blob/4726a1a94599e1c2aa090f5326e2ca930f016c7d/src/Microsoft.DotNet.Wpf/src/System.Xaml/System/Xaml/InfosetObjects/XamlObjectWriter.cs).

For `XamlLanguage.Items`, the value enters the current collection immediately.
The next node can be another value or a child object without closing the items
member. `Arguments` and `PositionalParameters` append each scalar to their
existing constructor-input storage. The writer clears its result before the
assignment. Ordinary scalar properties still retain their pending value until
`EndMember`; another object or member cannot bypass that boundary.

This fixes mixed text and object content emitted by the XML reader, including
text inside transparent `mc:ProcessContent` wrappers. Such text is represented
by ordinary `Value` nodes; it does not require artificial string-object nodes.

The change uses the existing directive assignment paths and adds no public
declarations. It covers the supported directives' scalar transition behavior,
not every collection-related writer operation. Arbitrary list-typed directives,
full markup-extension and dictionary-key semantics, and complete WPF writer
compatibility remain separate work.

[Direct node-stream tests](compatibility-receipts/xaml-collectionvalues28/tests.json)
verify immediate insertion, mixed object/scalar items, consecutive typed values,
constructor arguments, result clearing, and the ordinary property boundary.
Surrounding runtime-service and dictionary value-hook checks are included in
the same receipts. The following ProcessContent section retains the combined
strict-build and XML-transform receipts.
