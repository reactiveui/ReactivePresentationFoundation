# Explicit list horizontal insets

WPF's [MbpInfo at v10.0.0](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/MbpInfo.cs) combines horizontal margin, border and padding for list and list-item boxes. RPF applies those explicit values to left-to-right list paragraphs, including wrapping, alignment and nested content. Full-document XAML transfers preserve explicit list padding, and editor snapshots retain list box settings.

Fedora 45 passed five list-content tests, four XAML list tests, nine layout-cache tests, three rich-format tests, nine list tests, 18 inline-content host tests, and a headless showcase inset round trip. The showcase cross-built against Microsoft WPF. Automatic list padding, vertical box edges, right-to-left layout, border drawing, list markers, and Windows runtime and visual comparison remain unverified or incomplete.
