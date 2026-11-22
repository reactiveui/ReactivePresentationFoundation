# Flow block serialization decisions

WPF's [ListItem](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ListItem.cs) and [AnchoredBlock](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/AnchoredBlock.cs) implementations mark `ShouldSerializeBlocks` as editor-hidden and return true exactly when the supplied serialization manager is non-null and has no XML writer. The result does not depend on the block collection's contents.

Fedora 45 passed nine list tests, five anchored-block tests, six XAML writer API tests, and a headless showcase serialization check. The showcase cross-built against Microsoft WPF. The tests cover empty and populated list items, figures and floaters with null, writer-free and XML-backed managers. Windows runtime behavior remains unverified.
