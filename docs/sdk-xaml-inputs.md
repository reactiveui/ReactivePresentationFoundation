# Portable XAML inputs and desktop interaction controls

The portable SDK passes the evaluated `ApplicationDefinition` and `Page` items to the compiler. These items are authoritative: a removed page is excluded, and an externally linked page is included without copying its source into the application directory.

Default XAML items are declared before the application project items so that normal `Remove` and `Update` operations work. `EnableDefaultItems`, `EnableDefaultApplicationDefinition` and `EnableDefaultPageItems` control default discovery. Explicit items remain available when defaults are disabled.

Use `Link` metadata to give an external page its application-relative resource identity:

```xml
<Page Include="../Shared/MainWindow.xaml" Link="Views/MainWindow.xaml" />
<Page Include="../Shared/Controls.xaml" Link="Themes/Controls.xaml" />
```

The compiler keeps physical paths for diagnostics and logical paths for resource registration. Linked dictionaries and startup pages resolve through the selected resource map. Duplicate physical pages, duplicate logical paths, duplicate `x:Class` declarations and malformed input paths produce source-located errors. An explicitly empty manifest compiles no pages. Calling the compiler without a manifest retains legacy recursive discovery, excluding `bin` and `obj` directories.

The portable compiler also recognizes `Thumb`, `GridSplitter`, `RepeatButton`, `PasswordBox`, `Popup` and `ToolTip`, with their implemented scalar properties, bindings, resources, child ownership and supported events. This makes their portable contracts available through XAML rather than only programmatic construction. Unsupported properties and markup still produce diagnostics.

`PasswordBox.Password` is a CLR property. A literal is permitted; binding and live resource markup for that property are rejected. These diagnostics avoid echoing the password value.

The focused compiler fixtures cover generated C# compilation against the actual portable runtime, linked page/resource identities, item selection and diagnostics. There are 37 scenarios across the two fixture classes, verified locally on .NET 10 and 11. This does not establish complete WPF XAML or BAML support; see the [compatibility limits](architecture-and-compatibility.md).
