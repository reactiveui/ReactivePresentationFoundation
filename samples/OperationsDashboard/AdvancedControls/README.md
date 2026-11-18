# Advanced UserControl workspace

This dashboard workspace uses the same C# and XAML with genuine WPF and Reactive Presentation Foundation. The project SDK and validation wrapper are the only platform switch.

The first feature wave composes two independent reusable `UserControl` instances and verifies:

- ordinary, validated, coerced, and read-only dependency properties;
- custom attached-property XAML syntax, live inheritance updates, local shadowing, clear-value restoration, and reparenting to a new scope;
- `SetCurrentValue` preserving an installed binding;
- editable two-way and one-way-to-source `MultiBinding` with `IMultiValueConverter.ConvertBack`, parent update triggers, per-child source conversion, explicit target refresh, binding-preserving CLR assignment, and independent control instances;
- `ElementName` bindings inside an isolated control namescope;
- local resources shadowed from the host scope;
- paired tunnelling and bubbling routed events, including handled-event observation;
- live reparenting and independent control state;
- deterministic receipts suitable for Windows WPF, Windows RPF, and Linux Wayland comparison.

The design follows the reusable-control, custom-routed-event, data-binding, resource, and template patterns in the [Microsoft WPF samples](https://github.com/microsoft/WPF-Samples). It intentionally uses only framework APIs.

Open **Advanced controls** in the dashboard to run the interactive scenario. For a bounded run of the source validation harness, use:

```text
dotnet validation/AdvancedUserControlLab/SourceSdk/bin/Release/net10.0/AdvancedUserControlLab.SourceSdk.dll --full --receipt=<path> --exit-after-receipt
```
