# Desktop menu source fixture

This fixture keeps its XAML and code-behind compatible with Microsoft WPF. Its RPF project changes only the SDK. `File` has a nested `Recent` submenu and disabled entry; `View` has a checkable item that preserves the popup after clicking. The nested Theme menu implements mutually exclusive Light/Dark choices with ordinary checkable items and click handlers. The fixture is intended for later shared dashboard integration.

Use the repository's local RPF SDK feed/source admission workflow to build with RPF. To compile unchanged source with Microsoft WPF on a Windows runner, change the project SDK to `Microsoft.NET.Sdk`; retain `UseWPF` and the Windows target framework. Windows/macOS native interaction and comparison with installed WPF remain pending until recorded separately. A Linux headless semantics run cannot establish physical OS input behavior.
