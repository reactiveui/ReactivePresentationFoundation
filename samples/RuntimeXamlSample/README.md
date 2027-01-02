# Runtime XAML sample

This workspace parses XAML text while the application runs, saves the object tree back to XAML and parses it again. It shows both trees side by side.

RPF and Windows WPF use the same calls, `XamlReader.Parse` and `XamlWriter.Save`. `RuntimeXamlAdapter.cs` holds them.

The [Operations Dashboard](../OperationsDashboard/README.md) links these files. Choose **Runtime XAML** there.

See [XAML](../../docs/fundamentals/xaml.md).
