# Runtime XAML sample

This workspace parses XAML text while the application runs, saves the object tree back to XAML and parses it again. It shows both trees side by side.

Windows WPF uses `XamlReader` and `XamlWriter`. The portable backend uses `System.Xaml.XamlServices`. `RuntimeXamlAdapter.cs` holds that difference.

The [Operations Dashboard](../OperationsDashboard/README.md) links these files. Choose **Runtime XAML** there.

See [XAML](../../docs/fundamentals/xaml.md).
