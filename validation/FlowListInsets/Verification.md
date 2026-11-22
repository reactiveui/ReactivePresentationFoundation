# Explicit list box insets

WPF's [MbpInfo at v10.0.0](https://github.com/dotnet/wpf/blob/v10.0.0/src/Microsoft.DotNet.Wpf/src/PresentationFramework/MS/Internal/PtsHost/MbpInfo.cs) combines margin, border and padding for list and list-item boxes. RPF applies explicit horizontal values to left-to-right list paragraphs, and explicit vertical border and padding at nonempty list-box boundaries. Full-document XAML transfers preserve explicit list padding, and editor snapshots retain list box settings.

Fedora 45 passed six list-content tests, nine layout-cache tests, three rich-format tests, nine list tests, 19 content-host tests, and a headless showcase inset round trip. The showcase cross-built against Microsoft WPF. Automatic padding, vertical margin collapsing, empty list boxes, right-to-left layout, border drawing, list markers, and Windows runtime and visual comparison remain unverified or incomplete.
