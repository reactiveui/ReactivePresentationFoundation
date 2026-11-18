# API and examples

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="../../assets/branding/rpf-logo-dark.png">
  <source media="(prefers-color-scheme: light)" srcset="../../assets/branding/rpf-logo-light.png">
  <img alt="RPF logo" src="../../assets/branding/rpf-logo-light.png" width="160">
</picture>

[Home](../../README.md) · [Guide index](README.md) · [Controls and XAML](controls-and-xaml.md) · [Platforms](platforms-and-targeting.md)

RPF exposes WPF-shaped APIs in familiar `System.Windows` namespaces, alongside RPF-specific reactive and hosting APIs. The portable implementation is a subset; a type or member's presence does not guarantee every WPF behavior. Use the links below for the supported scenarios and test the exact interactions your application needs.

## A window with a binding

The complete [WpfSdkSwitch sample](../../samples/WpfSdkSwitch) contains `App.xaml`, its project and a window. Its window binds a `TextBlock` to `ClickText` and handles a button click:

```xml
<TextBlock Text="{Binding ClickText}" />
<Button Content="Click me" Click="OnClick" />
```

The window sets `DataContext = this` after `InitializeComponent()`, and its click handler raises `INotifyPropertyChanged.PropertyChanged` for `ClickText`. See [MainWindow.xaml](../../samples/WpfSdkSwitch/MainWindow.xaml) and [code-behind](../../samples/WpfSdkSwitch/MainWindow.xaml.cs) for the complete runnable implementation. Use the [getting started guide](getting-started.md) to prepare the package feed first.

## Find the right API

| Task | Starting point | Working example |
| --- | --- | --- |
| Layout, controls, events and templates | [Controls and XAML](controls-and-xaml.md) | [Dashboard binding and style gallery](../../samples/OperationsDashboard/README.md) |
| Two-way editing and observable collections | [Binding guidance](controls-and-xaml.md#bindings-resources-and-templates-in-practice) | [Dashboard task board](../../samples/OperationsDashboard/README.md) |
| Typed portable binding | [Compiled bindings](../compiled-bindings.md) | [Operations Dashboard compiled bindings](../../samples/OperationsDashboard/CompiledBindings) |
| Reactive properties, events and UI scheduling | [Reactive programming](reactive-programming.md) | [OperationsDashboard](../../samples/OperationsDashboard) |
| Text editing and documents | [Text and documents](text-and-documents.md) | [Dashboard text input casing](../../samples/OperationsDashboard/README.md) |
| Browser, audio, video and 3D | [Browser, media and 3D](browser-media-and-3d.md) | [Dashboard 3D picking workspace](../../samples/OperationsDashboard/README.md) |
| Runtime XAML readers and writers | [XAML services](../xaml-services.md) | [XAML object writer](../xaml-object-writer.md) |

For member-level contracts, explore the [documentation index](../README.md), source XML comments and the [missing API inventory](../missing-api-by-assembly.md). The [control ledger](../control-compatibility.md) describes bounded behavior and known gaps. Native WPF and portable implementations can differ even when source compiles for both.

## Run the same source on each OS

After preparing the sample feed, run on Windows with `dotnet run --project samples/WpfSdkSwitch -c Release` for native WPF, or append `-p:RPFBackend=Portable` for RPF. On Linux, run the same portable command in a working Wayland session. On macOS, the sample Windows TFM normalizes to plain .NET and does not select the Cocoa backend. A macOS-targeted framework, workload and matching package assets are needed; that route remains unverified by the retained Windows/Linux receipts. See [platform requirements](platforms-and-targeting.md) and [troubleshooting](troubleshooting.md).
