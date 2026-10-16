# Control layout lab

Run `dotnet run --project samples/LayoutControlLab -- ./layout-output` from the repository root. The C# application performs real layout, writes three small PNG images, prints its geometry/callback checks as JSON and returns a nonzero exit code if those checks fail.

The red control overrides the ordinary WPF `MeasureOverride` and `ArrangeOverride` methods. Changing `Extent` invalidates measurement; the resulting size controls both painted pixels and hit testing. The blue scene forwards those overrides to the RPF template factory and checks that its child remains attached. That factory is an RPF extension.

The OperationsDashboard **Layout lab** uses the same red control and displays actual callback counts after resizing. This feature repairs the `Control` dispatch route. `ContentControl`, default untemplated `UserControl`, and `ItemsControl` still have separate legacy routes; this lab does not establish their layout parity.
