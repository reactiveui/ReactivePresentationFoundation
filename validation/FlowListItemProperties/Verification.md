# List item layout properties

WPF's [ListItem implementation at v10.0.0](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/ListItem.cs) adds ownership of `Block`'s margin, padding, border, alignment, flow direction, line-height and line-stacking dependency properties. WPF's [Block implementation](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/System/Windows/Documents/Block.cs) defines `MaxHeight` as the default line-stacking strategy and declares inherited layout properties and validation.

Fedora 45 passed nine list tests, three list-content tests, four XAML list tests, and a headless showcase check that inherited item alignment changes the paragraph position. The showcase cross-built against Microsoft WPF. Windows runtime, physical input and visual comparison require a Windows host and remain unverified.
